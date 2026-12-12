using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>What a <see cref="UiInput"/> shows: the text (in capitals) or stars (a password).</summary>
    public enum UiInputKind { Text, Password }

    /// <summary>A one-line text field, the kit's input (docs/design-system.md → Parts): a plate like a button's, darker inside, that lights orange while it has the keyboard (the chosen one),
    /// with the pixel font at size 1 or 2 drawn in capitals (the letters typed stay as typed: a nickname's case is the server's business). TextMesh Pro's input field does the typing, so the
    /// caret, selection, paste and the phones' on-screen keyboard (WebGL too) are Unity's. Enter (or the keyboard's Done) raises <see cref="Submitted"/>. Make it with <see cref="Make"/>.</summary>
    public sealed class UiInput : MonoBehaviour
    {
        static readonly FrameStyle Idle = FrameStyle.Bar;

        Image frame;
        int h;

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
            img.sprite = Frames.Plate(h, Idle); img.type = Image.Type.Sliced;
            int side = Frames.PlateBorder(h) + 2 * size;
            var area = Kit.Rect("Text Area", rt, side, 0, w - 2 * side, h);
            area.gameObject.AddComponent<RectMask2D>();
            // the same place as a button's label: the line's top at (h - 7 × size) / 2, then PixelText's own shift of the TextMesh Pro rect
            int top = Pixel.Round((h - 7 * size) / 2f - 1.5f * size) - (PixelFont.Em - PixelFont.Below) * size;
            var text = Kit.Rect("Text", area, 0, top, w - 2 * side, PixelFont.Em * size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = PixelFont.Asset(size, false);
            text.fontSize = PixelFont.Em * size;
            text.fontStyle = FontStyles.UpperCase;   // the font holds capitals only (docs/design-system.md → Letters)
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.margin = Vector4.zero;
            text.richText = false; text.parseCtrlCharacters = false; text.extraPadding = false;
            text.characterSpacing = 0; text.raycastTarget = false;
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
            field.customCaretColor = true; field.caretColor = Palette.Chosen; field.caretWidth = 2 * size;
            var selection = Palette.Chosen; selection.a = 90;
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
            ui.frame = img; ui.h = h; ui.Field = field;
            field.onSubmit.AddListener(_ => ui.Submitted?.Invoke());
            field.onSelect.AddListener(_ => ui.Light(true));
            field.onDeselect.AddListener(_ => ui.Light(false));
            go.SetActive(true);
            return ui;
        }

        /// <summary>Gives the field the keyboard.</summary>
        public void Focus()
        {
            Field.Select();
            Field.ActivateInputField();
        }

        void Light(bool on) => frame.sprite = Frames.Plate(h, on ? FrameStyle.Accent : Idle);
    }
}
