package ru.bureausmiles.notifications;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;

public final class NotificationRouteActivity extends Activity {
    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        String route = getIntent().getStringExtra("route");
        boolean fromWidget = "ru.bureausmiles.notifications.OPEN_WIDGET".equals(getIntent().getAction());
        if (BureauAndroid.setRoute(this, route, fromWidget)) {
            Intent launch = getPackageManager().getLaunchIntentForPackage(getPackageName());
            if (launch != null) {
                launch.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK
                    | Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
                startActivity(launch);
            }
        }
        finish();
    }
}
