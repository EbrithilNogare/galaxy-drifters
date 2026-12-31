using System;
using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>A boss that breathes in (<see cref="GD.Features.Lairs.Sim.Maw"/>, the Hive). While its mouth is shut nothing hurts it (Core's <see cref="Npc.Shut"/>) and it shoots. Then the mouth opens, for a moment only as a warning, and it breathes in: every player's ship near it is
    /// drawn to it, faster the nearer it is, and at the end of the breath it bites whoever is close. From the opening to the bite it can be hurt and holds its fire.</summary>
    public sealed partial class LairHazards
    {
        void Breathe(Simulation sim, ref Lair l, Maw plan)
        {
            var world = sim.World;
            if (l.Boss == 0 || !world.Npcs.Has(l.Boss)) { l.Mouth = MawPhase.Shut; l.MouthLeft = 0; return; }
            ref var n = ref world.Npcs.Get(l.Boss);
            if (n.Follow == 0) { l.Mouth = MawPhase.Shut; l.MouthLeft = Simulation.Ticks(plan.ShutSeconds); }
            else
            {
                if (l.Mouth == MawPhase.Breathes) Draw(world, world.Bodies.Get(l.Boss).Pos, plan);
                if (--l.MouthLeft <= 0) Turn(sim, ref l, plan);
            }
            n.Shut = l.Mouth == MawPhase.Shut;
            n.Holds = l.Mouth != MawPhase.Shut;
        }

        void Turn(Simulation sim, ref Lair l, Maw plan)
        {
            var at = sim.World.Bodies.Get(l.Boss).Pos;
            if (l.Mouth == MawPhase.Shut) { l.Mouth = MawPhase.Opens; l.MouthLeft = Simulation.Ticks(plan.OpenSeconds); sim.Emit(new Event(LairsFeature.Opens, l.Boss, point: at)); }
            else if (l.Mouth == MawPhase.Opens) { l.Mouth = MawPhase.Breathes; l.MouthLeft = Simulation.Ticks(plan.BreathSeconds); sim.Emit(new Event(LairsFeature.Inhales, l.Boss, point: at)); }
            else { l.Mouth = MawPhase.Shut; l.MouthLeft = Simulation.Ticks(plan.ShutSeconds); Bite(sim, l.Boss, at, plan); }
        }

        /// <summary>One tick of the breath: it moves the ships, their engines work against it (they set the velocity, this only the place).</summary>
        void Draw(World world, Vec2 mouth, Maw plan)
        {
            for (int i = 0; i < playerCount; i++)
            {
                if (world.Helms.Has(players[i])) continue;   // a ship in a jump's or a dock's hands is not its own
                ref var b = ref world.Bodies.Get(players[i]);
                var to = mouth - b.Pos;
                var d = to.Length;
                if (d > plan.Lips) b.Pos += to * (Math.Min(plan.PullAt(d) * Simulation.Dt, d - plan.Lips) / d);
            }
        }

        void Bite(Simulation sim, int boss, Vec2 at, Maw plan)
        {
            var world = sim.World;
            int bitten = 0, first = 0;
            for (int i = 0; i < playerCount; i++)
            {
                var to = at - world.Bodies.Get(players[i]).Pos;
                var d = to.Length;
                if (d > plan.Bite) continue;
                if (bitten++ == 0) first = players[i];
                sim.Emit(new Event(ShipEvents.Struck, players[i], 0, d > 1e-4f ? to * (1f / d) : new Vec2(0f, 1f), plan.Damage));
            }
            sim.Emit(new Event(LairsFeature.Bit, boss, first, at, bitten));
        }
    }
}
