using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>The System level's sky: the star in the light of its own sun (a black hole as a dark disc with a lit rim), and the system's ice rings as a pale band strewn with ice (Core's <see cref="IceRingSketch"/>: the feature
    /// that lays them out tells them).</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The ice rings drawn on the chart now.</summary>
        public int IceRingsShown { get; private set; }

        readonly List<(Vector2 at, float gap, Color32 colour)> iceNames = new List<(Vector2, float, Color32)>();

        void Star(SystemSketch sketch)
        {
            if (sketch.Sunless) return;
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

        /// <summary>A star that went out (the feature that knows says it): a black disc as big as it is, with a last dull ring of ember, and its name.</summary>
        void DeadStar(in MapMark m)
        {
            var p = Stage(m.Pos);
            var d = Mathf.Max(11f * ts, 2f * m.Radius * cellPx);
            Halo(layer, p.x, p.y, d * 2.4f, Palette.A(Palette.Hex("#7a2f14"), .3f));
            Dot(layer, p.x, p.y, d, Palette.Hex("#020203"));
            Ring(layer, p.x, p.y, d, d, .1f, Palette.Hex("#8a4326")).name = "Dead star";
            labels.Add(new Rect(p.x - d / 2f, p.y - d / 2f, d, d));
            if (!string.IsNullOrEmpty(m.Name)) Label(m.Name.ToUpperInvariant(), p, d / 2f, Palette.Menu, false);
        }

        void IceRings(string system)
        {
            IceRingsShown = 0;
            iceNames.Clear();
            MapLines band = null;
            MapDots ice = null;
            foreach (var ring in view.Hud.IceRings)
            {
                if (ring.System != system) continue;
                if (!band)
                {
                    band = Kit.Rect("Ice ring", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapLines>(); band.raycastTarget = false;
                    ice = Kit.Rect("Ice", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapDots>(); ice.raycastTarget = false;
                }
                var mid = Stage(ring.Middle);
                float r = ring.Radius * cellPx, wide = Mathf.Max(5f * ts, ring.Width * cellPx);
                Vector2 Out(float turn, float far) => mid + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
                const int Sides = 120;
                for (var i = 0; i < Sides; i++) band.Add(Out(i * Mathf.PI * 2f / Sides, r), Out((i + 1) * Mathf.PI * 2f / Sides, r), wide, Palette.A(ring.Color, .045f));
                var count = Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * 2f * r / (2f * ts)), 60, 900);
                for (var i = 0; i < count; i++)   // the same scatter every time: each speck by its number alone
                {
                    float side = Scatter(i * 3 + 1), size = Scatter(i * 3 + 2);
                    var p = Out((i + Scatter(i * 3)) / count * Mathf.PI * 2f, r + (side - .5f) * wide * 1.15f);
                    ice.Add(p.x, p.y, ts * Mathf.Lerp(1f, 2.6f, size * size), Palette.A(ring.Color, .45f + .5f * size));
                }
                iceNames.Add((Out(Mathf.PI / 4f, r), wide / 2f, ring.Color));   // south-east (the belt names itself north-west)
                IceRingsShown++;
            }
        }

        static float Scatter(int n) { var v = Mathf.Sin(n * 12.9898f + 1f) * 43758.5453f; return v - Mathf.Floor(v); }

        /// <summary>The rings' names, once the marks are placed, so a name keeps off them.</summary>
        void IceNames()
        {
            foreach (var (at, gap, colour) in iceNames) Label("ICE RING", at, gap, colour, false);
        }
    }
}
