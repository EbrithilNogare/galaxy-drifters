using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The Tesk surveyor lays mines on a grid (<see cref="MineGrid"/>). Only against a player's ship.</summary>
    public sealed partial class CombatSystem
    {
        void Mines(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!fighters.Has(id) || fighters.Get(id).Grid is not { } grid) continue;
                ref var f = ref fighters.Get(id);
                if (!f.Angry || f.Hp <= 0f || !world.Ships.Has(f.Target) || !world.Bodies.Has(f.Target) || !fighters.Has(f.Target))
                {
                    if (f.MineTick != 0) { Array.Clear(f.Mines, 0, f.Mines.Length); f.MineTick = f.MineBeat = 0; }
                    continue;
                }
                Burst(sim, id, ref f, grid);
                if (++f.MineBeat >= grid.StepTicks) { f.MineBeat = 0; Advance(world, ref f, grid); }
                if (++f.MineTick < grid.EveryTicks) continue;
                var free = Array.FindIndex(f.Mines, m => m.Fuse == Mine.None);
                if (free < 0 || !Spot(world, id, f.Target, grid, out var at)) { f.MineTick = grid.EveryTicks; continue; }   // as soon as there is room
                f.Mines[free] = new Mine { At = at, Before = at, Fuse = Mine.Waits };
                f.MineTick = 1;
                sim.Emit(new Event(Combat.MineLaid, id, f.Target, at));
            }
        }

        void Burst(Simulation sim, int id, ref Fighter f, MineGrid grid)
        {
            var ship = sim.World.Bodies.Get(f.Target).Pos;
            for (int m = 0; m < f.Mines.Length; m++)
            {
                ref var mine = ref f.Mines[m];
                if (mine.Fuse == Mine.None) continue;
                var to = mine.At - ship;
                var inside = to.Length <= grid.Near;
                if (mine.Fuse == Mine.Waits) { if (inside) mine.Fuse = grid.FuseTicks; continue; }
                if (--mine.Fuse > 0) continue;
                ref readonly var hit = ref fighters.Get(f.Target);
                var hurt = Math.Min(grid.Damage, grid.Most * (hit.HpMax + hit.ShieldMax));
                sim.Emit(new Event(Combat.MineBursts, id, inside ? f.Target : 0, mine.At, hurt));
                if (inside) Hit(sim, Harm.Mine, f.Target, id, hurt, to.Length > 1e-3f ? to * (1f / to.Length) : new Vec2(0f, 1f));
            }
        }

        /// <summary>All that wait move one field towards the ship, straight or across, where no other mine lies.</summary>
        void Advance(World world, ref Fighter f, MineGrid grid)
        {
            var ship = world.Bodies.Get(f.Target).Pos;
            for (int m = 0; m < f.Mines.Length; m++)
            {
                ref var mine = ref f.Mines[m];
                mine.Before = mine.At;
                if (mine.Fuse != Mine.Waits) continue;
                var best = (mine.At - ship).Length - 0.01f;
                var to = mine.At;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var p = mine.Before + new Vec2(dx, dy) * grid.Apart;
                        if ((p - ship).Length is var d && d < best && !Mined(world, p)) { best = d; to = p; }
                    }
                mine.At = to;
            }
        }

        /// <summary>A free point of the grid about <see cref="MineGrid.From"/> cells from the ship, on the surveyor's side.</summary>
        bool Spot(World world, int id, int ship, MineGrid grid, out Vec2 at)
        {
            var body = world.Bodies.Get(ship).Pos;
            var to = world.Bodies.Get(id).Pos - body;
            var wish = body + (to.Length > 1e-3f ? to * (grid.From / to.Length) : new Vec2(0f, grid.From));
            int x = (int)Math.Round(wish.X / grid.Apart), y = (int)Math.Round(wish.Y / grid.Apart);
            at = default;
            var best = float.MaxValue;
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    var p = new Vec2((x + dx) * grid.Apart, (y + dy) * grid.Apart);
                    var d = (p - wish).Length;
                    if (d >= best || (p - body).Length <= grid.Near + 2f || Mined(world, p)) continue;
                    best = d; at = p;
                }
            return best < float.MaxValue;
        }

        bool Mined(World world, Vec2 at)
        {
            for (int id = 1; id < world.NextId; id++)
                if (fighters.Has(id) && fighters.Get(id).Mines is { } mines)
                    foreach (var m in mines) if (m.Fuse != Mine.None && (m.At - at).Length < 1f) return true;
            return false;
        }
    }
}
