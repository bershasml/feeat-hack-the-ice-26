package ru.bureausmiles.notifications;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.appwidget.AppWidgetManager;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.BitmapFactory;
import android.os.Build;
import android.provider.Settings;
import android.service.notification.StatusBarNotification;
import org.json.JSONException;
import org.json.JSONObject;
import java.time.LocalDate;
import java.time.ZoneId;
import java.util.concurrent.TimeUnit;
import java.util.UUID;

public final class BureauAndroid {
    private static final String STORE = "bureau_native_v1";
    private static final String CHANNEL = "lupik_case_updates";
    private static final String PROMO = "promo";
    private static final String IDLE = "idle";
    private static final long IDLE_MS = TimeUnit.DAYS.toMillis(3);
    private static final long LEAD_MS = TimeUnit.DAYS.toMillis(2);

    private BureauAndroid() {}

    private static SharedPreferences prefs(Context context) {
        return context.getSharedPreferences(STORE, Context.MODE_PRIVATE);
    }

    private static NotificationManager notifications(Context context) {
        return context.getSystemService(NotificationManager.class);
    }

    private static void ensureChannel(Context context) {
        NotificationChannel channel = new NotificationChannel(
            CHANNEL, "Сообщения Лупика", NotificationManager.IMPORTANCE_DEFAULT);
        channel.setDescription("Улики, демооплаты, награды и напоминания Бюро улыбок");
        notifications(context).createNotificationChannel(channel);
    }

    public static boolean needsRuntimePermission() {
        return Build.VERSION.SDK_INT >= 33;
    }

    public static boolean canPost(Context context) {
        NotificationManager manager = notifications(context);
        NotificationChannel channel = manager.getNotificationChannel(CHANNEL);
        return manager.areNotificationsEnabled()
            && (channel == null || channel.getImportance() != NotificationManager.IMPORTANCE_NONE);
    }

    public static void openSystemSettings(Context context) {
        Intent intent = new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
            .putExtra(Settings.EXTRA_APP_PACKAGE, context.getPackageName())
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
        context.startActivity(intent);
    }

    public static synchronized void publishState(Context context, String json, boolean enabled, boolean activity) {
        SharedPreferences state = prefs(context);
        long now = System.currentTimeMillis();
        try {
            JSONObject snapshot = new JSONObject(json);
            if (snapshot.optInt("schemaVersion") != 1) {
                return;
            }

            String caseKey = snapshot.optString("caseKey", "");
            int remaining = snapshot.optInt("promoDaysRemaining", 0);
            boolean hadReminder = state.getBoolean("promoNeeded", false);
            boolean tracking = !caseKey.isEmpty() && remaining > 0 &&
                snapshot.optBoolean("promoNeedsPayment");
            String previousCase = state.getString("promoCase", "");
            long deadline = state.getLong("promoDeadline", 0);
            if (!caseKey.equals(previousCase)) {
                deadline = 0;
            }
            if (tracking) {
                // Виртуальные дни задают только прогноз, будильник работает по часам Android
                ZoneId zone = ZoneId.systemDefault();
                long projected = LocalDate.now(zone).plusDays(remaining).atStartOfDay(zone)
                    .toInstant().toEpochMilli();
                deadline = deadline == 0 ? projected : Math.min(deadline, projected);
            }

            SharedPreferences.Editor editor = state.edit()
                .putString("snapshot", json)
                .putBoolean("enabled", enabled)
                .putString("promoCase", caseKey)
                .putLong("promoDeadline", deadline)
                .putBoolean("promoNeeded", tracking);

            if (activity || state.getLong("lastActivity", 0) == 0) {
                editor.putLong("lastActivity", now);
                notifications(context).cancel(IDLE, 1);
            }
            if (!editor.commit()) {
                return;
            }

            BureauWidgetProvider.refresh(context, json, state.getLong("lastActivity", 0), now);
            if (!enabled || !canPost(context)) {
                cancelReminders(context);
            } else {
                ensureChannel(context);
                if (hadReminder && (!tracking || !caseKey.equals(previousCase))) {
                    notifications(context).cancel(PROMO, 1);
                }
                reconcile(context, now);
            }
        } catch (JSONException error) {
            android.util.Log.w("BureauNotifications", "Некорректный снимок состояния", error);
        }
    }

