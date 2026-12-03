package ru.bureausmiles.mobile;

import android.Manifest;
import android.app.Activity;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.appwidget.AppWidgetManager;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;

public final class BureauMobile {
    private static final String PREFERENCES = "bureau_mobile";
    private static final String CASE_CHANNEL = "bureau_case";
    private static final String WEEK_CHANNEL = "bureau_week";
    private static final int NOTIFICATION_PERMISSION_REQUEST = 6401;
    private static final int PAYMENT_NOTIFICATION_ID = 6402;
    private static final int REMINDER_NOTIFICATION_ID = 6403;

    private BureauMobile() { }

    static SharedPreferences preferences(Context context) {
        return context.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE);
    }

    public static void updateWidget(Activity activity, String title, String detail, String destination) {
        activity.runOnUiThread(() -> {
            preferences(activity).edit()
                    .putString("widget_title", title)
                    .putString("widget_detail", detail)
                    .putString("widget_destination", destination)
                    .apply();
            BureauWidgetProvider.updateAll(activity);
        });
    }

    public static void postNotification(Context context, String title, String detail, String destination) {
        post(context, PAYMENT_NOTIFICATION_ID, CASE_CHANNEL, R.string.bureau_channel_case,
                title, detail, destination);
    }

    static void postWeekReminder(Context context) {
        post(context, REMINDER_NOTIFICATION_ID, WEEK_CHANNEL, R.string.bureau_channel_week,
                context.getString(R.string.bureau_reminder_title),
                context.getString(R.string.bureau_reminder_detail), "case");
    }

    private static void post(Context context, int notificationId, String channelId, int channelName,
                             String title, String detail, String destination) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        if (manager == null || !manager.areNotificationsEnabled()) {
            return;
        }
        if (Build.VERSION.SDK_INT >= 33 &&
                context.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)
                        != PackageManager.PERMISSION_GRANTED) {
            return;
        }

        manager.createNotificationChannel(new NotificationChannel(
                channelId, context.getString(channelName), NotificationManager.IMPORTANCE_DEFAULT));
        Notification.Builder notification = new Notification.Builder(context, channelId)
                .setSmallIcon(R.drawable.bureau_notification_icon)
                .setContentTitle(title)
                .setContentText(detail)
                .setStyle(new Notification.BigTextStyle().bigText(detail))
                .setContentIntent(destinationIntent(context, destination))
                .setAutoCancel(true);
        manager.notify(notificationId, notification.build());
    }

    static PendingIntent destinationIntent(Context context, String destination) {
        Intent launch = context.getPackageManager().getLaunchIntentForPackage(context.getPackageName());
        if (launch == null) {
            return null;
        }
        launch.setAction(Intent.ACTION_VIEW);
        launch.removeCategory(Intent.CATEGORY_LAUNCHER);
        launch.addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        launch.setData(new Uri.Builder().scheme("bureau-smiles").authority("open")
                .appendPath(destination).build());
        return PendingIntent.getActivity(context, 0, launch,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    public static String launchUri(Activity activity) {
        Intent intent = activity.getIntent();
        return intent == null ? null : intent.getDataString();
    }

    public static void requestNotificationPermission(Activity activity) {
        if (Build.VERSION.SDK_INT >= 33) {
            activity.runOnUiThread(() -> {
                if (activity.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)
                        != PackageManager.PERMISSION_GRANTED) {
                    activity.requestPermissions(new String[] {Manifest.permission.POST_NOTIFICATIONS},
                            NOTIFICATION_PERMISSION_REQUEST);
                }
            });
        }
    }

    public static boolean requestPinWidget(Context context) {
        AppWidgetManager manager = AppWidgetManager.getInstance(context);
        return manager != null && manager.isRequestPinAppWidgetSupported()
                && manager.requestPinAppWidget(new ComponentName(context, BureauWidgetProvider.class),
                        null, null);
    }

    public static void scheduleWeekReminder(Activity activity, long when) {
        activity.runOnUiThread(() -> BureauReminderReceiver.schedule(activity, when));
    }

    public static void cancelWeekReminder(Activity activity) {
        activity.runOnUiThread(() -> {
            BureauReminderReceiver.cancel(activity);
            NotificationManager manager = activity.getSystemService(NotificationManager.class);
            if (manager != null) {
                manager.cancel(REMINDER_NOTIFICATION_ID);
            }
        });
    }
}
