using System;
using System.Collections.Generic;

namespace GD.Features.Achievements.Sim
{
    /// <summary>One cell of the achievements' honeycomb, in axial hexagon coordinates (design/gdd.html comb): <see cref="Q"/> across, <see cref="R"/> down, <see cref="Ring"/> steps from the middle.</summary>
    public readonly struct HoneyCell
    {
        public readonly int Q, R, Ring;
        public HoneyCell(int q, int r, int ring) { Q = q; R = r; Ring = ring; }
    }

    /// <summary>The honeycomb of the Achievements screen (decisions 2026-12-06 and 2026-12-07): one big hexagon of cells round a middle cell, cut into six touching triangles, one per kind, each facing its own edge.
    /// The grid is the smallest whose triangles hold the largest kind (<paramref name="most"/> achievements). Each cell goes to the side whose spoke it is nearest, so the six turn a little like a pinwheel;
    /// a side's cells are sorted from the middle outward (then by how far they sit off the spoke), so a kind fills from the middle out. A port of <c>comb</c> in design/gdd.html. Engine-free, so the layout is tested.</summary>
    public static class Honeycomb
    {
        /// <summary>The direction side 0 to 5 faces, degrees (screen angles: 0 east, 90 down): the six kinds clockwise from the upper left.</summary>
        public const int SideCount = 6;

        public static int Aim(int side) => side switch { 0 => -120, 1 => 180, 2 => 120, 3 => 60, 4 => 0, _ => -60 };

        /// <summary>The rings the grid needs for <paramref name="most"/> cells on a side.</summary>
        public static int Rings(int most)
        {
            var r = 1;
            while (r * (r + 1) / 2 < most) r++;
            return r;
        }

        /// <summary>The cells of each of the six sides, in the order of <see cref="Aim"/>.</summary>
        public static List<HoneyCell>[] Sides(int most)
        {
            var rings = Rings(most);
            var sides = new List<HoneyCell>[SideCount];
            var offs = new List<(HoneyCell cell, double off)>[SideCount];
            for (var i = 0; i < SideCount; i++) { sides[i] = new List<HoneyCell>(); offs[i] = new List<(HoneyCell, double)>(); }
            for (var q = -rings; q <= rings; q++)
                for (var r = -rings; r <= rings; r++)
                {
                    var t = -q - r;
                    if ((q == 0 && r == 0) || Math.Abs(t) > rings) continue;
                    var a0 = Math.Atan2(Math.Sqrt(3) * (r + q / 2.0), 1.5 * q) * 180 / Math.PI;
                    var a = a0 + (q == 0 || r == 0 || t == 0 ? 30 : 0);
                    var k = Mod(Math.Floor(a / 60 + 0.5) * 60 + 540, 360) - 180;
                    var side = SideOf((int)(k == -180 ? 180 : k));
                    var off = Math.Abs(Mod(a - k + 540, 360) - 180);
                    offs[side].Add((new HoneyCell(q, r, (Math.Abs(q) + Math.Abs(r) + Math.Abs(t)) / 2), off));
                }
            for (var i = 0; i < SideCount; i++)
            {
                offs[i].Sort((u, v) => u.cell.Ring != v.cell.Ring ? u.cell.Ring.CompareTo(v.cell.Ring) : u.off.CompareTo(v.off));
                foreach (var (cell, _) in offs[i]) sides[i].Add(cell);
            }
            return sides;
        }

        static int SideOf(int degrees) { for (var i = 0; i < SideCount; i++) if (Aim(i) == degrees) return i; throw new InvalidOperationException("no side faces " + degrees); }

        static double Mod(double x, double m) => ((x % m) + m) % m;
    }
}
