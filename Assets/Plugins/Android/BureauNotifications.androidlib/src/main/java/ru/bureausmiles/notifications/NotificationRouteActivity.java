package ru.bureausmiles.notifications;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;

public final class NotificationRouteActivity extends Activity {
    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        String route = getIntent().getStringExtra("route");
        if (BureauAndroid.validRoute(route)) {
            BureauAndroid.setRoute(this, route);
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
