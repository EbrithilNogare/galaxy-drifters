using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>The small parts the Lab menu designs share, all from the kit's sprites and colours: panels, bars, glass tubes, lines, pins, keys (each key counted as a tap target), hexagon dials,
    /// and the moment's words as LabText would write them.</summary>
    public static partial class LabMenuR5
    {
        static readonly FrameStyle Glass = FrameStyle.Screen, Row = FrameStyle.Row, Chosen = new FrameStyle(Palette.Chosen, Palette.Hex("#2e1a0aff"));   // solid: the room never shows through words

        internal static UiText T(Transform p, string text, float x, float y, Color32? c = null, float size = 1, float align = 0, TextLook look = TextLook.Plain) => Kit.Text(p, text, x, y, c ?? Palette.Text, size, align, look);
        internal static int Wd(string text, float size) => UiFont.WidthUnits(text, size);

        /// <summary>A glass panel (6-unit corners) or card (4).</summary>
        internal static Image Panel(Transform p, float x, float y, float w, float h, FrameStyle? style = null, int corner = 6) => Kit.Card(p, x, y, w, h, corner, style ?? Glass);

        /// <summary>A plain rect in one colour (lines, pins, ticks, fills).</summary>
        internal static Image Fill(Transform p, float x, float y, float w, float h, Color32 c)
        {
            var img = Kit.Rect("Fill", p, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        internal static Image HLine(Transform p, float x0, float x1, float y, Color32 c, float t = 1) => Fill(p, Mathf.Min(x0, x1), y, Mathf.Abs(x1 - x0) + t, t, c);
        internal static Image VLine(Transform p, float x, float y0, float y1, Color32 c, float t = 1) => Fill(p, x, Mathf.Min(y0, y1), t, Mathf.Abs(y1 - y0) + t, c);

        /// <summary>A line from a to b with one corner: across first, then down (or down first).</summary>
        internal static void Elbow(Transform p, Vector2 a, Vector2 b, Color32 c, bool acrossFirst = true, float t = 1)
        {
            if (acrossFirst) { HLine(p, a.x, b.x, a.y, c, t); VLine(p, b.x, a.y, b.y, c, t); }
            else { VLine(p, a.x, a.y, b.y, c, t); HLine(p, a.x, b.x, b.y, c, t); }
        }

        /// <summary>A small round dot (a pin's head, a node).</summary>
        internal static Image Dot(Transform p, float cx, float cy, float d, Color32 c)
        {
            var img = Kit.Rect("Dot", p, cx - d / 2f, cy - d / 2f, d, d).gameObject.AddComponent<Image>();
            img.sprite = Frames.Disc(); img.color = c; img.raycastTarget = false;
            return img;
        }

        /// <summary>A pin from a plate's bottom (x, y0) down to the machine (y1), its head a dot.</summary>
        static void Pin(Transform p, float x, float y0, float y1, Color32 c) { VLine(p, x, y0, y1, Palette.A(c, .7f)); Dot(p, x + .5f, y1, 4, c); }

        /// <summary>The design system's bar in any colour: a dark track with a thin edge, the fill with a soft light.</summary>
        internal static void Bar(Transform p, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Card(p, x, y, w, h, 2, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var fw = Mathf.Max(h, Mathf.Round(w * Mathf.Clamp01(share)));
            Kit.Glow(p, x, y, fw, h, 2, Palette.A(c, .3f), 3);
            Kit.Card(p, x, y, fw, h, 2, new FrameStyle(c, Palette.A(c, .85f)));
        }

        /// <summary>A bar with words on it (a job: its name left, its time right).</summary>
        static void WordBar(Transform p, float x, float y, float w, float h, float share, Color32 c, string left, string right, float size)
        {
            Bar(p, x, y, w, h, share, c);
            var ty = y + (h - UiFont.Cap * size) / 2f;
            T(p, left, x + 5 * size, ty, Palette.Text, size, 0, TextLook.Rim);
            if (right != null) T(p, right, x + w - 5 * size, ty, Palette.Text, size, 1, TextLook.Rim);
        }

        /// <summary>A tall glass tube of gas (the Tube bench): the liquid glows to its share, marks at a quarter, a half and three quarters.</summary>
        static void Tube(Transform p, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Card(p, x, y, w, h, Mathf.Min(4, (int)(w / 3)), new FrameStyle(Palette.A(Palette.Holo, .35f), Palette.Hex("#03090de8")));
            var fh = Mathf.Round((h - 2) * Mathf.Clamp01(share));
            Fill(p, x + 1, y + h - 1 - fh, w - 2, fh, Palette.A(c, .8f));
            Fill(p, x + 1, y + h - 1 - fh, w - 2, 1, Palette.White);
            for (var q = 1; q <= 3; q++) Fill(p, x + 1, y + h - 1 - Mathf.Round((h - 2) * q / 4f), Mathf.Max(2, w * .3f), 1, Palette.A(Palette.Holo, .55f));
        }

        /// <summary>A key (counted as a tap target): label and/or icon; lit when on.</summary>
        static UiButton Key(S s, Transform p, float x, float y, int w, int h, string label, float size, string icon = null, bool on = false)
        {
            var b = Kit.Button(p, x, y, w, h, label, null, size, icon, size * .8f);
            b.SetOn(on);
            s.TapAt("key " + (label ?? icon), h);
            return b;
        }

        /// <summary>A hexagon standing on a point, h high, centred: glass, the progress as light along its edge from the top point, an icon; the words under it.</summary>
        internal static void Dial(Transform p, float cx, float cy, int h, float share, Color32 c, string icon, bool lit = false)
        {
            var w = Frames.HexWidth(h);
            if (lit) Img(p, Frames.HexGlow(h, 6, Palette.A(c, .45f)), cx - w / 2f - 6, cy - h / 2f - 6, w + 12, h + 12, Color.white);
            Img(p, Frames.Hex(h, new FrameStyle(Palette.A(c, lit ? .9f : .3f), Palette.Hex("#06161ee8"))), cx - w / 2f, cy - h / 2f, w, h, Color.white);
            var ring = Img(p, Frames.HexRing(h, 2f), cx - w / 2f, cy - h / 2f, w, h, c, Image.Type.Filled);
            ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true; ring.fillAmount = Mathf.Max(.02f, share);
            if (icon != null) { var i = Kit.Icon(p, icon, cx, cy - h * .12f, h / 44f); i.color = c; }
        }

        internal static Image Img(Transform p, Sprite sp, float x, float y, float w, float h, Color32 c, Image.Type type = Image.Type.Simple)
        {
            var img = Kit.Rect("Img", p, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sp; img.color = c; img.type = type; img.raycastTarget = false;
            return img;
        }

        internal static Image Ico(Transform p, string id, float cx, float cy, float k, Color32 c) { var i = Kit.Icon(p, id, cx, cy, k); i.color = c; return i; }

        /// <summary>The screen's own top: the Lab icon and title top left, Close top right (the frame every screen has).</summary>
        static void Frame(S s, bool title = true)
        {
            var k = s.Big ? 1.6f : 1f;
            if (title) { Ico(s.Root, "Lab", 16 * k, 16 * k, .9f * k, Palette.Holo); T(s.Root, "Lab", 32 * k, 12 * k, Palette.Menu, 1.4f * k); }
            var c = s.Big ? s.Tap : 24;
            Key(s, s.Root, s.W - c - 8, 6, c, c, null, k, "Close");
        }

        // ---- the moment's words

        static string Ld(long n) => Num(n) + " LD";
        static string Amount(Gas g) => Num(g.Amount) + "/" + Num(g.Cap);
        static string Rate(Gas g) => "+" + g.PerHour + "/H";
        static string UpTitle(Moment m) => m.UpGas.Name + " collector " + m.UpFrom + " → " + m.UpTo;
        static string UpPaid(Moment m) => m.UpGasCost + " " + m.UpGas.Symbol + " + " + Ld(m.UpLode);
        static string NextStep(Moment m) => "Level " + (m.UpTo + 1) + ": " + m.NextGas + " " + m.UpGas.Symbol + " + " + Ld(m.NextLode) + ", " + Time(m.NextSeconds);
        static string AwayLine(Moment m) { var t = ""; foreach (var g in m.Gases) t += (t.Length > 0 ? "  " : "") + "+" + Num(g.Away) + " " + g.Symbol; return t; }
        static string QueueLine(Moment m) => "Queue " + m.Queue.Count + "/" + m.Slots;
    }
}
