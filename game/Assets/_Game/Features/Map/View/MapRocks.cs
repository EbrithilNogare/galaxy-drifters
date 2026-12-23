using GD.Core.Sim;
using GD.UI;

namespace GD.Features.Map.View
{
    public sealed partial class MapScreen
    {
        string rocksHidden;   // the words why the System level shows no rocks, or null: it shows them

        /// <summary>Under the system's name, where it has ore: which skill shows the rocks, until it is learned (<see cref="Core.View.HudSlots.RocksHidden"/>).</summary>
        void RockNote(string system)
        {
            rocksHidden = view.Driver.Sim is { } sim ? view.Hud.RocksHidden?.Invoke(sim, view.Player) : null;
            if (rocksHidden == null) return;
            foreach (var f in view.Hud.Fields)
            {
                if (f.System != system || f.Ores.Length == 0) continue;
                float size = big ? 2f : 1f, y = big ? 50 : 42;
                foreach (var line in UiWords.Wrap(rocksHidden, 130 * size, size)) { Say(layer, line, 16, y, Palette.Dim, size).name = "Rocks hidden"; y += 12 * size; }   // beside the circle, never into it
                return;
            }
        }

        /// <summary>A rock (never a wreck) the player has no scanner for.</summary>
        bool RockHidden(World world, int id) => rocksHidden != null && world.Pickups.Has(id) && !world.Pickups.Get(id).IsWreck;
    }
}
