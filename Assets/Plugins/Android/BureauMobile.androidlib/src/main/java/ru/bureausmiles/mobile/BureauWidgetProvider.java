package ru.bureausmiles.mobile;

import android.appwidget.AppWidgetManager;
import android.appwidget.AppWidgetProvider;
import android.content.ComponentName;
import android.content.Context;
import android.content.SharedPreferences;
import android.widget.RemoteViews;

public final class BureauWidgetProvider extends AppWidgetProvider {
    @Override
    public void onUpdate(Context context, AppWidgetManager manager, int[] widgetIds) {
        if (widgetIds.length > 0) {
            manager.updateAppWidget(widgetIds, createViews(context));
        }
    }

    static void updateAll(Context context) {
        AppWidgetManager manager = AppWidgetManager.getInstance(context);
        if (manager != null) {
            int[] widgetIds = manager.getAppWidgetIds(new ComponentName(context, BureauWidgetProvider.class));
            if (widgetIds.length > 0) {
                manager.updateAppWidget(widgetIds, createViews(context));
            }
        }
    }

    private static RemoteViews createViews(Context context) {
        SharedPreferences state = BureauMobile.preferences(context);
        String title = state.getString("widget_title", context.getString(R.string.bureau_widget_start_title));
        String detail = state.getString("widget_detail", context.getString(R.string.bureau_widget_start_detail));
        String destination = state.getString("widget_destination", "case");

        RemoteViews views = new RemoteViews(context.getPackageName(), R.layout.bureau_widget);
        views.setTextViewText(R.id.bureau_widget_title, title);
        views.setTextViewText(R.id.bureau_widget_detail, detail);
        views.setOnClickPendingIntent(R.id.bureau_widget_card,
                BureauMobile.destinationIntent(context, destination));
        return views;
    }
}
