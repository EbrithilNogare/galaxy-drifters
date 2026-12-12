using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.UI
{
    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>The parts of the GUI (docs/design-system.md → Parts), made from code. Every position and size is in whole art pixels, measured from the
    /// parent's top-left corner (or the corner you name); nothing is a prefab and no picture is a file. Screens are built from these and
    /// <see cref="UiRoot"/>; a missing part is added here in the same style, a copy of design/hud.js.</summary>
    public static class Kit
    {
        /// <summary>A child rect x, y art pixels in from the corner of its parent, w × h.</summary>
        public static RectTransform Rect(string name, Transform parent, int x, int y, int w, int h, Corner corner = Corner.TopLeft)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var right = corner == Corner.TopRight || corner == Corner.BottomRight;
            var bottom = corner == Corner.BottomLeft || corner == Corner.BottomRight;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(right ? 1 : 0, bottom ? 0 : 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(right ? -x : x, bottom ? y : -y);
            return rt;
        }

        /// <summary>Hexagon plate (hud.js frame), pointed left and right. w should be at least <see cref="Frames.PlateMinWidth"/>.</summary>
        public static Image Plate(Transform parent, int x, int y, int w, int h, FrameStyle? style = null, Corner corner = Corner.TopLeft)
        {
            var img = Rect("Plate", parent, x, y, w, h, corner).gameObject.AddComponent<Image>();
            img.sprite = Frames.Plate(h, style ?? FrameStyle.Default); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>Card or panel (hud.js card): fixed corners (6 for a small card, 12 for a panel), straight edges that grow. h at least <see cref="Frames.CardMinHeight"/>.</summary>
        public static Image Card(Transform parent, int x, int y, int w, int h, int corner = 6, FrameStyle? style = null, Corner at = Corner.TopLeft)
        {
            var img = Rect("Card", parent, x, y, w, h, at).gameObject.AddComponent<Image>();
            img.sprite = Frames.Card(corner, style ?? FrameStyle.Default); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>Text (hud.js text). x is the point it is aligned to (align 0 left, .5 middle, 1 right), y the top of a line 7 × size high.
        /// Size 1 on desktop, 2 for titles and on phones, 4 for one thing per screen. rim = black outline, for text over space.</summary>
        public static PixelText Text(Transform parent, string s, float x, float y, Color32? color = null, int size = 1, float align = 0, bool rim = false)
        {
            var rt = Rect("Text", parent, 0, 0, 0, 0);
            var t = rt.gameObject.AddComponent<PixelText>();
            t.Setup(s, size, align, rim, x, y, color ?? Palette.Text);
            return t;
        }

        /// <summary>A menu picture centred on (cx, cy), k times as large (2 on phones).</summary>
        public static Image Icon(Transform parent, string id, float cx, float cy, int k = 1)
        {
            var img = Rect("Icon " + id, parent, Pixel.Round(cx) - 12 * k, Pixel.Round(cy) - 12 * k, Icons.Size * k, Icons.Size * k).gameObject.AddComponent<Image>();
            img.sprite = Icons.Sprite(id, Icons.SoftAlpha); img.raycastTarget = false;
            return img;
        }

        /// <summary>A bar made of hexagon cells (hud.js bar), w × h, label on the left, value on the right.</summary>
        public static UiBar Bar(Transform parent, int x, int y, int w, int h, BarKind kind, string label = "", int size = 1)
        {
            var rt = Rect("Bar " + kind, parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Frames.Plate(h, FrameStyle.Bar); img.type = Image.Type.Sliced; img.raycastTarget = false;
            var bar = rt.gameObject.AddComponent<UiBar>();
            bar.Init(kind, w, h, size, label);
            return bar;
        }

        /// <summary>One hexagon button (hud.js button): the label (size 1 or 2) and/or an icon in its middle. Its height: <see cref="HexHeight"/> for the menu's
        /// hexagons, or any height for a long plate.</summary>
        public static UiButton Button(Transform parent, int x, int y, int w, int h, string label, UnityAction click, int size = 1, string icon = null, int iconScale = 1, Corner corner = Corner.TopLeft)
        {
            var rt = Rect("Button " + label, parent, x, y, w, h, corner);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Frames.Plate(h, FrameStyle.Default); img.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = Color.white, pressedColor = new Color(0.7f, 0.7f, 0.7f), selectedColor = Color.white,
                disabledColor = new Color(1, 1, 1, 0.4f), colorMultiplier = 1, fadeDuration = 0.05f,
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) button.onClick.AddListener(click);
            var ui = rt.gameObject.AddComponent<UiButton>();
            ui.Init(img, button, w, h, size, label);
            if (icon != null) Icon(rt, icon, w / 2f, h / 2f, iconScale);
            return ui;
        }

        /// <summary>A filled hexagon (hud.js hex), w × h, in one colour: the coin of the HUD.</summary>
        public static PixelRects Hex(Transform parent, int x, int y, int w, int h, Color32 color)
        {
            var rects = Rect("Hex", parent, x, y, w, h).gameObject.AddComponent<PixelRects>();
            rects.raycastTarget = false;
            for (var j = 0; j < h; j++) rects.Add(Shapes.Tip(j, h), j, w - 2 * Shapes.Tip(j, h), 1, color);
            return rects;
        }

        /// <summary>A cut crystal w × h (Lode's icon): a dark rim, the left half light and the right half dark, a bright ridge down the middle, pointed at the top and the bottom.</summary>
        public static PixelRects Crystal(Transform parent, int x, int y, int w, int h, Color32 rim, Color32 light, Color32 dark, Color32 ridge)
        {
            var rects = Rect("Crystal", parent, x, y, w, h).gameObject.AddComponent<PixelRects>();
            rects.raycastTarget = false;
            for (var j = 0; j < h; j++)
            {
                var half = CrystalHalf(j, h) * w / 2f;
                int a = Pixel.Round(w / 2f - half), b = Pixel.Round(w / 2f + half), mid = w / 2;
                rects.Add(a, j, b - a, 1, rim);
                if (b - a > 2) rects.Add(a + 1, j, mid - a - 1, 1, light);
                if (b - a > 2) rects.Add(mid, j, b - mid - 1, 1, dark);
                if (b - a > 2) rects.Add(mid - 1, j, 1, 1, ridge);
            }
            return rects;
        }

        /// <summary>The half width (0 to 1 of half the box) of the crystal at row <paramref name="j"/> of <paramref name="h"/>: a short pointed top, the widest at a third, a long point below.</summary>
        static float CrystalHalf(int j, int h)
        {
            var t = (j + .5f) / h;
            return t < .34f ? Mathf.Lerp(.45f, 1f, t / .34f) : Mathf.Lerp(1f, .12f, (t - .34f) / .66f);
        }

        /// <summary>A ring with a core (Antimatter's icon) in a d × d box: the ring in <paramref name="color"/>, the core bright, both on a dark rim.</summary>
        public static PixelRects Orbit(Transform parent, int x, int y, int d, Color32 rim, Color32 color, Color32 core)
        {
            var rects = Rect("Orbit", parent, x, y, d, d).gameObject.AddComponent<PixelRects>();
            rects.raycastTarget = false;
            float c = d / 2f, outer = d / 2f, inner = d / 2f - 1.6f, coreR = Mathf.Max(1f, d / 6f);
            for (var j = 0; j < d; j++)
                for (var i = 0; i < d; i++)
                {
                    var r = Mathf.Sqrt((i + .5f - c) * (i + .5f - c) + (j + .5f - c) * (j + .5f - c));
                    if (r > outer) continue;
                    if (r <= coreR) rects.Add(i, j, 1, 1, core);
                    else if (r >= inner) rects.Add(i, j, 1, 1, color);
                    else if (r >= inner - 1f) rects.Add(i, j, 1, 1, rim);
                }
            return rects;
        }

        /// <summary>A label in a plate of one colour (hud.js banner): the place name under the map, a button's name. Centred on x; y is its top. Returns the plate.</summary>
        public static Image Banner(Transform parent, string text, float x, int y, Color32 color, int size = 1)
        {
            int h = size == 1 ? 16 : 26, w = PixelFont.Width(PixelFont.Normalize(text), size) + (int)(h * 1.5f);
            var plate = Plate(parent, Pixel.Round(x - w / 2f), y, w, h, new FrameStyle(color, color, Palette.Hex("#0e1424e8")));
            Text(plate.transform, text, w / 2f, (h - 7 * size) / 2f, color, size, .5f);
            return plate;
        }

        /// <summary>The height of the menu's hexagon button w wide (hud.js button).</summary>
        public static int HexHeight(int w) => Pixel.Round(w * .88f / 2) * 2;

        /// <summary>Darkens everything behind a panel; a press on it is yours to catch (add a Button).</summary>
        public static Image Dim(Transform parent, float alpha = 0.55f)
        {
            var rt = Rect("Dim", parent, 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, alpha);
            return img;
        }
    }
}
