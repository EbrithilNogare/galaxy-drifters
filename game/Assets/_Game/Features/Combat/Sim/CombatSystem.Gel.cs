using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The Oolm (docs/design/04-combat-death.md → Damage): gel instead of a shield, and in a dark system nobody sees them until they fire.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>Seconds the gel takes to grow from nothing to whole: never paused, so half a fight on each of two ships gives both their gel back.</summary>
        const float GrowSeconds = 25f;
        /// <summary>Seconds a ship that hides is seen after its last shot, or the last hit on it.</summary>
        const float ShownSeconds = 4f;

        bool dark;   // this tick the player's sight ends in the dark (Core's Conditions.View)

        static void Grow(ref Fighter f)
        {
            if (f.Shield < f.ShieldMax) f.Shield = Math.Min(f.ShieldMax, f.Shield + f.ShieldMax * Simulation.Dt / GrowSeconds);
        }

        static bool Dark(World world)
        {
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && world.Conditions.Has(id) && world.Conditions.Get(id).View > 0f) return true;
            return false;
        }

        /// <summary>One tick of a ship that hides: in the dark it is gone from sight (Core's <see cref="Cloaked"/>) once it has not fired for a while; with light it is seen like any other.</summary>
        void Hide(World world, int id, ref Fighter f)
        {
            if (f.Shown > 0) f.Shown--;
            if (!dark) { Cloaked.End(world, id); f.Shown = 0; }
            else if (f.Shown == 0 && !Cloaked.Is(world, id)) world.Cloaks.Set(id, new Cloaked { Left = int.MaxValue });
        }

        static void Reveal(World world, int id, ref Fighter f)
        {
            Cloaked.End(world, id);
            f.Shown = (int)(ShownSeconds * Simulation.TickRate);
        }
    }
}
