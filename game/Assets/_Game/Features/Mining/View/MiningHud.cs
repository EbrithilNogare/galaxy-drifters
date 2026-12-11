using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Mining.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Mining.View
{
    /// <summary>The cargo readout, a placeholder for the real HUD (a later card): one bar of the UI kit, third row at the top left (docs/design/07-ui-controls.md → GUI:
    /// HP, shield, cargo; Combat draws the first two). It is its own canvas, so removing the feature takes it away.</summary>
    public sealed class MiningHud
    {
        /// <summary>Top left: the same x and row pitch in every placeholder readout (Combat's HP and shield sit above this bar).</summary>
        public const int X = 6, Y = 38, W = 150, H = 16;

        readonly UiBar bar;

        MiningHud(UiBar bar) { this.bar = bar; }

        public static MiningHud Create(ViewContext view)
        {
            var root = UiRoot.Create("Mining HUD", 10);
            return new MiningHud(Kit.Bar(root.Art, X, Y, W, H, BarKind.Cargo, "CARGO"));
        }

        public void Draw(Simulation sim, int player)
        {
            var holds = sim.World.Find<Hold>();
            if (holds == null || !holds.Has(player)) return;
            ref var hold = ref holds.Get(player);
            bar.Set(hold.Items.Total, hold.Capacity);
        }
    }
}
