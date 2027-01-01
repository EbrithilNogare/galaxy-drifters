using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What a key of the pilot put on a ship's guns and shield (docs/design/04-combat-death.md → Keys in a fight). Only ships a key was pressed for have one. Not saved: who gives the orders keeps the charges.</summary>
    public struct GunLoad
    {
        /// <summary>How many times their damage the guns' next burst does, and the burst that runs now.</summary>
        public float Next, Now;
        /// <summary>The tick in which the burst <see cref="Now"/> is for began its cycle: one burst is loaded once, however often its beam is broken off.</summary>
        public int Burst;
        /// <summary>Ticks the lasers still take shield over, and the share of it that goes into the own one.</summary>
        public int Leech;
        public float Share;
        /// <summary>Ticks the shield is still filled, and the part of its maximum each of them gives.</summary>
        public int Fill;
        public float Each;

        internal static ulong Hash(ulong h, in GunLoad l) => SimHash.Mix(SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(l.Next) << 32) | SimHash.Bits(l.Now)), ((ulong)(uint)l.Burst << 32) | (uint)l.Leech), (SimHash.Bits(l.Share) << 32) | SimHash.Bits(l.Each) ^ ((ulong)(uint)l.Fill << 16));
    }

    /// <summary>The orders other features give a ship's guns and shield: <see cref="Combat.Load"/>, <see cref="Combat.Leech"/>, <see cref="Combat.Mend"/>, each answered by an event, so who sells the charges knows what was used.
    /// Combat knows neither keys nor charges; without an order every fight is as it was.</summary>
    public sealed partial class CombatSystem
    {
        Store<GunLoad> loads;

        /// <summary>Takes an order of another system: never one from outside the rules (the View, a scenario).</summary>
        void Order(Simulation sim, in Command c)
        {
            if (!c.Internal || c.Type != Combat.Load && c.Type != Combat.Leech && c.Type != Combat.Mend || !sim.World.Ships.Has(c.Entity) || !fighters.Has(c.Entity)) return;
            if (!loads.Has(c.Entity)) loads.Set(c.Entity, new GunLoad { Next = 1f, Now = 1f });
            ref var l = ref loads.Get(c.Entity);
            var ticks = Math.Max(1, Simulation.Ticks(c.Point.Y));
            if (c.Type == Combat.Load) l.Next = Math.Max(1f, c.Point.X);
            else if (c.Type == Combat.Leech)
            {
                l.Leech = ticks; l.Share = c.Point.X;
                sim.Emit(new Event(Combat.Leeches, c.Entity, value: ticks));
            }
            else
            {
                var f = fighters.Get(c.Entity);
                if (l.Fill > 0 || f.Shield >= f.ShieldMax) { sim.Emit(new Event(Combat.Whole, c.Entity)); return; }   // also a ship without a shield
                l.Fill = ticks; l.Each = c.Point.X / ticks;
                sim.Emit(new Event(Combat.Mends, c.Entity, value: ticks));
            }
        }

        /// <summary>One tick of what was ordered: the shield fills, whatever keeps it from recharging.</summary>
        void Fill(World world, int id, ref Fighter f)
        {
            if (loads.Count == 0 || !loads.Has(id)) return;
            ref var l = ref loads.Get(id);
            if (l.Leech > 0) l.Leech--;
            if (l.Fill <= 0) return;
            l.Fill--;
            f.Shield = Math.Min(f.ShieldMax, f.Shield + f.ShieldMax * l.Each);
        }

        /// <summary>How many times its damage the burst that burns in this tick does. A stronger one is told once (<see cref="Combat.Loaded"/>); one that already burnt when the order came stays as it is.</summary>
        float Loaded(Simulation sim, int id, int target, bool burnt, int phase)
        {
            if (loads.Count == 0 || !loads.Has(id)) return 1f;
            ref var l = ref loads.Get(id);
            if (l.Burst == sim.Tick - phase) return l.Now;
            l.Burst = sim.Tick - phase;
            l.Now = burnt && phase > 0 ? 1f : l.Next;
            if (l.Now > 1f) sim.Emit(new Event(Combat.Loaded, id, target, value: l.Now));
            return l.Now;
        }

        /// <summary>A laser of that ship took <paramref name="soaked"/> off a shield (silk and gel are shields too).</summary>
        void Drink(int shooter, float soaked)
        {
            if (soaked <= 0f || loads.Count == 0 || !loads.Has(shooter) || loads.Get(shooter).Leech <= 0) return;
            ref var f = ref fighters.Get(shooter);
            f.Shield = Math.Min(f.ShieldMax, f.Shield + soaked * loads.Get(shooter).Share);
        }
    }
}
