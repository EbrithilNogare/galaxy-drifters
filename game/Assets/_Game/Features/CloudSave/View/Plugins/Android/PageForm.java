package gd;

import android.app.Activity;
import android.content.Context;
import android.graphics.Color;
import android.graphics.Typeface;
import android.os.Build;
import android.text.Editable;
import android.text.InputFilter;
import android.text.InputType;
import android.text.TextWatcher;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.WindowManager;
import android.view.autofill.AutofillManager;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.widget.EditText;
import android.widget.FrameLayout;
import com.unity3d.player.UnityPlayer;

/**
 * The Android app's fields of an Account form: real text fields over the game, so a password manager can fill and save them (C# side: PageForm.cs; the web's twin: PageForm.jslib).
 * They are see-through: the game draws their frames under them. Nothing here logs, stores or sends what is typed: C# reads it, and it is emptied when the form goes.
 * Unity's thread calls the public methods; everything with a view runs on Android's.
 */
public final class PageForm {
    private static final Object LOCK = new Object();
    private static String spec = "";
    private static String[] values = new String[0];   // what the fields hold, for Unity's thread
    private static boolean changed, sent, busy, answerDue;
    private static int focus = -1;

    private static Layer layer;   // Android's thread only
    private static EditText[] inputs = new EditText[0];
    private static int softInput;

    /** The see-through layer the fields lie on: a press beside them is the game's, and takes the keyboard away. */
    private static final class Layer extends FrameLayout {
        Layer(Context context) {
            super(context);
            setFocusableInTouchMode(true);   // takes the focus from a field without giving it to the next one
        }

        @Override public boolean dispatchTouchEvent(MotionEvent e) {
            boolean taken = super.dispatchTouchEvent(e);
            if (!taken && e.getActionMasked() == MotionEvent.ACTION_DOWN) leave();
            return taken;
        }

        @Override public boolean onTouchEvent(MotionEvent e) { return false; }
    }

