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
        public const int Free = -1;

        public JumpLook(string name, float degrees, int cells, int lit, int secondsLeft) { Name = name; Degrees = degrees; Cells = cells; Lit = lit; SecondsLeft = secondsLeft; }

        public bool Charging => Lit > 0;
    }

    /// <summary>The jump panel at the bottom centre (docs/design-system.md): a glass card with corner brackets, the HUD's hexagon key on its left (an arrow in its middle turned toward the neighbour, north up like the world; lit while it charges,
    /// and then a stop mark), and beside it "Jump to" and the neighbour's name. Under the name either what a jump costs (one cell, and how many the store holds; red when it holds none) or, while charging, ten cells of light that fill
    /// one by one like a capacitor, with the seconds left. Built for desktop and phone (larger parts, size-2 text, the key a finger high).</summary>
    public static class JumpPanel
    {
        /// <summary>How many lights the charge strip has.</summary>
        public const int Segments = 10;

        /// <summary>The panel in <paramref name="root"/>'s art area, <paramref name="lift"/> GUI units over its place (the panels under it at the bottom); returns the key (the press sends <paramref name="press"/>) and the card.</summary>
        public static (UiButton key, Image card) Build(UiRoot root, JumpLook look, int tapMin, float lift, UnityAction press)
        {
            bool big = root.Big;
            float k = big ? 1.5f : 1f, ts = big ? 2f : 1f;
            int pad = R(12 * k), gap = R(12 * k), keyH = big ? Mathf.Max(tapMin + 8, R(60 * k)) : 48, keyW = Mathf.CeilToInt(Frames.HexWidth(keyH));
            float nameSize = ts * 1.6f;
            int segW = R(9 * k), segH = R(7 * k), segGap = R(2 * k), strip = Segments * segW + (Segments - 1) * segGap;
            string cost = look.Cells == JumpLook.Free ? "Free jump" : look.Cells > 0 ? "1 cell  -  " + look.Cells + " in store" : "No fuel cell";
            string left = look.SecondsLeft + " s";
            int colW = Mathf.Max(Mathf.Max(UiFont.WidthUnits(look.Name, nameSize), UiFont.WidthUnits("Jump to", ts)), Mathf.Max(UiFont.WidthUnits(cost, ts * .9f), strip + R(8 * k) + UiFont.WidthUnits("10 s", ts)));
            int w = pad + keyW + gap + colW + pad, h = pad + keyH + pad;
            var card = Kit.Card(root.Art, Pixel.Round((root.Width - w) / 2f), root.Height - h - R(16 * k) - lift, w, h, 6, FrameStyle.Glass);
            card.raycastTarget = true;   // a press on the panel is the panel's, not a flight order
            Kit.Brackets(card.transform, 0, 0, w, h, R(8 * k), Palette.A(Palette.Holo, .8f));

            var key = Kit.HexButton(card.transform, pad, pad, keyH, "", press, ts, look.Charging ? "Stop" : "Jump", 1.2f * k);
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
            float top = pad + (keyH - (cap * ts + R(6 * k) + cap * nameSize + R(8 * k) + Mathf.Max(segH, cap * ts * .9f))) / 2f;
            Kit.Text(card.transform, "Jump to", x, top, Palette.Label, ts);
            float nameY = top + cap * ts + R(6 * k);
            Kit.Text(card.transform, look.Name, x, nameY, Palette.White, nameSize, 0f, look.Charging ? TextLook.Glow : TextLook.Plain);
            float lineY = nameY + cap * nameSize + R(8 * k);
            if (!look.Charging)
            {
                Kit.Text(card.transform, cost, x, lineY, look.Cells > 0 ? Palette.Dim : Palette.Bad, ts * .9f);
                return (key, card);
            }
            float segY = lineY + (cap * ts * .9f - segH) / 2f;
            for (int i = 0; i < Segments; i++)
            {
                float sx = x + i * (segW + segGap);
                bool on = i < look.Lit;
                if (on) Kit.Glow(card.transform, sx, segY, segW, segH, 2, Palette.A(Palette.Holo, .6f), R(3 * k));
                Kit.Card(card.transform, sx, segY, segW, segH, 2, on ? Charged : FrameStyle.Row);
            }
            Kit.Text(card.transform, left, x + strip + R(8 * k), lineY, Palette.Ink, ts * .9f);
            return (key, card);
        }

        /// <summary>A light of the strip that is charged: filled with the hologram's light.</summary>
        static readonly FrameStyle Charged = new FrameStyle(Palette.Holo, Palette.A(Palette.Holo, .8f), Palette.Ink);

        static int R(float v) => Mathf.RoundToInt(v);
    }
}
