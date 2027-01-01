using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>What a <see cref="UiInput"/> shows: the text (in capitals) or stars (a password).</summary>
    public enum UiInputKind { Text, Password }

    /// <summary>A one-line text field, the kit's input (docs/design-system.md → Parts): a dark field with a thin edge that lights while it has the keyboard,
    /// with the GUI's font at size 1 or 2 drawn in capitals (the letters typed stay as typed: a nickname's case is the server's business). TextMesh Pro's input field does the typing, so the
    /// caret, selection, paste and the phones' on-screen keyboard (WebGL too) are Unity's. Enter (or the keyboard's Done) raises <see cref="Submitted"/>. Make it with <see cref="Make"/>.</summary>
    public sealed class UiInput : MonoBehaviour
    {
        static readonly FrameStyle Idle = FrameStyle.Field;

        Image frame;
        const int Cut = 4;   // its cut corners, as a key's
        /// <summary>The space left and right of the text, times the size.</summary>
        public const int Side = 6;
        int cut;

        public TMP_InputField Field { get; private set; }

        /// <summary>Enter was pressed in the field (or Done on a phone's keyboard).</summary>
        public event Action Submitted;

        public string Text { get => Field.text; set => Field.text = value ?? ""; }
        public bool Interactable { get => Field.interactable; set => Field.interactable = value; }

        /// <summary>A field x, y art pixels from the parent's top-left corner, w × h; the text at <paramref name="size"/> (1 on desktop, 2 on phones); at most <paramref name="maxLength"/> characters;
        /// <paramref name="allowed"/> (when given) drops every other character as it is typed or pasted.</summary>
        public static UiInput Make(Transform parent, int x, int y, int w, int h, int size, UiInputKind kind, int maxLength, Func<char, bool> allowed = null)
        {
            var rt = Kit.Rect("Input " + kind, parent, x, y, w, h);
            var go = rt.gameObject;
            go.SetActive(false);   // the input field makes its caret when it is enabled: everything must be in place first
            var img = go.AddComponent<Image>();
            var c = Kit.CutOf(parent, Cut, w, h);
            img.sprite = Frames.Cut(c, Idle); img.type = Image.Type.Sliced;
            int side = Side * size;
            // the text area and the text are stretched over the field with their pivot in the middle, as TextMesh Pro's own input field is made: its caret and its scrolling measure the text
            // against the area in those terms (with the kit's top-left corners the caret was drawn above the field, cut off by the mask)
            var area = Stretch("Text Area", rt, side, 0);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Stretch("Text", area, 0, 0).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = UiFont.Asset();
            text.fontSharedMaterial = UiFont.Material(TextLook.Plain);
            text.fontSize = UiFont.FontSize(size);
            text.fontStyle = FontStyles.UpperCase;   // the GUI writes capitals (docs/design-system.md → Letters)
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.margin = Vector4.zero;
            text.richText = false; text.parseCtrlCharacters = false; text.extraPadding = false;
            text.characterSpacing = UiFont.Tracking; text.raycastTarget = false;
            text.color = Palette.Text;
            var field = go.AddComponent<TMP_InputField>();
            field.textViewport = area;
            field.textComponent = text;
            field.targetGraphic = img;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.contentType = kind == UiInputKind.Password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            field.characterLimit = maxLength;
            if (allowed != null) field.onValidateInput = (s, at, c) => allowed(c) ? c : '\0';
            field.shouldHideMobileInput = false; field.shouldHideSoftKeyboard = false;   // phones (the web build too) type with their own on-screen keyboard; Done submits
            field.customCaretColor = true; field.caretColor = Palette.Holo; field.caretWidth = 2 * size;
            var selection = Palette.Holo; selection.a = 90;
            field.selectionColor = selection;
            field.onFocusSelectAll = false;
            field.restoreOriginalTextOnEscape = false;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = Color.white, pressedColor = Color.white, selectedColor = Color.white,
                disabledColor = new Color(1, 1, 1, 0.4f), colorMultiplier = 1, fadeDuration = 0.05f,
            };
            var ui = go.AddComponent<UiInput>();
            ui.frame = img; ui.cut = c; ui.Field = field;
            field.onSubmit.AddListener(_ => ui.Submitted?.Invoke());
            field.onSelect.AddListener(_ => ui.Light(true));
            field.onDeselect.AddListener(_ => ui.Light(false));
            go.SetActive(true);
            return ui;
        }

        /// <summary>A child stretched over its parent, <paramref name="x"/> in from the sides and <paramref name="y"/> from the top and bottom, its pivot in the middle.</summary>
        static RectTransform Stretch(string name, Transform parent, float x, float y)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f);
            r.offsetMin = new Vector2(x, y); r.offsetMax = new Vector2(-x, -y);
            return r;
        }

        /// <summary>True while any text field has the keyboard: a letter typed there must not open a screen or fly the ship.</summary>
        public static bool Typing
        {
            get
            {
                var events = UnityEngine.EventSystems.EventSystem.current;
                var selected = events ? events.currentSelectedGameObject : null;
                return selected && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
            }
        }

        /// <summary>Gives the field the keyboard.</summary>
        public void Focus()
        {
            Field.Select();
            Field.ActivateInputField();
        }

        /// <summary>The web page lays its own field over this one (CloudSave's PageForm) and shows the text: this one keeps its frame and its text, but draws no letters and takes no press.</summary>
        public void Cover()
        {
            Field.textComponent.color = Color.clear;
            frame.raycastTarget = false;
        }

        /// <summary>Lights the frame, as while the field has the keyboard.</summary>
        public void Light(bool on) => frame.sprite = Frames.Cut(cut, on ? FrameStyle.Lit : Idle);
    }
}