    /** 1 a new form, 0 the same form was open and stays, -1 there is no window. */
    public static int open(final String page) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return -1;
        final String[] lines = page.split("\n");
        synchronized (LOCK) {
            if (spec.equals(page)) return 0;   // the game made its screen again: what is typed stays
            spec = page;
            values = new String[lines.length - 1];
            java.util.Arrays.fill(values, "");
            changed = sent = busy = answerDue = false;
            focus = -1;
        }
        activity.runOnUiThread(() -> {
            remove(activity, false);
            layer = new Layer(activity);
            inputs = new EditText[lines.length - 1];
            for (int i = 0; i < inputs.length; i++) {
                inputs[i] = field(activity, lines[i + 1].split("\t", -1), i, i == inputs.length - 1);
                layer.addView(inputs[i], new FrameLayout.LayoutParams(1, 1));
            }
            softInput = activity.getWindow().getAttributes().softInputMode;
            // the game moves its own window above the keyboard (UiLift); before Android 11 it cannot know how high that is, so the system moves everything
            activity.getWindow().setSoftInputMode(Build.VERSION.SDK_INT >= Build.VERSION_CODES.R
                ? WindowManager.LayoutParams.SOFT_INPUT_ADJUST_NOTHING : WindowManager.LayoutParams.SOFT_INPUT_ADJUST_PAN);
            activity.addContentView(layer, new FrameLayout.LayoutParams(FrameLayout.LayoutParams.MATCH_PARENT, FrameLayout.LayoutParams.MATCH_PARENT));
            layer.requestFocus();
        });
        return 1;
    }

    /** One field from its line of the page's text (AccountFields.Page): name, autocomplete word, "secret" or "plain", the most characters, label. */
    private static EditText field(Activity activity, String[] part, final int index, boolean last) {
        final EditText input = new EditText(activity);
        boolean secret = part[2].equals("secret"), fresh = part[1].equals("new-password");
        input.setVisibility(View.INVISIBLE);   // until it has its place
        input.setBackground(null);
        input.setPadding(0, 0, 0, 0);
        input.setIncludeFontPadding(false);
        input.setGravity(Gravity.CENTER_VERTICAL | Gravity.START);
        input.setTextColor(Color.WHITE);
        input.setSingleLine(true);
        input.setInputType(InputType.TYPE_CLASS_TEXT | (secret ? InputType.TYPE_TEXT_VARIATION_PASSWORD : InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS));
        input.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));   // after the input type, which gives a password its own
        if (!secret) input.setAllCaps(true);   // the GUI writes capitals; the letters stay as typed
        input.setFilters(new InputFilter[] { new InputFilter.LengthFilter(Integer.parseInt(part[3])) });
        input.setContentDescription(part[4]);
        input.setImeOptions((last ? EditorInfo.IME_ACTION_GO : EditorInfo.IME_ACTION_NEXT) | EditorInfo.IME_FLAG_NO_EXTRACT_UI | EditorInfo.IME_FLAG_NO_FULLSCREEN);
        input.setAutofillHints(!secret ? View.AUTOFILL_HINT_USERNAME : fresh ? "newPassword" : View.AUTOFILL_HINT_PASSWORD);
        input.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_YES);
        input.addTextChangedListener(new TextWatcher() {
            @Override public void beforeTextChanged(CharSequence s, int start, int count, int after) { }
            @Override public void onTextChanged(CharSequence s, int start, int before, int count) { }
            @Override public void afterTextChanged(Editable s) {
                synchronized (LOCK) { if (index < values.length) { values[index] = s.toString(); changed = true; } }
            }
        });
        input.setOnFocusChangeListener((view, has) -> {
            synchronized (LOCK) { if (has) focus = index; else if (focus == index) focus = -1; }
        });
        input.setOnEditorActionListener((view, action, key) -> {
            if (action != EditorInfo.IME_ACTION_GO) return false;   // Next: Android goes to the next field
            send();
            return true;
        });
        return input;
    }

    /** Field `index`: its box in parts of the screen, the space beside its text and its letters in parts of the screen's height. */
    public static void place(final int index, final float left, final float top, final float width, final float height, final float side, final float letters) {
        ui(() -> {
            if (layer == null || index >= inputs.length) return;   // the button after the last field stays the game's
            int w = layer.getWidth(), h = layer.getHeight();
            if (w == 0) { layer.post(() -> place(index, left, top, width, height, side, letters)); return; }   // not laid out yet
            EditText input = inputs[index];
            FrameLayout.LayoutParams box = new FrameLayout.LayoutParams(Math.round(width * w), Math.round(height * h));
            box.leftMargin = Math.round(left * w);
            box.topMargin = Math.round(top * h);
            box.gravity = Gravity.TOP | Gravity.LEFT;
            input.setLayoutParams(box);
            input.setPadding(Math.round(side * h), 0, Math.round(side * h), 0);
            input.setTextSize(TypedValue.COMPLEX_UNIT_PX, letters * h);
            input.setVisibility(View.VISIBLE);
        });
    }

    /** Bit 0: sent since the last look; bit 1: typed or filled since then; from bit 2: which field has the keyboard, from 1. */
    public static int look() {
        synchronized (LOCK) {
            int state = (sent ? 1 : 0) | (changed ? 2 : 0) | (focus + 1) << 2;
            sent = changed = false;
            return state;
        }
    }

    public static String value(int index) {
        synchronized (LOCK) { return index < values.length ? values[index] : ""; }
    }

    public static void set(final int index, final String text) {
        synchronized (LOCK) { if (index < values.length) values[index] = text; }
        ui(() -> { if (index < inputs.length) inputs[index].setText(text); });
    }

    public static void focus(final int index) {
        ui(() -> { if (index < inputs.length) inputs[index].requestFocus(); });
    }

    public static void send() {
        synchronized (LOCK) { if (busy) return; sent = answerDue = true; }
        ui(PageForm::leave);
    }

    public static void busy(final boolean on) {
        synchronized (LOCK) { busy = on; }
        ui(() -> { for (EditText input : inputs) input.setEnabled(!on); });
    }

    /** Answered, and the form is still here: the sign in failed, so nothing is offered to be saved and the passwords are typed again. */
    public static void empty() {
        synchronized (LOCK) { answerDue = false; }
        ui(PageForm::emptySecrets);
    }

    public static void close() {
        final boolean worked;
        synchronized (LOCK) { worked = answerDue; spec = ""; values = new String[0]; changed = sent = answerDue = false; focus = -1; }
        final Activity activity = UnityPlayer.currentActivity;
        ui(() -> remove(activity, worked));
    }

    /** Takes the fields away; worked: the form was sent and accepted, so the password manager may offer to save it. */
    private static void remove(Activity activity, boolean worked) {
        if (layer == null) return;
        leave();
        AutofillManager autofill = activity.getSystemService(AutofillManager.class);
        if (autofill != null) { if (worked) autofill.commit(); else autofill.cancel(); }
        ((android.view.ViewGroup) layer.getParent()).removeView(layer);
        emptySecrets();
        layer = null;
        inputs = new EditText[0];
        activity.getWindow().setSoftInputMode(softInput);
    }

    private static void leave() {
        if (layer == null) return;
        layer.requestFocus();
        InputMethodManager keyboard = (InputMethodManager) layer.getContext().getSystemService(Context.INPUT_METHOD_SERVICE);
        keyboard.hideSoftInputFromWindow(layer.getWindowToken(), 0);
    }

    private static void emptySecrets() {
        for (EditText input : inputs)
            if ((input.getInputType() & InputType.TYPE_MASK_VARIATION) == InputType.TYPE_TEXT_VARIATION_PASSWORD) input.getText().clear();
    }

    private static void ui(Runnable what) {
        Activity activity = UnityPlayer.currentActivity;
        if (activity != null) activity.runOnUiThread(what);
    }
}
