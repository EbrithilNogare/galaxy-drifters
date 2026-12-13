using GD.Core.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>A ship class drawn as the Mining Office's plan, from its data alone (data/ships.json): the hull round its grid of inner cells, the engine slots under it, the laser slots
    /// on its sides, and the decks it has. The same drawing large in the garage's middle and small on the strip of every class.</summary>
    static class Blueprint
    {
        static readonly Color32 Engine = Palette.Hex("#4fd1c5"), Laser = Palette.Hex("#ff6a5f");

        /// <summary>Draws the plan centred on (cx, cy), at most w × h units. <paramref name="dim"/>: a class out of reach, drawn faint.</summary>
        public static void Draw(Transform parent, float cx, float cy, float w, float h, ShipShape s, bool dim)
        {
            float c = Mathf.Floor(Mathf.Min(w / (s.W + 2.6f), h / (s.H + 2.4f)));
            if (c < 2) return;
            float a = dim ? .35f : 1f, hw = (s.W + .8f) * c, hh = (s.H + 1.1f) * c, x0 = cx - hw / 2f, y0 = cy - hh / 2f - c * .3f;
            Kit.Card(parent, x0, y0, hw, hh, Mathf.Max(2, (int)(c * .6f)), new FrameStyle(Palette.A(Palette.Holo, .8f * a), Palette.A(Palette.Hex("#0b3442"), .5f * a), Palette.A(Palette.Ink, a)));
            float gx = cx - s.W * c / 2f, gy = y0 + .7f * c;
            var cell = new FrameStyle(Palette.A(Palette.Holo, .45f * a), Palette.A(Palette.Holo, .08f * a));
            for (var j = 0; j < s.H; j++)
                for (var i = 0; i < s.W; i++)
                    Kit.Card(parent, gx + i * c + 1, gy + j * c + 1, c - 2, c - 2, Mathf.Max(1, (int)(c / 6)), cell);
            for (var e = 0; e < s.Engines; e++)   // under the hull, spread across it
            {
                float ex = cx - hw / 2f + hw * (e + .5f) / s.Engines - c * .3f;
                Kit.Card(parent, ex, y0 + hh + 1, c * .6f, c * .55f, 1, FrameStyle.Tint(Palette.A(Engine, a), .9f * a, .3f));
            }
            for (var o = 0; o < s.Outer; o++)   // half on each side, from the nose down
            {
                var left = o % 2 == 0;
                float ox = left ? x0 - c * .55f : x0 + hw + 1, oy = y0 + c * .6f + (o / 2) * c * 1.2f;
                Kit.Card(parent, ox, oy, c * .5f, c * .9f, 1, FrameStyle.Tint(Palette.A(Laser, a), .9f * a, .3f));
            }
            if (s.Floors > 1 && c >= 12) Kit.Text(parent, s.Floors + " decks", cx, y0 + hh + c * .8f + 2, Palette.A(Palette.Label, a), Mathf.Clamp(c / 14f, .6f, 1f), .5f);
        }
    }
}