    public static String readState(Context context) {
        return prefs(context).getString("snapshot", "");
    }

    static long lastActivity(Context context) {
        return prefs(context).getLong("lastActivity", 0);
    }

    public static boolean requestPinWidget(Context context) {
        AppWidgetManager manager = AppWidgetManager.getInstance(context);
        if (manager == null || !manager.isRequestPinAppWidgetSupported()) {
            return false;
        }
        try {
            return manager.requestPinAppWidget(new ComponentName(context, BureauWidgetProvider.class), null, null);
        } catch (IllegalStateException | SecurityException unavailable) {
            return false;
        }
    }

    public static synchronized void disable(Context context) {
        SharedPreferences state = prefs(context);
        SharedPreferences.Editor editor = state.edit().putBoolean("enabled", false);
        if (!state.getBoolean("pendingFromWidget", false)) {
            editor.remove("pendingRoute");
        }
        editor.commit();
        cancelReminders(context);
        NotificationManager manager = notifications(context);
        for (StatusBarNotification item : manager.getActiveNotifications()) {
            if (CHANNEL.equals(item.getNotification().getChannelId())) {
                manager.cancel(item.getTag(), item.getId());
            }
        }
    }

    private static void cancelReminders(Context context) {
        cancelAlarm(context, PROMO);
        cancelAlarm(context, IDLE);
        notifications(context).cancel(PROMO, 1);
        notifications(context).cancel(IDLE, 1);
    }

    private static boolean notificationRoute(String route) {
        return "home".equals(route) || "case".equals(route) || "benefit".equals(route);
    }

    static synchronized boolean setRoute(Context context, String route, boolean fromWidget) {
        boolean valid = fromWidget ? BureauWidgetState.validRoute(route) : notificationRoute(route);
        SharedPreferences state = prefs(context);
        return valid && (fromWidget || state.getBoolean("enabled", false))
            && state.edit().putString("pendingRoute", route + "|" + UUID.randomUUID())
                .putBoolean("pendingFromWidget", fromWidget).commit();
    }

    public static synchronized String peekRoute(Context context) {
        return prefs(context).getString("pendingRoute", "");
    }

    public static synchronized void acknowledgeRoute(Context context, String ticket) {
        SharedPreferences state = prefs(context);
        if (ticket.equals(state.getString("pendingRoute", ""))) {
            state.edit().remove("pendingRoute").remove("pendingFromWidget").commit();
        }
    }

    public static synchronized boolean post(Context context, String key, String body, String route) {
        return postOnce(context, key, "event:" + key, body, route);
    }

    public static synchronized boolean testNotification(Context context) {
        return show(context, "test", "Проверка связи с Бюро. Нажми, чтобы открыть «Бонусы».", "benefit");
    }

    private static boolean postOnce(Context context, String key, String tag, String body, String route) {
        SharedPreferences state = prefs(context);
        String sent = "sent:" + key;
        if (state.getBoolean(sent, false) || !show(context, tag, body, route)) {
            return false;
        }
        state.edit().putBoolean(sent, true).commit();
        return true;
    }

