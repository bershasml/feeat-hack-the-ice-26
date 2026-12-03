package ru.bureausmiles.mobile;

import android.app.AlarmManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;

import java.util.Calendar;

public final class BureauReminderReceiver extends BroadcastReceiver {
    private static final String NEXT_REMINDER = "next_week_reminder";
    private static final String LAST_REMINDER = "last_week_reminder";
    private static final String EXPECTED_REMINDER = "expected_week_reminder";

    @Override
    public void onReceive(Context context, Intent intent) {
        SharedPreferences state = BureauMobile.preferences(context);
        long next = state.getLong(NEXT_REMINDER, 0L);
        if (next == 0L) {
            return;
        }

        long now = System.currentTimeMillis();
        boolean boot = Intent.ACTION_BOOT_COMPLETED.equals(intent.getAction());
        if (now < next) {
            if (boot) {
                schedule(context, next);
            }
            return;
        }
        if (!boot && intent.getLongExtra(EXPECTED_REMINDER, 0L) != next) {
            return;
        }

        Calendar nextWeek = Calendar.getInstance();
        nextWeek.setTimeInMillis(next);
        nextWeek.add(Calendar.DATE, 1);
        nextWeek.set(Calendar.HOUR_OF_DAY, 0);
        if (now < nextWeek.getTimeInMillis()) {
            state.edit().putLong(LAST_REMINDER, next).apply();
            BureauMobile.postWeekReminder(context);
        }

        nextWeek.add(Calendar.DATE, 6);
        nextWeek.set(Calendar.HOUR_OF_DAY, 18);
        long future = nextWeek.getTimeInMillis();
        while (future <= now) {
            nextWeek.add(Calendar.DATE, 7);
            future = nextWeek.getTimeInMillis();
        }
        schedule(context, future);
    }

    static void schedule(Context context, long when) {
        AlarmManager manager = context.getSystemService(AlarmManager.class);
        SharedPreferences state = BureauMobile.preferences(context);
        if (manager == null || state.getLong(LAST_REMINDER, 0L) == when) {
            return;
        }
        state.edit().putLong(NEXT_REMINDER, when).apply();
        manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, when, alarmIntent(context, when));
    }

    static void cancel(Context context) {
        BureauMobile.preferences(context).edit().remove(NEXT_REMINDER).apply();
        AlarmManager manager = context.getSystemService(AlarmManager.class);
        if (manager != null) {
            PendingIntent pending = PendingIntent.getBroadcast(context, 0, new Intent(context,
                    BureauReminderReceiver.class), PendingIntent.FLAG_NO_CREATE | PendingIntent.FLAG_IMMUTABLE);
            if (pending != null) {
                manager.cancel(pending);
                pending.cancel();
            }
        }
    }

    private static PendingIntent alarmIntent(Context context, long when) {
        Intent intent = new Intent(context, BureauReminderReceiver.class);
        intent.putExtra(EXPECTED_REMINDER, when);
        return PendingIntent.getBroadcast(context, 0, intent,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }
}
