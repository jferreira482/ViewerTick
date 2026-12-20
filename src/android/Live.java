// ViewerTick - GPL-3.0. The notification with the number, so Android lets the app go on with another app in front.
package io.github.jferreira482.viewertick;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.os.Build;
import android.os.IBinder;
import android.os.PowerManager;

public class Live extends Service {
    private static boolean on;
    private static String last = "ViewerTick";
    private PowerManager.WakeLock awake;

    static Notification note(Context c, String text) {
        Notification.Builder b;
        if (Build.VERSION.SDK_INT >= 26) {
            ((NotificationManager) c.getSystemService(NOTIFICATION_SERVICE)).createNotificationChannel(new NotificationChannel("live", "Live", NotificationManager.IMPORTANCE_LOW));
            b = new Notification.Builder(c, "live");
        } else b = new Notification.Builder(c);
        PendingIntent open = PendingIntent.getActivity(c, 0, new Intent(c, Main.class), PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);
        return b.setSmallIcon(R.drawable.eye).setColor(0xFFCE2020).setContentTitle(text).setContentIntent(open)
            .setOngoing(true).setOnlyAlertOnce(true).setShowWhen(false).build();
    }

    static void update(Context c, String text) {
        last = text;
        if (on) ((NotificationManager) c.getSystemService(NOTIFICATION_SERVICE)).notify(1, note(c, text));
    }

    @Override public int onStartCommand(Intent i, int flags, int id) {
        if (!on && i != null && i.getStringExtra("text") != null && last.equals("ViewerTick")) last = i.getStringExtra("text");
        if (Build.VERSION.SDK_INT >= 34) startForeground(1, note(this, last), ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE);
        else startForeground(1, note(this, last));
        on = true;
        if (awake == null) {
            awake = ((PowerManager) getSystemService(POWER_SERVICE)).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK, "ViewerTick:live");
            awake.acquire(24 * 3600 * 1000L);
        }
        return START_NOT_STICKY;
    }

    @Override public void onTaskRemoved(Intent i) { stopSelf(); } // app closed from the list of recent apps

    @Override public void onDestroy() {
        on = false;
        last = "ViewerTick";
        if (awake != null && awake.isHeld()) awake.release();
        super.onDestroy();
    }

    @Override public IBinder onBind(Intent i) { return null; }
}
