using System.Collections.Generic;

namespace GD.Features.Map.Sim
{
    public sealed partial class MapPlan
    {
        /// <summary>The shortest way over the jump links from one system to another of the same galaxy, both ends included (indexes into <see cref="Systems"/>); one system when they are the same; null when there is none (another galaxy:
        /// the tunnels between galaxies are not jumps). A jump is one fuel cell, so a way of n systems is n-1 jumps and n-1 cells (<see cref="Jumps"/>).</summary>
        public int[] Route(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Systems.Length || to >= Systems.Length || Systems[from].Galaxy != Systems[to].Galaxy) return null;
            var before = new int[Systems.Length];
            for (var i = 0; i < before.Length; i++) before[i] = -2;
            before[from] = -1;
            var queue = new Queue<int>();
            queue.Enqueue(from);
            while (queue.Count > 0 && before[to] == -2)
            {
                var a = queue.Dequeue();
                foreach (var n in Neighbours(a)) if (n >= 0 && before[n] == -2) { before[n] = a; queue.Enqueue(n); }
            }
            if (before[to] == -2) return null;
            var way = new List<int>();
            for (var at = to; at >= 0; at = before[at]) way.Add(at);
            way.Reverse();
            return way.ToArray();
        }

        /// <summary>The jumps (and fuel cells) of a way made by <see cref="Route"/>.</summary>
        public static int Jumps(int[] route) => route == null ? -1 : route.Length - 1;
    }
}
