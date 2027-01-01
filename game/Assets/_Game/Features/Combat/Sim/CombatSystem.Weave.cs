using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The weaver (docs/design/04-combat-death.md → Silk): while its pack hunts, it spins new silk for the one that has the least left, over a thread the player sees. So it is the one to shoot first.</summary>
    public sealed partial class CombatSystem
    {
        void Weave(World world)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!fighters.Has(id) || !world.Bodies.Has(id) || PackOf(world, id) is not { Weaves: > 0f } foe) continue;
                ref var f = ref fighters.Get(id);
                f.Weaving = f.Angry && f.Hp > 0f ? Torn(world, id, foe, f.Weaving) : 0;
                if (f.Weaving == 0) continue;
                ref var mate = ref fighters.Get(f.Weaving);
                mate.Shield = Math.Min(mate.ShieldMax, mate.Shield + foe.Weaves * Simulation.Dt);
            }
        }

        /// <summary>Whom it spins for: the one before until its silk is whole, then the hunting one of its pack in reach with the smallest share of silk left; 0: nobody needs it.</summary>
        int Torn(World world, int id, Foe foe, int before)
        {
            var here = world.Bodies.Get(id).Pos;
            bool Needs(int other) => other != id && fighters.Has(other) && world.Bodies.Has(other) && PackOf(world, other)?.Pack == foe.Pack && fighters.Get(other) is { Silk: true, Angry: true } o
                && o.Hp > 0f && o.Shield < o.ShieldMax && (world.Bodies.Get(other).Pos - here).Length <= foe.WeaveReach / Ships.PixelsPerCell;
            if (before != 0 && Needs(before)) return before;
            int best = 0;
            var least = 1f;
            for (int other = 1; other < world.NextId; other++)
                if (Needs(other) && fighters.Get(other).Shield / fighters.Get(other).ShieldMax is var share && share < least) { least = share; best = other; }
            return best;
        }
    }
}
