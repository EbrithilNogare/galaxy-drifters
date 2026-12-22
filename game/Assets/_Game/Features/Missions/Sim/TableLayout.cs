using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>Where the things of a system stand on the table's disc (shares of its radius, the star in the middle): each at its direction from the star, directions nearer than <see cref="HoloTuning.Spread"/>
    /// spread apart (their order round the star kept), its distance compressed (a power of the share of the farthest thing's distance) between the inner and the outer ring, then things still nearer than
    /// <see cref="HoloTuning.Apart"/> pushed apart so they do not pile up. The same things give the same places.</summary>
    public static class TableLayout
    {
        const int Rounds = 40;

        public static void Place(List<TableThing> things, Vec2 star, HoloTuning t)
        {
            var far = 1f;
            foreach (var thing in things) far = Math.Max(far, (thing.At - star).Length);
            var angles = new double[things.Count];
            for (var i = 0; i < things.Count; i++)
            {
                var off = things[i].At - star;
                angles[i] = off.Length > 0.5f ? Math.Atan2(off.Y, off.X) : -Math.PI / 2;
            }
            Spread(angles, t.Spread * Math.PI / 180);
            for (var i = 0; i < things.Count; i++)
            {
                var r = t.Inner + (t.Edge - t.Inner) * (float)Math.Pow((things[i].At - star).Length / far, t.Compress);
                things[i].Disc = new Vec2((float)Math.Cos(angles[i]) * r, (float)Math.Sin(angles[i]) * r);
            }
            for (var round = 0; round < Rounds; round++)
            {
                var moved = false;
                for (var i = 0; i < things.Count; i++)
                    for (var j = 0; j < i; j++)
                    {
                        var off = things[i].Disc - things[j].Disc;
                        var d = off.Length;
                        if (d >= t.Apart - 1e-4f) continue;
                        var way = d > 1e-4f ? off * (1f / d) : new Vec2((float)Math.Cos(i * 2.4), (float)Math.Sin(i * 2.4));
                        var push = way * ((t.Apart - d) / 2f);
                        things[i].Disc = Keep(things[i].Disc + push, t);
                        things[j].Disc = Keep(things[j].Disc - push, t);
                        moved = true;
                    }
                if (!moved) return;
            }
        }

        /// <summary>Pushes neighbouring directions apart to <paramref name="gap"/> (or an even share of the circle) without changing their order round it.</summary>
        static void Spread(double[] angles, double gap)
        {
            var n = angles.Length;
            if (n < 2) return;
            gap = Math.Min(gap, 2 * Math.PI / n);
            var order = new int[n];
            for (var i = 0; i < n; i++) order[i] = i;
            var from = (double[])angles.Clone();
            Array.Sort(order, (a, b) => from[a] != from[b] ? from[a].CompareTo(from[b]) : a.CompareTo(b));
            for (var round = 0; round < 200; round++)
            {
                var moved = false;
                for (var k = 0; k < n; k++)
                {
                    int a = order[k], b = order[(k + 1) % n];
                    var d = angles[b] - angles[a] + (k == n - 1 ? 2 * Math.PI : 0);
                    if (d >= gap - 1e-4) continue;
                    var push = (gap - d) / 2;
                    angles[a] -= push; angles[b] += push;
                    moved = true;
                }
                if (!moved) return;
            }
        }

        static Vec2 Keep(Vec2 p, HoloTuning t)
        {
            var r = p.Length;
            if (r < 1e-4f) return new Vec2(0f, -t.Inner);
            return r < t.Inner ? p * (t.Inner / r) : r > t.Edge ? p * (t.Edge / r) : p;
        }
    }
}
