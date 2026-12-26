using GD.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.Features.Jump.View
{
    /// <summary>What the in-flight jump panel shows: the neighbour the arc leads to, which way it lies (degrees from east toward north, the Sim's), the cells in the store, and the charge (0: not charging; else 1 to <see cref="JumpPanel.Segments"/> lit, with the seconds left).</summary>
    public readonly struct JumpLook
    {
        public readonly string Name;
        public readonly float Degrees;
        /// <summary>The fuel cells in the store; <see cref="Free"/>: this pilot's jumps cost none.</summary>
        public readonly int Cells, Lit, SecondsLeft;
        /// <summary>The Lode the jump costs beside the cell (0: no toll), and how much of it the pilot can pay.</summary>
        public readonly int Toll, Pays;
        public const int Free = -1;

        public JumpLook(string name, float degrees, int cells, int lit, int secondsLeft, int toll = 0, int pays = 0) { Name = name; Degrees = degrees; Cells = cells; Lit = lit; SecondsLeft = secondsLeft; Toll = toll; Pays = pays; }

        public bool Charging => Lit > 0;
    }

    /// <summary>The jump panel at the bottom centre (docs/design-system.md): a glass card with corner brackets, the HUD's hexagon key on its left (an arrow in its middle turned toward the neighbour, north up like the world; lit while it charges,
    /// and then a stop mark), and beside it "Jump to" and the neighbour's name. Under the name either what a jump costs (one cell, and how many the store holds; red when it holds none) or, while charging, ten cells of light that fill
    /// one by one like a capacitor; the card opens to the right then, for the seconds left as one big number (the key stays under the finger). A jump with a toll has one line more, in the light of Lode (amber when the pilot has less). Built for desktop and phone (larger parts, size-2 text, the key a finger high).</summary>
    public static class JumpPanel
    {
        /// <summary>How many lights the charge strip has.</summary>
        public const int Segments = 10;
        /// <summary>The countdown's size: the one large thing of the card.</summary>
        const float CountSize = 4f;

        /// <summary>The panel in <paramref name="root"/>'s art area, <paramref name="lift"/> GUI units over its place (the panels under it at the bottom); returns the key (the press sends <paramref name="press"/>; <paramref name="toll"/>: the line about the toll, null for none), the card and, while charging, the big number (its pivot is its middle: JumpView makes it beat).</summary>
        public static (UiButton key, Image card, RectTransform count) Build(UiRoot root, JumpLook look, int tapMin, float lift, UnityAction press, string toll = null)
        {
            bool big = root.Big;
            float k = big ? 1.5f : 1f, ts = big ? 2f : 1f;
            int pad = R(12 * k), gap = R(12 * k), keyH = big ? Mathf.Max(tapMin + 8, R(60 * k)) : 48, keyW = Mathf.CeilToInt(Frames.HexWidth(keyH));
            float nameSize = ts * 1.6f;
            int segW = R(9 * k), segH = R(7 * k), segGap = R(2 * k), strip = Segments * segW + (Segments - 1) * segGap;
            string cost = look.Cells == JumpLook.Free ? (toll == null ? "Free jump" : "No cell needed") : look.Cells > 0 ? "1 cell  -  " + look.Cells + " in store" : "No fuel cell";
            int colW = Mathf.Max(Mathf.Max(UiFont.WidthUnits(look.Name, nameSize), UiFont.WidthUnits("Jump to", ts)), Mathf.Max(UiFont.WidthUnits(cost, ts * .9f), strip));
            float tollH = toll == null ? 0f : R(8 * k) + UiFont.Cap * ts, textH = UiFont.Cap * ts + R(6 * k) + UiFont.Cap * nameSize + R(8 * k) + Mathf.Max(segH, UiFont.Cap * ts * .9f) + tollH;
            if (toll != null) colW = Mathf.Max(colW, UiFont.WidthUnits(toll, ts));
            int inner = Mathf.Max(keyH, Mathf.CeilToInt(textH));
            int w = pad + keyW + gap + colW + pad, h = pad + inner + pad, countW = look.Charging ? UiFont.WidthUnits("10", CountSize * k) : 0, wide = look.Charging ? w + gap + countW : w;
            var card = Kit.Card(root.Art, Pixel.Round((root.Width - w) / 2f), root.Height - h - R(16 * k) - lift, wide, h, 5, FrameStyle.Glass);
            card.raycastTarget = true;   // a press on the panel is the panel's, not a flight order
            Kit.CardBrackets(card.transform, wide, h, R(8 * k), Palette.A(Palette.Holo, .8f));

            var key = Kit.HexButton(card.transform, pad, pad + (inner - keyH) / 2, keyH, "", press, ts, look.Charging ? "Stop" : "Jump", 1.2f * k);
            key.SetOn(look.Charging);
            foreach (var img in key.GetComponentsInChildren<Image>(true))
                if (img.name == "Icon Jump")   // north up, as the world: the arrow points where the neighbour lies, turned about its own middle
                {
                    var rt = img.rectTransform;
                    rt.pivot = new Vector2(.5f, .5f);
                    rt.anchoredPosition += new Vector2(rt.sizeDelta.x / 2f, -rt.sizeDelta.y / 2f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, look.Degrees);
                }

            float x = pad + keyW + gap, cap = UiFont.Cap;
            float top = pad + (inner - textH) / 2f;
            Kit.Text(card.transform, "Jump to", x, top, Palette.Label, ts);
            float nameY = top + cap * ts + R(6 * k);
            Kit.Text(card.transform, look.Name, x, nameY, Palette.White, nameSize, 0f, look.Charging ? TextLook.Glow : TextLook.Plain);
            float lineY = nameY + cap * nameSize + R(8 * k);
            if (toll != null) Kit.Text(card.transform, toll, x, top + textH - cap * ts, look.Pays < look.Toll ? Palette.Amber : Palette.LodeText, ts);   // also while it charges: nobody pays what was not said
            if (!look.Charging)
            {
                Kit.Text(card.transform, cost, x, lineY, look.Cells > 0 ? Palette.Dim : Palette.Bad, ts * .9f);
                return (key, card, null);
            }
            float segY = lineY + (cap * ts * .9f - segH) / 2f;
            for (int i = 0; i < Segments; i++)
            {
                float sx = x + i * (segW + segGap);
                bool on = i < look.Lit;
                if (on) Kit.Glow(card.transform, sx, segY, segW, segH, 2, Palette.A(Palette.Holo, .6f), R(3 * k));
                Kit.Track(card.transform, sx, segY, segW, segH, on ? Charged : FrameStyle.Row);
            }
            var count = Kit.Rect("Countdown", card.transform, w + countW / 2f, h / 2f, 0, 0);
            Kit.Text(count, look.SecondsLeft.ToString(), 0f, -cap * CountSize * k / 2f, look.SecondsLeft <= JumpCharge.Last ? Palette.White : Palette.Holo, CountSize * k, .5f, TextLook.Glow);
            return (key, card, count);
        }

        /// <summary>A light of the strip that is charged: filled with the hologram's light.</summary>
        static readonly FrameStyle Charged = new FrameStyle(Palette.Holo, Palette.A(Palette.Holo, .8f), Palette.Ink);

        static int R(float v) => Mathf.RoundToInt(v);
    }
}
