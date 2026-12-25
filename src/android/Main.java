// ViewerTick - GPL-3.0. Android app: the shared screen, with the network, the settings and the notification behind it.
package io.github.jferreira482.viewertick;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.WebResourceRequest;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.net.NetworkInterface;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.util.Collections;
import java.util.Iterator;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;
import org.json.JSONArray;
import org.json.JSONObject;

public class Main extends Activity {
    private WebView web;
    private boolean ready, live;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ExecutorService net = Executors.newFixedThreadPool(64);
    private final Runnable tick = new Runnable() {
        @Override public void run() { if (ready) js("vtTick()"); main.postDelayed(this, 1000); }
    };

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        web = new WebView(this);
        web.setBackgroundColor(0xFF08090D); // "back" in look.js
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setAllowFileAccess(false);
        web.getSettings().setAllowContentAccess(false);
        if (Build.VERSION.SDK_INT >= 26) web.setRendererPriorityPolicy(WebView.RENDERER_PRIORITY_IMPORTANT, false);
        web.addJavascriptInterface(this, "ViewerTickAndroid");
        web.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) { return true; } // only the app's own page loads here
            @Override public void onPageFinished(WebView v, String u) { ready = true; }
            @Override public boolean onRenderProcessGone(WebView v, RenderProcessGoneDetail d) { ready = false; live(false, ""); finish(); return true; }
        });
        setContentView(web);
        web.loadUrl("file:///android_asset/app.html");
        main.postDelayed(tick, 1000);
    }

    @Override protected void onDestroy() {
        main.removeCallbacks(tick);
        ready = false;
        stopService(new Intent(this, Live.class));
        net.shutdown();
        web.destroy();
        super.onDestroy();
    }

    /** With a stream running, the back button hides the app instead of closing it. */
    @Override public void onBackPressed() {
        if (!ready) { super.onBackPressed(); return; }
        web.evaluateJavascript("vtBack()", r -> {
            if ("true".equals(r)) return;
            if (live) moveTaskToBack(true); else finish();
        });
    }

    private void js(String s) { web.evaluateJavascript(s, null); }

    @JavascriptInterface public void post(final String m) {
        try {
            final JSONObject q = new JSONObject(m);
            final int id = q.getInt("id");
            final String cmd = q.getString("cmd");
            if (cmd.equals("http")) { net.execute(() -> reply(id, fetch(q))); return; }
            if (cmd.equals("neighbours")) { net.execute(() -> reply(id, neighbours())); return; }
            main.post(() -> {
                try {
                    Object answer = true;
                    if (cmd.equals("load")) answer = load();
                    else if (cmd.equals("save")) save(q.getString("settings"), q.getString("key"));
                    else if (cmd.equals("live")) live(q.getBoolean("on"), q.getString("text"));
                    else if (cmd.equals("open") && q.getString("url").startsWith("https://")) startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(q.getString("url"))));
                    else if (cmd.equals("bye")) finish();
                    reply(id, answer);
                } catch (Exception e) { reply(id, false); }
            });
        } catch (Exception e) { /* not one of our messages, or the app is closing */ }
    }

    private void reply(final int id, final Object v) {
        final String s = new JSONArray(Collections.singletonList(v)).toString().replace("\u2028", "\\u2028").replace("\u2029", "\\u2029");
        main.post(() -> { if (!isDestroyed()) js("vtReply(" + id + "," + s + "[0])"); });
    }

    private JSONObject fetch(JSONObject q) {
        int status = 0;
        String body = "";
        HttpURLConnection c = null;
        try {
            c = (HttpURLConnection) new URL(q.getString("url")).openConnection();
            int t = q.getInt("timeout");
            c.setConnectTimeout(t); c.setReadTimeout(t); c.setUseCaches(false); c.setRequestMethod(q.getString("method"));
            JSONObject h = q.getJSONObject("headers");
            for (Iterator<String> i = h.keys(); i.hasNext(); ) { String k = i.next(); c.setRequestProperty(k, h.getString(k)); }
            if (q.has("body") && !q.isNull("body")) { // POST and PUT
                byte[] d = q.optString("body").getBytes(StandardCharsets.UTF_8);
                c.setDoOutput(true); c.setFixedLengthStreamingMode(d.length);
                try (OutputStream o = c.getOutputStream()) { o.write(d); }
            }
            int s = c.getResponseCode(), n;
            ByteArrayOutputStream o = new ByteArrayOutputStream();
            try (InputStream i = s < 400 ? c.getInputStream() : c.getErrorStream()) {
                byte[] b = new byte[8192];
                while (i != null && (n = i.read(b)) > 0) o.write(b, 0, n);
            }
            body = o.toString("UTF-8");
            status = s;
        } catch (Exception e) { status = 0; } finally { if (c != null) c.disconnect(); }
        try { return new JSONObject().put("status", status).put("body", body); } catch (Exception e) { return new JSONObject(); }
    }

    /** The other addresses of the private home networks this phone is on. */
    private JSONArray neighbours() {
        JSONArray l = new JSONArray();
        try {
            for (NetworkInterface n : Collections.list(NetworkInterface.getNetworkInterfaces())) {
                if (!n.isUp() || n.isLoopback() || n.isPointToPoint()) continue;
                for (InetAddress a : Collections.list(n.getInetAddresses())) {
                    if (!(a instanceof Inet4Address) || !a.isSiteLocalAddress()) continue;
                    byte[] b = a.getAddress();
                    String p = (b[0] & 255) + "." + (b[1] & 255) + "." + (b[2] & 255) + ".";
                    for (int i = 1; i < 255; i++) if (i != (b[3] & 255)) l.put(p + i);
                }
            }
        } catch (Exception e) { /* no network */ }
        return l;
    }

    // ---- settings: the YouTube key is encrypted with a secret that never leaves the phone ----
    private SharedPreferences prefs() { return getSharedPreferences("viewertick", MODE_PRIVATE); }

    private static SecretKey secret() throws Exception {
        KeyStore s = KeyStore.getInstance("AndroidKeyStore");
        s.load(null);
        if (s.containsAlias("viewertick")) return (SecretKey) s.getKey("viewertick", null);
        KeyGenerator g = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore");
        g.init(new KeyGenParameterSpec.Builder("viewertick", KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());
        return g.generateKey();
    }

    private void save(String settings, String key) throws Exception {
        String k = "";
        if (!key.isEmpty()) {
            Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
            c.init(Cipher.ENCRYPT_MODE, secret());
            k = Base64.encodeToString(c.getIV(), Base64.NO_WRAP) + ":" + Base64.encodeToString(c.doFinal(key.getBytes(StandardCharsets.UTF_8)), Base64.NO_WRAP);
        }
        prefs().edit().putString("settings", settings).putString("key", k).apply();
    }

    private JSONObject load() throws Exception {
        String key = "", k = prefs().getString("key", "");
        if (!k.isEmpty()) try {
            String[] p = k.split(":");
            Cipher c = Cipher.getInstance("AES/GCM/NoPadding");
            c.init(Cipher.DECRYPT_MODE, secret(), new GCMParameterSpec(128, Base64.decode(p[0], Base64.NO_WRAP)));
            key = new String(c.doFinal(Base64.decode(p[1], Base64.NO_WRAP)), StandardCharsets.UTF_8);
        } catch (Exception e) { key = ""; }
        JSONObject o = new JSONObject().put("settings", prefs().getString("settings", "")).put("key", key).put("desk", false).put("port", 0);
        boolean debug = (getApplicationInfo().flags & ApplicationInfo.FLAG_DEBUGGABLE) != 0; // for tests, never in the published app
        if (debug && getIntent().hasExtra("api")) {
            o.put("api", getIntent().getStringExtra("api")).put("autostart", true).put("key", "boa");
            String at = getIntent().hasExtra("clock") ? getIntent().getStringExtra("clock") : "127.0.0.1:8141";
            o.put("settings", new JSONObject().put("accepted", true).put("pt", false).put("channel", "@mychannel").put("clock", at).toString());
        }
        return o;
    }

    /** While reading, a notification keeps the app running behind others and the screen stays on inside the app. */
    private void live(boolean on, String text) {
        Intent i = new Intent(this, Live.class).putExtra("text", text);
        if (!on) {
            live = false;
            getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
            stopService(i);
        } else if (live) {
            Live.update(this, text);
        } else {
            live = true;
            getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
            if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED)
                requestPermissions(new String[] { Manifest.permission.POST_NOTIFICATIONS }, 1);
            if (Build.VERSION.SDK_INT >= 26) startForegroundService(i); else startService(i);
        }
    }
}
