using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The stations on the chart of a system, and the planets that make room for them.</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The station's mark: a small ring, the same size at every scale (the station is 105 cells, but the chart is about where things are, and a true-size disc hid the inner planets), exactly where the station is:
        /// a tap on it flies there. Its name beside it.</summary>
        void Stations()
        {
            string name = null;
            foreach (var b in view.Hud.Here.Bodies) if (b.Station) name = b.Name.ToUpperInvariant() + " STATION";
            foreach (var m in deadStars) DeadStar(m);
            foreach (var m in stations)
            {
                var p = Stage(m.Pos);
                var d = StationMark;
                Dot(layer, p.x, p.y, d, Palette.A(Palette.Hex("#0a1220"), .9f));
                Ring(layer, p.x, p.y, d, d, .3f, Palette.Neutral).name = "Station";
                Dot(layer, p.x, p.y, d * .3f, Palette.Neutral);
                labels.Add(new Rect(p.x - d / 2f, p.y - d / 2f, d, d));
                if (!string.IsNullOrEmpty(m.Name)) Label(m.Name.ToUpperInvariant(), p, d / 2f, Palette.Menu, false);
                else if (name != null) Label(name, p, d / 2f, Palette.Menu, false);
            }
        }

        readonly List<MapMark> stations = new List<MapMark>(), deadStars = new List<MapMark>();

        void FindStations()
        {
            stations.Clear(); deadStars.Clear();
            if (view.Driver.Sim == null) return;
            view.Hud.CollectMarks(view.Driver.Sim, view.Player, stations);
            foreach (var m in stations) if (m.Kind == MapKind.DeadStar) deadStars.Add(m);
            stations.RemoveAll(m => m.Kind != MapKind.Station);
        }

        /// <summary>Where a planet's mark is drawn: on its orbit, but the planet of a station makes room for the station's ring, which stands where the station is.</summary>
        Vector2 PlanetAt(SketchBody b)
        {
            var at = new Vector2(mapX + b.Orbit * cellPx * Mathf.Cos(b.Angle), mapY - b.Orbit * cellPx * Mathf.Sin(b.Angle));
            if (!b.Station) return at;
            foreach (var m in stations)
            {
                var from = at - Stage(m.Pos); var clear = (StationMark + PlanetSize(b)) / 2f + 1f;
                if (from.magnitude < clear) at = Stage(m.Pos) + (from.sqrMagnitude > .01f ? from.normalized : new Vector2(-.7071f, .7071f)) * clear;
            }
            return at;
        }
    }
}
