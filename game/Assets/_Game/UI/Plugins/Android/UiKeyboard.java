package gd;

import android.app.Activity;
import android.os.Build;
import android.view.View;
import android.view.WindowInsets;
import com.unity3d.player.UnityPlayer;

/** How much of the screen's height the on-screen keyboard covers, 0 to 1 (UiKeyboard.cs). Before Android 11 nothing says it: 0, and the system moves the window by itself. */
public final class UiKeyboard {
    public static float covered() {
        Activity activity = UnityPlayer.currentActivity;
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.R || activity == null) return 0f;
        View window = activity.getWindow().getDecorView();
        WindowInsets insets = window.getRootWindowInsets();
        if (insets == null || window.getHeight() <= 0 || !insets.isVisible(WindowInsets.Type.ime())) return 0f;
        return Math.min(1f, insets.getInsets(WindowInsets.Type.ime()).bottom / (float) window.getHeight());
    }
}
