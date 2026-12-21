using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The System level's marks for places an order sends the player to (see <see cref="Goals"/>).</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The places orders send the player to (<see cref="MapKind.Goal"/>: Missions says it while a delivery is aboard): a small amber ring on the chart with the name beside it;
        /// the chart is made again each time the Map is opened.</summary>
        void Goals()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var list = new System.Collections.Generic.List<MapMark>();
            view.Hud.CollectMarks(sim, view.Player, list);
            foreach (var m in list)
            {
                if (m.Kind != MapKind.Goal) continue;
                var p = Stage(m.Pos);
                var d = StationMark;
                var colour = Palette.Hex("#ff9f3a");
                Halo(layer, p.x, p.y, d * 2.4f, Palette.A(colour, .3f));
                Ring(layer, p.x, p.y, d, d, .3f, colour).name = "Goal";
                Dot(layer, p.x, p.y, d * .3f, colour);
                labels.Add(new Rect(p.x - d / 2f, p.y - d / 2f, d, d));
                if (!string.IsNullOrEmpty(m.Name)) Label(m.Name.ToUpperInvariant(), p, d / 2f, colour, false);
            }
        }
    }
}
