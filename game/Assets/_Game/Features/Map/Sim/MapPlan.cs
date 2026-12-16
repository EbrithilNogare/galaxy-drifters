using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>One speck of a galaxy's dust: where (in hexagon units from the galaxy's middle, y down) and how bright, 0 to 1.</summary>
    public readonly struct Speck
    {
        public readonly float X, Y, Bright;
        public Speck(float x, float y, float bright) { X = x; Y = y; Bright = bright; }
    }

    /// <summary>A jump link between two systems of a galaxy (indexes into <see cref="MapPlan.Systems"/>), or a black-hole tunnel between two galaxies (<see cref="Tunnel"/>).</summary>
    public readonly struct Link
    {
        public readonly int A, B;
        public readonly bool Tunnel;
        public Link(int a, int b, bool tunnel) { A = a; B = b; Tunnel = tunnel; }
    }

    /// <summary>The rules of the star map, from the data and nothing else: where a system stands (<see cref="Position"/>), who borders whom (<see cref="Neighbours"/>, <see cref="Links"/>), the black-hole tunnels between galaxies
    /// (<see cref="Tunnels"/>) and the dust that draws a galaxy's shape (<see cref="Dust"/>). Every side of a hexagon is a jump to the neighbour on that side; a side with no neighbour is the galaxy's edge.
    /// Travel is not built (M6): the plan says which links exist, never that one can be taken.</summary>
    public sealed partial class MapPlan
    {
        /// <summary>The six sides of a pointy-top hexagon, axial [q, r]: right, up-right, up-left, left, down-left, down-right.</summary>
        static int Dq(int side) => side switch { 0 => 1, 1 => 1, 2 => 0, 3 => -1, 4 => -1, _ => 0 };
        static int Dr(int side) => side switch { 0 => 0, 1 => -1, 2 => -1, 3 => 0, 4 => 1, _ => 1 };
        const float Sqrt3 = 1.7320508f;

        public Galaxy[] Galaxies { get; }
        public StarNode[] Systems { get; }

        readonly float[] px, py;

        public MapPlan(DataSet data)
        {
            Galaxies = new List<Galaxy>(data.Get(Galaxy.Topic())).ToArray();
            Systems = new List<StarNode>(data.Get(StarNode.Topic())).ToArray();
            Problems();
            px = new float[Systems.Length]; py = new float[Systems.Length];
            Lay(MapTuning.Of(data));
        }

        public int GalaxyIndex(string id) { for (var i = 0; i < Galaxies.Length; i++) if (Galaxies[i].Id == id) return i; return -1; }

        public int SystemIndex(string id) { for (var i = 0; i < Systems.Length; i++) if (Systems[i].Id == id) return i; return -1; }

        /// <summary>The systems of a galaxy (indexes), in the file's order.</summary>
        public int[] SystemsOf(string galaxy)
        {
            var list = new List<int>();
            for (var i = 0; i < Systems.Length; i++) if (Systems[i].Galaxy == galaxy) list.Add(i);
            return list.ToArray();
        }

        /// <summary>The system in that hexagon of a galaxy, or -1 (the galaxy's edge).</summary>
        public int At(string galaxy, int q, int r)
        {
            for (var i = 0; i < Systems.Length; i++) if (Systems[i].Galaxy == galaxy && Systems[i].Q == q && Systems[i].R == r) return i;
            return -1;
        }

        /// <summary>The six neighbours of a system, side by side (right first, then counter-clockwise): the system there, or -1 where the galaxy ends.</summary>
        public int[] Neighbours(int system)
        {
            var s = Systems[system];
            var n = new int[6];
            for (var d = 0; d < 6; d++) n[d] = At(s.Galaxy, s.Q + Dq(d), s.R + Dr(d));
            return n;
        }

        /// <summary>Where a system stands on the map, in hexagon units from its galaxy's black hole (a hexagon is 1.73 across, 1.5 between rows): x right, y down. Rings and irregular galaxies keep the hexagon grid (the irregular
        /// one shaken a little); the arms of a spiral and a barred galaxy are bent: a system is as far from the hole as its jumps, and each step turns on, so the arms curl (<see cref="MapTuning"/>).</summary>
        public (float x, float y) Position(int system) => (px[system], py[system]);

        /// <summary>Every jump link inside a galaxy, once each.</summary>
        public Link[] Links(string galaxy)
        {
            var list = new List<Link>();
            foreach (var a in SystemsOf(galaxy))
                foreach (var b in Neighbours(a)) if (b > a) list.Add(new Link(a, b, false));
            return list.ToArray();
        }

        /// <summary>The black hole of a galaxy (its system of kind hole), or -1.</summary>
        public int HoleOf(string galaxy)
        {
            foreach (var i in SystemsOf(galaxy)) if (Systems[i].IsHole) return i;
            return -1;
        }

        /// <summary>The tunnels between galaxies: from each galaxy's black hole to the black hole of the galaxy it leads on to.</summary>
        public Link[] Tunnels()
        {
            var list = new List<Link>();
            foreach (var g in Galaxies)
                if (g.HoleTo.Length > 0) list.Add(new Link(HoleOf(g.Id), HoleOf(g.HoleTo), true));
            return list.ToArray();
        }

        /// <summary>The corners of a galaxy's systems: (min x, min y, max x, max y) in the units of <see cref="Position"/>, a hexagon's half added on each side.</summary>
        public (float x0, float y0, float x1, float y1) Bounds(string galaxy)
        {
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var i in SystemsOf(galaxy))
            {
                var (x, y) = Position(i);
                x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
            }
            return (x0 - 0.87f, y0 - 1f, x1 + 0.87f, y1 + 1f);
        }

        void Lay(MapTuning t)
        {
            for (var i = 0; i < Systems.Length; i++) { px[i] = Sqrt3 * (Systems[i].Q + Systems[i].R / 2f); py[i] = 1.5f * Systems[i].R; }
            foreach (var g in Galaxies)
            {
                var hole = HoleOf(g.Id);
                if (g.Shape == "irregular")
                    foreach (var i in SystemsOf(g.Id)) { px[i] += Shake(Systems[i].Id, 0) * t.Shake; py[i] += Shake(Systems[i].Id, 1) * t.Shake; }
                if (g.Shape != "spiral" && g.Shape != "barred") continue;
                var depth = new int[Systems.Length]; var arm = new int[Systems.Length];
                var done = new HashSet<int> { hole };
                var queue = new Queue<int>();
                var arms = 0;
                foreach (var n in Neighbours(hole)) if (n >= 0) { depth[n] = 1; arm[n] = arms++; done.Add(n); queue.Enqueue(n); }
                while (queue.Count > 0)
                {
                    var a = queue.Dequeue();
                    foreach (var n in Neighbours(a)) if (n >= 0 && done.Add(n)) { depth[n] = depth[a] + 1; arm[n] = arm[a]; queue.Enqueue(n); }
                }
                px[hole] = 0f; py[hole] = 0f;   // the hole is the middle
                foreach (var i in SystemsOf(g.Id))
                {
                    if (i == hole) continue;
                    var turn = g.Shape == "barred" ? Math.Max(0, depth[i] - t.BarDepth) : depth[i];
                    var angle = arm[i] * 2f * (float)Math.PI / arms + turn * t.Twist;
                    var radius = t.ArmStart + depth[i] * t.ArmStep;
                    px[i] = (float)Math.Cos(angle) * radius; py[i] = (float)Math.Sin(angle) * radius;
                }
            }
        }

        /// <summary>A repeatable number from -1 to 1 for a system id and a slot (the shake of an irregular galaxy).</summary>
        static float Shake(string id, int slot)
        {
            var h = 2166136261u + (uint)slot * 977u;
            foreach (var c in id) h = (h ^ c) * 16777619u;
            return (h >> 8 & 0xFFFF) / 32767.5f - 1f;
        }

        void Problems()
        {
            var bad = new List<string>();
            foreach (var g in Galaxies)
            {
                var systems = SystemsOf(g.Id);
                if (systems.Length == 0) { bad.Add($"galaxies.json: {g.Id} has no system in starmap.json"); continue; }
                var holes = 0;
                foreach (var s in systems) if (Systems[s].IsHole) holes++;
                if (holes != 1) bad.Add($"starmap.json: {g.Id} has {holes} black holes, must be one");
                for (var i = 0; i < systems.Length; i++)
                    for (var j = i + 1; j < systems.Length; j++)
                        if (Systems[systems[i]].Q == Systems[systems[j]].Q && Systems[systems[i]].R == Systems[systems[j]].R) bad.Add($"starmap.json: {Systems[systems[i]].Id} and {Systems[systems[j]].Id} are in one hexagon");
                var seen = new HashSet<int> { systems[0] };
                var todo = new Stack<int>();
                todo.Push(systems[0]);
                while (todo.Count > 0)
                    foreach (var n in Neighbours(todo.Pop())) if (n >= 0 && seen.Add(n)) todo.Push(n);
                if (seen.Count != systems.Length) bad.Add($"starmap.json: the systems of {g.Id} are not all joined by jump links");
            }
            if (bad.Count > 0) throw new DataException(bad.ToArray());
        }
    }
}
