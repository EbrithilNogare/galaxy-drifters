using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.UI
{
    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>The parts of the GUI (docs/design-system.md → Parts), made from code. Every position and size is in GUI units, measured from the
    /// parent's top-left corner (or the corner you name); nothing is a prefab and no picture is a file. Screens are built from these and
    /// <see cref="UiRoot"/>; a missing part is added here in the same style.</summary>
    public static class Kit
    {
        /// <summary>A child rect x, y units in from the corner of its parent, w × h.</summary>
        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h, Corner corner = Corner.TopLeft)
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

        /// <summary>How large a cut corner really is: as asked on a desktop, twice that on a phone (the user, 2026-12-23), and never more than a third of a small box. The one place that knows it: every box, key and notch asks here.</summary>
        public static int CutOf(Transform inside, int cut, float w, float h) => Mathf.Clamp(cut * Twice(inside), 1, Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(w, h) / 3f)));

        static int Twice(Transform inside) => inside && inside.GetComponentInParent<UiRoot>(true) is { Big: true } ? 2 : 1;

        /// <summary>A panel, card or row of any size: its top-left and bottom-right corners cut (<paramref name="corner"/> units: 5 for a panel, 4 for a card, 3 for a small row), a flat fill and a thin edge.</summary>
        public static Image Card(Transform parent, float x, float y, float w, float h, int corner = 4, FrameStyle? style = null, Corner at = Corner.TopLeft)
        {
            var img = Rect("Card", parent, x, y, w, h, at).gameObject.AddComponent<Image>();
            img.sprite = Frames.Cut(CutOf(parent, Mathf.Min(corner, UiButton.Cut), w, h), style ?? FrameStyle.Row); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>The track or the fill of a thin gauge: the only shape with softened corners (a box is a <see cref="Card"/>).</summary>
        public static Image Track(Transform parent, float x, float y, float w, float h, FrameStyle style)
        {
            var img = Rect("Track", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = Frames.Panel(2, style); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>A notched panel (<see cref="Frames.Notch"/>): the status panel and the menu screens. w and h must be at least twice the notch's border.</summary>
        public static Image Notch(Transform parent, float x, float y, float w, float h, (int c, int j, int g) size, FrameStyle? style = null, Corner at = Corner.TopLeft)
        {
            var img = Rect("Notch", parent, x, y, w, h, at).gameObject.AddComponent<Image>();
            var twice = Twice(parent);
            img.sprite = Frames.Notch((size.c * twice, size.j * twice, size.g * twice), style ?? FrameStyle.Glass); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>A strip or label that is a square with two cut corners (<see cref="Frames.Cut"/>): the currencies, the place name.</summary>
        public static Image Cut(Transform parent, float x, float y, float w, float h, int c, FrameStyle? style = null, Corner at = Corner.TopLeft)
        {
            var img = Rect("Cut", parent, x, y, w, h, at).gameObject.AddComponent<Image>();
            img.sprite = Frames.Cut(CutOf(parent, c, w, h), style ?? FrameStyle.Glass); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>A soft light round a rect (a lit key, a panel over the world that should read as projected light).</summary>
        public static Image Glow(Transform parent, float x, float y, float w, float h, int corner, Color32 colour, int reach = 4)
        {
            var img = Rect("Glow", parent, x - reach, y - reach, w + 2 * reach, h + 2 * reach).gameObject.AddComponent<Image>();
            img.sprite = Frames.Glow(corner, reach, colour); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>A hexagon plate pointed left and right (hexagons pointed left and right, used by proposal pictures). w should be at least <see cref="Frames.PlateMinWidth"/>.</summary>
        public static Image Plate(Transform parent, float x, float y, float w, int h, FrameStyle? style = null, Corner corner = Corner.TopLeft)
        {
            var img = Rect("Plate", parent, x, y, w, h, corner).gameObject.AddComponent<Image>();
            img.sprite = Frames.Plate(h, style ?? FrameStyle.Row); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        /// <summary>A filled hexagon w × h in one colour, pointed left and right.</summary>
        public static Image Hex(Transform parent, float x, float y, float w, int h, Color32 color)
        {
            var img = Plate(parent, x, y, w, h, new FrameStyle(color, color, color));
            img.name = "Hex";
            return img;
        }

        /// <summary>Text. x is the point it is aligned to (align 0 left, .5 middle, 1 right), y the top of its capitals; the line is 7 × size units high.
        /// Size 1 on desktop, 2 for titles and on phones, 3 or 4 for one thing per screen. <paramref name="look"/>: <see cref="TextLook.Rim"/> for text over the world.</summary>
        public static UiText Text(Transform parent, string s, float x, float y, Color32? color = null, float size = 1, float align = 0, TextLook look = TextLook.Plain)
        {
            var rt = Rect("Text", parent, 0, 0, 0, 0);
            var t = rt.gameObject.AddComponent<UiText>();
            t.Setup(s, size, align, look, x, y, color ?? Palette.Text);
            return t;
        }

        /// <summary>An icon centred on (cx, cy), 24 × k units, tinted pale cyan (the currencies keep their own colours).</summary>
        public static Image Icon(Transform parent, string id, float cx, float cy, float k = 1)
        {
            float s = Icons.Size * k;
            var img = Rect("Icon " + id, parent, cx - s / 2f, cy - s / 2f, s, s).gameObject.AddComponent<Image>();
            img.sprite = Icons.Sprite(id); img.raycastTarget = false;
            img.color = Icons.Coloured(id) ? Color.white : (Color)Palette.Ink;
            return img;
        }

        /// <summary>A bar w × h, label and value on it; or, given <paramref name="labelW"/> and <paramref name="valueW"/>, a thin track with the words outside it (the HUD).</summary>
        public static UiBar Bar(Transform parent, float x, float y, int w, int h, BarKind kind, string label = "", float size = 1, int labelW = 0, int valueW = 0)
        {
            var rt = Rect("Bar " + kind, parent, x, y, w, h);
            var bar = rt.gameObject.AddComponent<UiBar>();
            bar.Init(kind, w, h, size, label, labelW, valueW);
            return bar;
        }

        /// <summary>A stat row w × h: a coloured icon and a slanted bar <paramref name="barH"/> high with "value/max" inside (the HUD's status, the Fit screen's stats); which effects it shows: <see cref="UiStatRow.Init"/>.</summary>
        public static UiStatRow StatRow(Transform parent, float x, float y, int w, int h, int barH, string icon, Color32 colour, float size, int numbers,
            bool hits = false, bool repairs = false, bool fills = false, int deltaW = 0, bool tenths = false, bool showMax = true)
        {
            var row = Rect("Stat " + icon, parent, x, y, w, h).gameObject.AddComponent<UiStatRow>();
            row.Init(icon, colour, w, h, barH, size, numbers, hits, repairs, fills, deltaW, tenths, showMax);
            return row;
        }

        /// <summary>A hexagon key standing on a point, <paramref name="h"/> high (the HUD's menu): the icon above, the label under it; x, y its top-left corner.</summary>
        public static UiButton HexButton(Transform parent, float x, float y, int h, string label, UnityAction click, float size, string icon, float iconScale)
        {
            var w = Mathf.CeilToInt(Frames.HexWidth(h));
            var b = Button(parent, x, y, w, h, label, click, size, icon, iconScale, Corner.TopLeft, h);
            return b;
        }

        /// <summary>A key: the label and/or an icon in its middle (both: the icon above, the label under it, as the menu row).</summary>
        public static UiButton Button(Transform parent, float x, float y, int w, int h, string label, UnityAction click, float size = 1, string icon = null, float iconScale = 1, Corner corner = Corner.TopLeft, int hex = 0)
        {
            var rt = Rect("Button " + (label?.Length > 0 ? label : icon), parent, x, y, w, h, corner);
            var img = rt.gameObject.AddComponent<Image>();
            if (hex > 0) { img.sprite = Frames.Hex(hex, FrameStyle.Key); img.alphaHitTestMinimumThreshold = .1f; }
            else { img.sprite = Frames.Cut(CutOf(parent, UiButton.Cut, w, h), FrameStyle.Key); img.type = Image.Type.Sliced; }
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.15f, 1.15f, 1.15f), pressedColor = new Color(0.75f, 0.75f, 0.75f), selectedColor = Color.white,
                disabledColor = new Color(1, 1, 1, 0.45f), colorMultiplier = 1, fadeDuration = 0.05f,
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (click != null) button.onClick.AddListener(click);
            var ui = rt.gameObject.AddComponent<UiButton>();
            ui.Init(img, button, w, h, size, label ?? "", icon, iconScale, hex);
            return ui;
        }

        /// <summary>The width a key needs for its label: the words and room on both sides.</summary>
        public static int KeyWidth(string label, float size, int min = 0) => Mathf.Max(min, UiFont.WidthUnits(label, size) + Mathf.RoundToInt(16 * size));

        /// <summary>A row of tabs (the Missions style): keys as wide as their words, the chosen one lit. A press lights its key at once (the choice shows without the screen being made again), then calls
        /// <paramref name="pick"/>. Returns the keys, left to right.</summary>
        public static List<UiButton> Tabs(Transform parent, float x, float y, int h, string[] names, int chosen, System.Action<int> pick, float size = 1, int gap = 4, int least = 0)
        {
            var list = new List<UiButton>();
            for (var i = 0; i < names.Length; i++)
            {
                var index = i;
                var w = KeyWidth(names[i], size, least > 0 ? least : h * 2);   // least: the narrowest key, for a long row
                var b = Button(parent, x, y, w, h, names[i], () =>
                {
                    for (var j = 0; j < list.Count; j++) if (list[j]) list[j].SetOn(j == index);
                    pick(index);
                }, size);
                b.SetOn(i == chosen);
                list.Add(b);
                x += w + gap;
            }
            return list;
        }

        /// <summary>One row of a settings table: the name on the left, the choices on the right, a rule under it. On a narrow page the choices go under the name. <paramref name="y"/> moves to the next row.</summary>
        public static List<UiButton> Choices(RectTransform pane, string title, string[] names, int chosen, System.Action<int> pick, ref int y, float size, int keyHeight, int gap, int w)
        {
            var keys = 0;
            foreach (var n in names) keys += KeyWidth(n, size, keyHeight * 2) + gap;
            var under = keys > w * .62f;
            var top = Row(pane, title, under, ref y, size, keyHeight, gap, w);
            return Tabs(pane, under ? 4 : w - keys + gap, top, keyHeight, names, chosen, pick, size, gap);
        }

        /// <summary>The same row with a slider (<see cref="UiSlider"/>) over three fifths of the page.</summary>
        public static UiSlider SliderRow(RectTransform pane, string title, int from, int to, int step, int value, ref int y, float size, int keyHeight, int gap, int w, System.Func<int, string> words = null)
        {
            var top = Row(pane, title, false, ref y, size, keyHeight, gap, w);
            var wide = Mathf.RoundToInt(w * .62f);
            return Slider(pane, w - wide - 4, top, wide, keyHeight, from, to, step, value, size, words);
        }

        /// <summary>A row's name and the rule under it; returns the top of what stands in it.</summary>
        static int Row(RectTransform pane, string title, bool under, ref int y, float size, int keyHeight, int gap, int w)
        {
            int words = Mathf.RoundToInt(UiFont.Cap * size), rowH = under ? words + 2 * gap + keyHeight : keyHeight + 2 * gap;
            Text(pane, title, 4, under ? y + gap : y + (rowH - words) / 2f, Palette.Text, size);
            var top = under ? y + 2 * gap + words : y + gap;
            y += rowH;
            Rule(pane, 0, y, w);
            y += gap + 1;
            return top;
        }

        /// <summary>A number the player drags, from <paramref name="from"/> to <paramref name="to"/> in steps; <paramref name="words"/> writes it (null: the number alone).</summary>
        public static UiSlider Slider(Transform parent, float x, float y, int w, int h, int from, int to, int step, int value, float size = 1, System.Func<int, string> words = null)
        {
            var slider = Rect("Slider", parent, x, y, w, h).gameObject.AddComponent<UiSlider>();
            slider.Init(w, h, from, to, step, value, size, words);
            return slider;
        }

        /// <summary>Corner brackets on a <see cref="Card"/> w × h (its transform; the same <paramref name="corner"/>): they follow its cut corners.</summary>
        public static Image CardBrackets(Transform card, float w, float h, int length, Color32 color, int thick = 1, int corner = UiButton.Cut, float inset = 0)
        {
            var img = Rect("Brackets", card, inset, inset, w - 2 * inset, h - 2 * inset).gameObject.AddComponent<Image>();
            img.sprite = Frames.CutBrackets(CutOf(card, corner, w, h), length, thick); img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = false;
            return img;
        }

        /// <summary>Four corner brackets round a rect (the ore tap's shape): L lines <paramref name="length"/> units long and <paramref name="thick"/> wide.</summary>
        public static UiRects Brackets(Transform parent, float x, float y, int w, int h, int length, Color32 color, int thick = 1)
        {
            var rects = Rect("Brackets", parent, x, y, w, h).gameObject.AddComponent<UiRects>();
            rects.raycastTarget = false;
            rects.Add(0, 0, length, thick, color); rects.Add(0, 0, thick, length, color);
            rects.Add(w - length, 0, length, thick, color); rects.Add(w - thick, 0, thick, length, color);
            rects.Add(0, h - thick, length, thick, color); rects.Add(0, h - length, thick, length, color);
            rects.Add(w - length, h - thick, length, thick, color); rects.Add(w - thick, h - length, thick, length, color);
            return rects;
        }

        /// <summary>A label in a small glass tab with two cut corners: the place name under the map, the name of a key. Centred on x; y is its top. Returns the pill.</summary>
        public static Image Banner(Transform parent, string text, float x, float y, Color32 color, float size = 1)
        {
            int h = Mathf.RoundToInt(UiFont.Cap * size + 8 * size), w = UiFont.WidthUnits(text, size) + Mathf.RoundToInt(14 * size);
            var pill = Cut(parent, Pixel.Round(x - w / 2f), y, w, h, Mathf.Max(3, h / 3), new FrameStyle(Palette.A(color, .5f), Palette.A(Palette.Glass, .85f), Palette.A(color, .8f)));
            Text(pill.transform, text, w / 2f, (h - UiFont.Cap * size) / 2f, color, size, .5f);
            return pill;
        }

        /// <summary>The top of a window w wide: a bar that drags it (<see cref="UiMove"/>) and the cross at its right end, <paramref name="cross"/> units large <paramref name="edge"/> in from the right and <paramref name="top"/> from the top. Make it before what stands in the bar.
        /// <paramref name="help"/>: a key left of the cross that explains the window, a question mark or, with <paramref name="helpWords"/>, those words (<see cref="HelpWidth"/>); null: none.</summary>
        public static UiMove TitleBar(RectTransform window, int w, int high, int cross, int edge, int top, UnityAction close, System.Action moved, UnityAction help = null, string helpWords = null)
        {
            var bar = Rect("Title bar", window, 0, 0, w, high).gameObject.AddComponent<Image>();
            bar.color = Color.clear; bar.canvasRenderer.cullTransparentMesh = false;
            Button(window, w - edge - cross, top, cross, cross, null, close, cross > 30 ? 2 : 1, "Close", cross / 30f);
            if (help != null)
            {
                var wide = HelpWidth(cross, helpWords);
                Button(window, w - edge - cross - wide, top, wide - HelpGap(cross), cross, helpWords, help, HelpSize(cross), helpWords == null ? "Help" : null, cross / 30f).name = "Button Help";
            }
            return UiMove.On(window, bar.gameObject, high, cross + 2 * edge, moved);
        }

        static int HelpGap(int cross) => cross > 30 ? 8 : 4;
        static float HelpSize(int cross) => cross > 30 ? 2f : 1f;

        /// <summary>The room the help key of a <see cref="TitleBar"/> takes left of the cross, its gap included.</summary>
        public static int HelpWidth(int cross, string words) => HelpGap(cross) + (words == null ? cross : KeyWidth(words, HelpSize(cross), cross));

        /// <summary>Darkens everything behind a panel; a press on it is yours to catch (add a Button).</summary>
        public static Image Dim(Transform parent, float alpha = 0.6f)
        {
            var rt = Rect("Dim", parent, 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.005f, 0.02f, 0.03f, alpha);
            return img;
        }

        /// <summary>A thin rule across a panel (between rows of a table).</summary>
        public static Image Rule(Transform parent, float x, float y, float w, float alpha = .18f)
        {
            var img = Rect("Rule", parent, x, y, w, 1).gameObject.AddComponent<Image>();
            img.color = Palette.A(Palette.Holo, alpha); img.raycastTarget = false;
            return img;
        }
    }
}
