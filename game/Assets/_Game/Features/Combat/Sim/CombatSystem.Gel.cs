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
            else if (f.Near > 0f && Beside(world, id, f.Near + (Cloaked.Is(world, id) ? 0f : NearMore))) Cloaked.End(world, id);
            else if (f.Shown == 0 && !Cloaked.Is(world, id)) world.Cloaks.Set(id, new Cloaked { Left = int.MaxValue });
        }

        /// <summary>One that is seen from near stays seen for this many cells more: it does not come and go on the edge.</summary>
        const float NearMore = 2f;

        /// <summary>Is a player's ship within so many cells of it?</summary>
        static bool Beside(World world, int id, float cells)
        {
            var here = world.Bodies.Get(id).Pos;
            for (int p = 1; p < world.NextId; p++)
                if (world.Ships.Has(p) && world.Bodies.Has(p) && (world.Bodies.Get(p).Pos - here).Length <= cells) return true;
            return false;
        }

        static void Reveal(World world, int id, ref Fighter f)
        {
            Cloaked.End(world, id);
            f.Shown = (int)(ShownSeconds * Simulation.TickRate);
        }
    }
}
