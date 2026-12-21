using System;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>Ships on the same plane keep apart (docs/design/03-universe-zones.md → A living system): the ships steered this tick near the player (far ones nobody sees) that are closer than
    /// <see cref="PilotTuning.PushGap"/> × their mean length are moved apart, each by half of <see cref="PilotTuning.Push"/> × the overlap per second. Cheap: the ships go into a grid of cells as wide
    /// as the largest gap, hashed into a fixed table, and each one meets only those of its own and the eight cells round it.</summary>
    public sealed partial class Pilots
    {
        const int Buckets = 256;   // a power of two

        int[] nearIds = new int[32], cellX = new int[32], cellY = new int[32], nextIn = new int[32];
        float[] nearLength = new float[32];
        readonly int[] bucket = new int[Buckets];
        int nearCount;
        float cell;   // the largest gap of any two ship classes (set once)

        void AddNear(int id, string cls)
        {
            if (nearCount == nearIds.Length)
            {
                var n = nearIds.Length * 2;
                Array.Resize(ref nearIds, n); Array.Resize(ref nearLength, n); Array.Resize(ref cellX, n); Array.Resize(ref cellY, n); Array.Resize(ref nextIn, n);
            }
            nearLength[nearCount] = Length(cls);
            nearIds[nearCount++] = id;
        }

        void PushApart(World world)
        {
            if (nearCount < 2) return;
            if (cell <= 0f) { foreach (var v in length.Values) cell = Math.Max(cell, v * t.PushGap); if (cell <= 0f) return; }
            for (int k = 0; k < Buckets; k++) bucket[k] = -1;
            for (int i = 0; i < nearCount; i++)
            {
                var p = world.Bodies.Get(nearIds[i]).Pos;
                cellX[i] = (int)MathF.Floor(p.X / cell); cellY[i] = (int)MathF.Floor(p.Y / cell);
                var h = Bucket(cellX[i], cellY[i]);
                nextIn[i] = bucket[h]; bucket[h] = i;
            }
            for (int i = 0; i < nearCount; i++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int cx = cellX[i] + dx, cy = cellY[i] + dy;
                        for (int j = bucket[Bucket(cx, cy)]; j >= 0; j = nextIn[j])
                            if (j > i && cellX[j] == cx && cellY[j] == cy) Push(world, i, j);   // each pair once; another cell in the same slot of the table is skipped
                    }
        }

        void Push(World world, int i, int j)
        {
            ref var a = ref world.Bodies.Get(nearIds[i]);
            ref var b = ref world.Bodies.Get(nearIds[j]);
            var gap = (nearLength[i] + nearLength[j]) * 0.5f * t.PushGap;
            float dx = b.Pos.X - a.Pos.X, dy = b.Pos.Y - a.Pos.Y, d2 = dx * dx + dy * dy;
            if (d2 >= gap * gap) return;
            var d = MathF.Sqrt(d2);
            var dir = d < 1e-4f ? new Vec2(1f, 0f) : new Vec2(dx / d, dy / d);
            var move = dir * ((gap - d) * t.Push * Simulation.Dt * 0.5f);
            a.Pos -= move;
            b.Pos += move;
        }

        static int Bucket(int x, int y) => ((x * 73856093) ^ (y * 19349663)) & (Buckets - 1);

        float Length(string shipClass) => shipClass != null && length.TryGetValue(shipClass, out var v) ? v : 0f;
    }
}
