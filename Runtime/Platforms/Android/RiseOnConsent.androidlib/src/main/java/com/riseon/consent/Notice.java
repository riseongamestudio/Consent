package com.riseon.consent;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ActivityNotFoundException;
import android.content.ComponentCallbacks;
import android.content.Intent;
import android.content.res.Configuration;
import android.net.Uri;
import android.util.Log;

/** The privacy notice follows the device appearance, including changes while it is open. */
public final class Notice implements ComponentCallbacks {
    public interface Listener {
        void onContinued();
    }

    private final Activity activity;
    private final String title, message, policyButton, continueButton, url;
    private final Listener listener;
    private AlertDialog dialog;
    private int night;

    private Notice(Activity activity, String title, String message, String policyButton,
            String continueButton, String url, Listener listener) {
        this.activity = activity;
        this.title = title;
        this.message = message;
        this.policyButton = policyButton;
        this.continueButton = continueButton;
        this.url = url;
        this.listener = listener;
    }

    public static void show(Activity activity, String title, String message, String policyButton,
            String continueButton, String url, Listener listener) {
        activity.runOnUiThread(() -> {
            Notice notice = new Notice(activity, title, message, policyButton, continueButton, url, listener);
            activity.registerComponentCallbacks(notice);
            notice.present();
        });
    }

    private void present() {
        night = activity.getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK;
        int theme = night == Configuration.UI_MODE_NIGHT_YES
                ? android.R.style.Theme_DeviceDefault_Dialog_Alert
                : android.R.style.Theme_DeviceDefault_Light_Dialog_Alert;
        dialog = new AlertDialog.Builder(activity, theme)
                .setTitle(title)
                .setMessage(message)
                .setCancelable(false)
                .setNeutralButton(policyButton, null)
                .setPositiveButton(continueButton, (shown, which) -> listener.onContinued())
                .create();
        dialog.setOnDismissListener(shown -> activity.unregisterComponentCallbacks(this));
        dialog.setOnShowListener(shown -> dialog.getButton(AlertDialog.BUTTON_NEUTRAL).setOnClickListener(button -> open()));
        dialog.show();
    }

    @Override public void onConfigurationChanged(Configuration configuration) {
        int next = configuration.uiMode & Configuration.UI_MODE_NIGHT_MASK;
        if (next == night || dialog == null || !dialog.isShowing()) return;
        dialog.setOnDismissListener(null);
        dialog.dismiss();
        present();
    }

    @Override public void onLowMemory() { }

    private void open() {
        try {
            activity.startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url)));
        } catch (ActivityNotFoundException e) {
            Log.e("RiseOnConsent", "No app opens the privacy policy " + url, e);
        }
    }
}