using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The System level's sky: the star in the light of its own sun (a black hole as a dark disc with a lit rim), and the system's ice lanes as a pale band strewn with ice (Core's <see cref="LaneSketch"/>: the feature
    /// that lays them out tells them).</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The ice lanes drawn on the chart now.</summary>
        public int LanesShown { get; private set; }

        readonly List<(Vector2 at, float gap, Color32 colour)> laneNames = new List<(Vector2, float, Color32)>();

        void Star(SystemSketch sketch)
        {
            if (sketch.Hole)
            {
                Halo(layer, mapX, mapY, 60 * ts, Palette.A(Palette.Chosen, .35f));
                Dot(layer, mapX, mapY, 11 * ts, Palette.Hex("#020306"));
                Ring(layer, mapX, mapY, 14 * ts, 14 * ts, .09f, Palette.Hex("#ffb060"));
                return;
            }
            var said = sketch.StarGlow.a > 0;   // no sun said: a warm yellow one
            Halo(layer, mapX, mapY, 70 * ts, Palette.A(said ? sketch.StarGlow : Palette.Hex("#ffe9b0"), .55f)).name = "Star glow";
            Dot(layer, mapX, mapY, 11 * ts, said ? sketch.StarCore : Palette.Hex("#fff2cc")).name = "Star";
        }

        void Lanes(string system)
        {
            LanesShown = 0;
            laneNames.Clear();
            MapLines band = null;
            MapDots ice = null;
            foreach (var lane in view.Hud.Lanes)
            {
                if (lane.System != system) continue;
                if (!band)
                {
                    band = Kit.Rect("Ice lane", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>(); band.raycastTarget = false;
                    ice = Kit.Rect("Ice", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapDots>(); ice.raycastTarget = false;
                }
                Vector2 a = Stage(lane.From), b = Stage(lane.To), along = b - a;
                var wide = Mathf.Max(5f * ts, lane.Width * cellPx);
                var across = new Vector2(-along.y, along.x).normalized;
                band.Add(a, b, wide, Palette.A(lane.Color, .045f));
                var count = Mathf.Clamp(Mathf.RoundToInt(along.magnitude / (2f * ts)), 8, 200);
                for (var i = 0; i < count; i++)   // the same scatter every time: each speck by its number alone
                {
                    float side = Scatter(i * 3 + 1), size = Scatter(i * 3 + 2);
                    var p = a + along * ((i + Scatter(i * 3)) / count) + across * ((side - .5f) * wide * 1.15f);
                    ice.Add(p.x, p.y, ts * Mathf.Lerp(1f, 2.6f, size * size), Palette.A(lane.Color, .45f + .5f * size));
                }
                laneNames.Add(((a.y < b.y ? a : b) + new Vector2(0f, 6f * ts), wide / 2f, lane.Color));   // by its northern end, clear of the star
                LanesShown++;
            }
        }

        static float Scatter(int n) { var v = Mathf.Sin(n * 12.9898f + 1f) * 43758.5453f; return v - Mathf.Floor(v); }

        /// <summary>The lanes' names, once the marks are placed, so a name keeps off them.</summary>
        void LaneNames()
        {
            foreach (var (at, gap, colour) in laneNames) Label("ICE LANE", at, gap, colour, false);
        }
    }
}