    private static boolean show(Context context, String tag, String body, String route) {
        if (!prefs(context).getBoolean("enabled", false) || !canPost(context) || !notificationRoute(route)) {
            return false;
        }
        ensureChannel(context);
        Intent intent = new Intent(context, NotificationRouteActivity.class)
            .setAction("ru.bureausmiles.notifications.OPEN." + tag)
            .putExtra("route", route);
        PendingIntent tap = PendingIntent.getActivity(context, 0, intent,
            PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        Notification notification = new Notification.Builder(context, CHANNEL)
            .setContentTitle("Лупик · Бюро улыбок")
            .setContentText(body)
            .setStyle(new Notification.BigTextStyle().bigText(body))
            .setSmallIcon(R.drawable.bureau_notification_icon)
            .setLargeIcon(BitmapFactory.decodeResource(context.getResources(), notificationPortrait(tag)))
            .setContentIntent(tap)
            .setAutoCancel(true)
            .setVisibility(Notification.VISIBILITY_PRIVATE)
            .build();
        try {
            notifications(context).notify(tag, 1, notification);
            return true;
        } catch (SecurityException denied) {
            return false;
        }
    }

    private static int notificationPortrait(String tag) {
        if (tag.startsWith("event:clue:") || tag.startsWith("event:payment:")) {
            return R.drawable.bureau_lupik_surprised;
        }
        if (tag.startsWith("event:reward:")) {
            return R.drawable.bureau_lupik_happy;
        }
        if (PROMO.equals(tag) || IDLE.equals(tag)) {
            return R.drawable.bureau_lupik_thinking;
        }
        return R.drawable.bureau_lupik_confident;
    }

    private static PendingIntent alarmIntent(Context context, String kind, int flags) {
        Intent intent = new Intent(context, ReminderReceiver.class)
            .setAction("ru.bureausmiles.notifications.ALARM." + kind)
            .putExtra("kind", kind);
        return PendingIntent.getBroadcast(context, 0, intent, flags | PendingIntent.FLAG_IMMUTABLE);
    }

    private static void schedule(Context context, String kind, long due) {
        context.getSystemService(AlarmManager.class).setAndAllowWhileIdle(
            AlarmManager.RTC_WAKEUP, due, alarmIntent(context, kind, PendingIntent.FLAG_UPDATE_CURRENT));
    }

    private static void cancelAlarm(Context context, String kind) {
        PendingIntent alarm = alarmIntent(context, kind, PendingIntent.FLAG_NO_CREATE);
        if (alarm != null) {
            context.getSystemService(AlarmManager.class).cancel(alarm);
            alarm.cancel();
        }
    }

    static synchronized void recheck(Context context) {
        reconcile(context, System.currentTimeMillis());
    }

    private static void reconcile(Context context, long now) {
        SharedPreferences state = prefs(context);
        if (!state.getBoolean("enabled", false) || !canPost(context)) {
            cancelReminders(context);
            return;
        }

        long deadline = state.getLong("promoDeadline", 0);
        if (state.getBoolean("promoNeeded", false) && now < deadline) {
            String key = PROMO + ":" + state.getString("promoCase", "");
            long due = deadline - LEAD_MS;
            if (state.getBoolean("sent:" + key, false)) {
                cancelAlarm(context, PROMO);
            } else if (now >= due) {
                cancelAlarm(context, PROMO);
                postOnce(context, key, PROMO,
                    "Срок акции подходит к концу. Для тестовых бонусов нужны три демооплаты в трёх днях подряд.", "benefit");
            } else {
                schedule(context, PROMO, due);
            }
        } else {
            cancelAlarm(context, PROMO);
            notifications(context).cancel(PROMO, 1);
        }

        long lastActivity = state.getLong("lastActivity", 0);
        if (lastActivity == 0) {
            return;
        }
        String key = IDLE + ":" + lastActivity;
        if (state.getBoolean("sent:" + key, false)) {
            cancelAlarm(context, IDLE);
        } else if (now >= lastActivity + IDLE_MS) {
            cancelAlarm(context, IDLE);
            postOnce(context, key, IDLE,
                "В Бюро давно тихо. Загляни, детектив: в городе осталось немало загадок.", "home");
        } else {
            schedule(context, IDLE, lastActivity + IDLE_MS);
        }
    }
}
