using GD.Core.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>A race's station whose language the player does not speak (docs/design/09-world.md → Languages): the goods stand in the hall, but over them a sign says what is missing: whose language it is, how many pieces of
    /// their books are found, and what to do next. Fuel cells are still sold on their own tab.</summary>
    public sealed partial class TradeScreen
    {
        /// <summary>The ship is over a dock that does not trade with the player yet.</summary>
        bool Foreign(Simulation sim, out Dock dock) => Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out dock) && Speech.Locked(sim.World, view.Player, dock);

        /// <summary>How far the language of this dock is, for the screen's key: it opens the moment the lab is done.</summary>
        long Heard(Simulation sim) => Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var dock)
            ? (long)Speech.Of(sim.World, view.Player, dock.Race) * 1009 + BookPieces.Of(sim.World, view.Player, dock.Race).Have : 0;

        void NoWords(Simulation sim, in Dock dock)
        {
            float pad = 12 * zf, pw = Mathf.Min(w - 16 * z, 330 * zf);
            var how = Speech.Of(sim.World, view.Player, dock.Race);
            var (have, need) = BookPieces.Of(sim.World, view.Player, dock.Race);
            var counts = how == Tongue.Unknown && need > 0;
            var ph = (counts ? 104 : 76) * zf;
            var sign = Kit.Card(root, (w - pw) / 2f, top + (h - top - ph) / 2f, pw, ph, 6, FrameStyle.Screen).rectTransform;
            sign.name = "No words";
            Kit.Icon(sign, "Speech", pad + 11 * zf, pad + 11 * zf, 1.1f * zf).color = Palette.Bad;
            var title = Speech.WhyNot(sim.World, view.Player, dock);
            Kit.Text(sign, title, pad + 30 * zf, pad + 4 * zf, Palette.White, Mathf.Min(1.5f * zf, (pw - 2 * pad - 30 * zf) / UiFont.Width(title, 1f)));
            var hint = Speech.Hint(sim.World, view.Player, dock);
            Kit.Text(sign, hint, pad, pad + 34 * zf, Palette.Label, Mathf.Min(zf, (pw - 2 * pad) / UiFont.Width(hint, 1f)));
            if (counts)
            {
                var row = Kit.StatRow(sign, pad, pad + 52 * zf, Mathf.RoundToInt(pw - 2 * pad), Mathf.RoundToInt(16 * zf), Mathf.RoundToInt(12 * zf), "Speech", Palette.Holo, zf, Mathf.RoundToInt(44 * zf));
                row.Set(have, need, 0f);
            }
            Kit.Text(sign, "Fuel cells and repairs need no words.", pad, ph - pad - 8 * zf, Palette.Dim, .9f * zf);
        }
    }
}
