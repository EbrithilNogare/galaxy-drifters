using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The star classes that are not a plain disc (the "shape" of data/ranks.json; the user's pick "A star dies", design/proposals.html): each painted once per colour into a sprite
    /// <see cref="Extent"/> units round the star's middle, in the units of a badge 58 high. The pulsar is in three parts, so its beams can turn: <see cref="Back"/>, <see cref="Beams"/> and the front
    /// (<see cref="Body"/>). As a component it turns the beams (only in the running game, so the editor's pictures stand still).</summary>
    public sealed class RankShapes : MonoBehaviour
    {
        /// <summary>Half the side of a sprite, in badge units.</summary>
        public const float Extent = 24f;
        public const string Pulsar = "pulsar";
        const int Texels = 5;   // per badge unit
        const float Turn = 20f;   // degrees a second

        static readonly Dictionary<(string, Color32), Sprite> Cache = new();

        void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, -(Time.unscaledTime * Turn % 180f));   // two beams: half a turn is a whole one

        /// <summary>The class's star; for the pulsar only what lies over its beams.</summary>
        public static Sprite Body(string shape, Color32 colour) => Get(shape, colour, p => Paint(p, shape, colour));
        /// <summary>The pulsar's glow, under its beams.</summary>
        public static Sprite Back(Color32 colour) => Get("back", colour, p => p.Glow(15f, colour, .8f));
        public static Sprite Beams(Color32 colour) => Get("beams", colour, p =>
        {
            var c = Lit(colour, .25f);
            p.Beam(-Mathf.PI / 3f, 24f, 7f, c, 1f);
            p.Beam(-Mathf.PI / 3f + Mathf.PI, 24f, 7f, c, 1f);
        });

        static Sprite Get(string key, Color32 colour, Action<Painter> paint)
        {
            if (Cache.TryGetValue((key, colour), out var cached) && cached) return cached;
            var p = new Painter((int)(2 * Extent) * Texels);
            paint(p);
            return Cache[(key, colour)] = Frames.Make(p.Pixels(), p.N, p.N, Vector4.zero, p.N);
        }

        static Color32 Lit(Color32 c, float t) => Color32.Lerp(c, Palette.White, t);

        static void Paint(Painter p, string shape, Color32 c)
        {
            const float tau = Mathf.PI * 2f;
            switch (shape)
            {
                case "wr":   // a hot core throwing off its gas
                    p.Glow(20f, c, .5f);
                    p.Arc(13.5f, .3f, .3f + .8f, c, 1.6f);
                    p.Arc(15f, 2.1f, 2.1f + .6f, c, 1.6f);
                    p.Arc(14f, 3.5f, 3.5f + .9f, c, 1.6f);
                    p.Arc(16f, 5f, 5f + .5f, c, 1.6f);
                    float[] radii = { 9.5f, 6f, 11f, 6.5f, 8.5f, 5.5f, 10.5f, 6f, 9f, 5f, 11.5f, 6.5f, 8f, 5.5f };
                    var blob = new Vector2[radii.Length];
                    for (var i = 0; i < radii.Length; i++) blob[i] = At(i * tau / radii.Length, radii[i]);
                    p.Fill(blob, c, .75f);
                    p.Disc(4.6f, Palette.White);
                    break;
                case "nova":
                    p.Glow(23f, Palette.Hex("#ffb45a"), .75f);
                    var spikes = new Vector2[16];
                    for (var i = 0; i < spikes.Length; i++) spikes[i] = At(-Mathf.PI / 2f + .2f + i * Mathf.PI / 8f, i % 2 == 1 ? 3.6f : i % 4 == 0 ? 21f : 12f);
                    p.Fill(spikes, c, 1f);
                    p.Arc(9f, 0f, tau, Palette.Hex("#ff9a5a"), 1.5f, .95f);
                    p.Disc(5f, Palette.White);
                    break;
                case "neutron":
                    p.Glow(17f, c, .7f);
                    p.Arc(9f, 0f, tau, c, 1.8f);
                    p.Arc(5.8f, 0f, tau, c, 1f, .6f);
                    p.Disc(3.6f, Palette.White);
                    break;
                case Pulsar:
                    p.Ellipse(8.5f, 3f, Mathf.PI / 6f, 0f, tau, Lit(c, .3f), 1.1f);
                    p.Disc(4.2f, Palette.White);
                    break;
                case "bhole":
                    const float r = 7.2f, disk = 17f;
                    p.Glow(r * 2.6f, c, .55f);
                    Half(p, disk, Mathf.PI, tau, c);   // the far half of the ring, the black, the thin light round it, the near half
                    p.Disc(r, Palette.Hex("#000000"));
                    p.Arc(r + .5f, 0f, tau, Lit(c, .6f), 3.3f, .25f);   // the light's soft edge
                    p.Arc(r + .5f, 0f, tau, Lit(c, .6f), 1.3f);
                    Half(p, disk, 0f, Mathf.PI, c);
                    break;
                default: throw new ArgumentException($"no star shape \"{shape}\"");
            }
        }

        static void Half(Painter p, float disk, float from, float to, Color32 c)
        {
            p.Ellipse(disk, disk * .3f, -.22f, from, to, c, 3.4f);
            p.Ellipse(disk, disk * .3f, -.22f, from, to, Lit(c, .75f), 1.3f);
        }

        /// <summary>The point <paramref name="r"/> out at angle <paramref name="a"/> (radians, clockwise from the right: y is down here).</summary>
        static Vector2 At(float a, float r) => new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);

        /// <summary>A square picture round 0, 0 in badge units, y down; each shape is laid over what is there.</summary>
        sealed class Painter
        {
            public readonly int N;
            readonly Vector4[] px;   // colour times alpha, and alpha

            public Painter(int n) { N = n; px = new Vector4[n * n]; }

            void Each(Func<float, float, float> alpha, Color32 colour)
            {
                var c = (Color)colour;
                for (var j = 0; j < N; j++)
                    for (var i = 0; i < N; i++)
                    {
                        var a = Shapes.Clamp01(alpha((i + .5f) / Texels - Extent, (j + .5f) / Texels - Extent));
                        if (a > 0f) px[j * N + i] = new Vector4(c.r * a, c.g * a, c.b * a, a) + px[j * N + i] * (1f - a);
                    }
            }

            static float Cover(float distance) => Shapes.Clamp01(.5f - distance * Texels);

            public void Glow(float r, Color32 colour, float a) => Each((x, y) =>
            {
                var t = Mathf.Sqrt(x * x + y * y) / r * 4f;
                if (t >= 4f) return 0f;
                var k = (int)t;
                return a * Mathf.Lerp(Stop(k), Stop(k + 1), t - k);
            }, colour);

            static float Stop(int k) => k == 0 ? 1f : k == 1 ? .56f : k == 2 ? .25f : k == 3 ? .06f : 0f;

            public void Disc(float r, Color32 colour) => Each((x, y) => Cover(Mathf.Sqrt(x * x + y * y) - r), colour);

            public void Fill(Vector2[] shape, Color32 colour, float a) => Each((x, y) => a * Cover(Shapes.Polygon(x, y, shape)), colour);

            public void Arc(float r, float from, float to, Color32 colour, float width, float a = 1f) => Ellipse(r, r, 0f, from, to, colour, width, a);

            /// <summary>A line along a part of an ellipse, its ends round.</summary>
            public void Ellipse(float rx, float ry, float turn, float from, float to, Color32 colour, float width, float a = 1f)
            {
                var line = new Vector2[49];
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                for (var i = 0; i < line.Length; i++)
                {
                    var t = Mathf.Lerp(from, to, i / (line.Length - 1f));
                    float x = Mathf.Cos(t) * rx, y = Mathf.Sin(t) * ry;
                    line[i] = new Vector2(x * cos - y * sin, x * sin + y * cos);
                }
                float thin = Mathf.Min(rx, ry), reach = width / 2f + 1f / Texels;
                Each((x, y) =>
                {
                    float u = (x * cos + y * sin) / rx, v = (y * cos - x * sin) / ry;
                    if (Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 1f) * thin > reach) return 0f;   // too far from the whole ellipse to be touched
                    var d = float.MaxValue;
                    for (var i = 1; i < line.Length; i++) d = Mathf.Min(d, Shapes.Segment(x, y, line[i - 1], line[i]));
                    return a * Cover(d - width / 2f);
                }, colour);
            }

            /// <summary>A beam: wide at the root, a point at the far end, fading out.</summary>
            public void Beam(float angle, float length, float width, Color32 colour, float from)
            {
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                var shape = new[] { new Vector2(from, -width / 2f), new Vector2(length, -width * .12f), new Vector2(length, width * .12f), new Vector2(from, width / 2f) };
                Each((x, y) =>
                {
                    float along = x * cos + y * sin, across = y * cos - x * sin;
                    var t = Shapes.Clamp01((along - from) / (length - from));
                    var fade = t < .55f ? Mathf.Lerp(1f, .7f, t / .55f) : Mathf.Lerp(.7f, 0f, (t - .55f) / .45f);
                    return fade * Cover(Shapes.Polygon(along, across, shape));
                }, colour);
            }

            public Color32[] Pixels()
            {
                var result = new Color32[px.Length];
                for (var i = 0; i < px.Length; i++)
                {
                    var p = px[i];
                    if (p.w > 0f) result[i] = new Color(p.x / p.w, p.y / p.w, p.z / p.w, p.w);
                }
                return result;
            }
        }
    }
}
