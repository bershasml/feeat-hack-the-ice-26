package ru.bureausmiles.notifications;

import android.app.PendingIntent;
import android.appwidget.AppWidgetManager;
import android.appwidget.AppWidgetProvider;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.os.Bundle;
import android.util.TypedValue;
import android.widget.RemoteViews;

public final class BureauWidgetProvider extends AppWidgetProvider {
    @Override public void onUpdate(Context context, AppWidgetManager manager, int[] ids) {
        update(context, manager, ids, BureauAndroid.readState(context),
            BureauAndroid.lastActivity(context), System.currentTimeMillis());
    }

    @Override public void onAppWidgetOptionsChanged(Context context, AppWidgetManager manager, int id, Bundle options) {
        onUpdate(context, manager, new int[] {id});
    }

    static void refresh(Context context, String json, long lastActivity, long now) {
        AppWidgetManager manager = AppWidgetManager.getInstance(context);
        if (manager != null) {
            int[] ids = manager.getAppWidgetIds(new ComponentName(context, BureauWidgetProvider.class));
            update(context, manager, ids, json, lastActivity, now);
        }
    }

    private static String shortAction(BureauWidgetState state) {
        switch (state.route) {
            case "benefit": return "К бонусам";
            case "cabinet": return "В кабинет";
            default: return "Начать расследование".equals(state.action) ? "Начать дело" : state.action;
        }
    }

    private static void update(Context context, AppWidgetManager manager, int[] ids, String json, long lastActivity, long now) {
        if (ids.length == 0) {
            return;
        }
        BureauWidgetState state = BureauWidgetState.select(json, lastActivity, now);
        for (int id : ids) {
            Bundle options = manager.getAppWidgetOptions(id);
            boolean compact = options.getInt(AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH, 250) < 235;
            RemoteViews view = new RemoteViews(context.getPackageName(), R.layout.bureau_widget);
            view.setImageViewResource(R.id.bureau_widget_portrait, state.portrait);
            view.setTextViewText(R.id.bureau_widget_title, state.title);
            view.setTextViewText(R.id.bureau_widget_progress, state.progress);
            view.setTextViewText(R.id.bureau_widget_action, compact ? shortAction(state) : state.action);
            view.setTextViewTextSize(R.id.bureau_widget_title, TypedValue.COMPLEX_UNIT_SP, compact ? 13 : 15);
            view.setTextViewTextSize(R.id.bureau_widget_progress, TypedValue.COMPLEX_UNIT_SP, compact ? 11 : 13);
            view.setTextViewTextSize(R.id.bureau_widget_action, TypedValue.COMPLEX_UNIT_SP, compact ? 11 : 13);

            Intent open = new Intent(context, NotificationRouteActivity.class)
                .setAction("ru.bureausmiles.notifications.OPEN_WIDGET")
                .putExtra("route", state.route);
            PendingIntent tap = PendingIntent.getActivity(context, id, open,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
            view.setOnClickPendingIntent(R.id.bureau_widget_root, tap);
            view.setOnClickPendingIntent(R.id.bureau_widget_action, tap);
            manager.updateAppWidget(id, view);
        }
    }
}
