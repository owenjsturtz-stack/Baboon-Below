package com.baboonbelow.update;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.security.MessageDigest;

/** Only in the auto-update app: checks a version of the game that was already loaded, and asks Android to install it over this one. */
public final class Updater {
    private static final String ANSWER = "com.baboonbelow.UPDATE_ANSWER";
    private static volatile String state = "";
    private static BroadcastReceiver ear;

    /** "" nothing yet, "checking", "good", "bad: why", "installing", "asking", "failed: why". */
    public static String state() { return state; }

    /** May this app install its own updates? The player allows that once in the settings of the headset. */
    public static boolean allowed(Activity a) { return a.getPackageManager().canRequestPackageInstalls(); }

    public static void openSettings(Activity a) {
        a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName())));
    }

    /** The loaded file must be complete, unchanged, this very game and newer than what is running. */
    public static void check(final Activity a, final String path, final String sha256) {
        state = "checking";
        new Thread(() -> {
            try {
                if (sha256.length() > 0 && !sha256.equalsIgnoreCase(sha(new File(path)))) { state = "bad: the file is damaged"; return; }
                PackageInfo now = a.getPackageManager().getPackageInfo(a.getPackageName(), 0), next = a.getPackageManager().getPackageArchiveInfo(path, 0);
                if (next == null) state = "bad: this is no app";
                else if (!a.getPackageName().equals(next.packageName)) state = "bad: this is another app";
                else if (next.getLongVersionCode() <= now.getLongVersionCode()) state = "bad: it is not newer";
                else state = "good";
            } catch (Exception e) { state = "bad: " + e; }
        }).start();
    }

    private static String sha(File f) throws Exception {
        MessageDigest m = MessageDigest.getInstance("SHA-256");
        try (InputStream in = new FileInputStream(f)) { byte[] b = new byte[1 << 18]; int n; while ((n = in.read(b)) > 0) m.update(b, 0, n); }
        StringBuilder s = new StringBuilder();
        for (byte x : m.digest()) s.append(String.format("%02x", x));
        return s.toString();
    }

    /** Android itself refuses the file when it is not signed with the same key as this app. */
    public static void install(final Activity a, final String path) {
        state = "installing"; listen(a);
        new Thread(() -> {
            try {
                File f = new File(path);
                PackageInstaller installer = a.getPackageManager().getPackageInstaller();
                for (PackageInstaller.SessionInfo old : installer.getMySessions()) try { installer.abandonSession(old.getSessionId()); } catch (Exception e) { }
                PackageInstaller.SessionParams p = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
                p.setAppPackageName(a.getPackageName()); p.setSize(f.length());
                p.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
                int id = installer.createSession(p);
                try (PackageInstaller.Session s = installer.openSession(id)) {
                    try (InputStream in = new FileInputStream(f); OutputStream out = s.openWrite("game", 0, f.length())) { byte[] b = new byte[1 << 20]; int n; while ((n = in.read(b)) > 0) out.write(b, 0, n); s.fsync(out); }
                    Intent answer = new Intent(ANSWER).setPackage(a.getPackageName());
                    s.commit(PendingIntent.getBroadcast(a, id, answer, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_MUTABLE).getIntentSender());
                }
            } catch (Exception e) { state = "failed: " + e; }
        }).start();
    }

    private static void listen(final Activity a) {
        if (ear != null) return;
        ear = new BroadcastReceiver() {
            @Override public void onReceive(Context c, Intent i) {
                int status = i.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
                if (status == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                    Intent ask = i.getParcelableExtra(Intent.EXTRA_INTENT); state = "asking";
                    try { a.startActivity(ask); } catch (Exception e) { state = "failed: " + e; }
                } else if (status == PackageInstaller.STATUS_FAILURE_ABORTED) state = "failed: it was cancelled";
                else if (status != PackageInstaller.STATUS_SUCCESS) state = "failed: " + status + " " + i.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
            }
        };
        IntentFilter f = new IntentFilter(ANSWER);
        if (Build.VERSION.SDK_INT >= 33) a.registerReceiver(ear, f, Context.RECEIVER_NOT_EXPORTED); else a.registerReceiver(ear, f);
    }
}
