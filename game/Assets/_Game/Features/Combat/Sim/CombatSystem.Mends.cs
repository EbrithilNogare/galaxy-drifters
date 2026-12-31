using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The ships nobody can kill (<see cref="Foe.Mends"/>, the Hush; docs/design/04-combat-death.md → The Hush): with an empty hull one falls apart where it is, drops its loot, does nothing and cannot be aimed at (<see cref="Npc.Apart"/>),
    /// and is whole again when its time is up. It is no kill: no event of one is sent, so no XP, Antimatter, order or counter follows.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>How many cells across what fell off lies, and how far from the pieces' middle.</summary>
        const float ShedSize = 6f, ShedAway = 5f;

        bool IsOre(string resource) => Array.IndexOf(oreIds, resource) >= 0;

        static bool InPieces(World world, int id) => world.Npcs.Has(id) && world.Npcs.Get(id).Apart > 0;

        /// <summary>Whoever aimed at it aims at nothing.</summary>
        void Unaim(World world, int id)
        {
            for (int p = 1; p < world.NextId; p++)
                if (fighters.Has(p) && fighters.Get(p).Target == id) { ref var f = ref fighters.Get(p); f.Target = 0; StopBeam(ref f); }
        }

        void FallApart(Simulation sim, int id, Foe foe, Vec2 pos)
        {
            var world = sim.World;
            ref var f = ref fighters.Get(id);
            Calm(world, id, ref f);
            f.Hp = f.Shield = 0f; f.Shown = 0;
            world.Npcs.Get(id).Apart = Math.Max(1, Simulation.Ticks(foe.Mends));
            world.Cloaks.Set(id, new Cloaked { Left = int.MaxValue });   // pieces are on no map and nobody's target; the View draws them itself
            Unaim(world, id);
            var a = sim.Rng.NextFloat() * 2f * MathF.PI;
            var off = pos + new Vec2(MathF.Cos(a), MathF.Sin(a)) * ShedAway;
            var made = Wreck.Made(null, loots[foe.Id].Drops, sim.Rng, ShedSize);
            made.Foe = foe.Id;
            sim.Emit(new Event(ShipEvents.FellApart, id, made.Total > 0 ? Lay(world, made, off) : 0, pos));
        }

        /// <summary>What fell off lies there to be picked up.</summary>
        int Lay(World world, Wreck shed, Vec2 at)
        {
            shed.Shed = true;
            var id = world.Create();
            world.Bodies.Set(id, Body.At(at));
            wrecks.Set(id, shed);
            world.Pickups.Set(id, new Pickup { Radius = shed.Size / 2f, IsWreck = true });
            return id;
        }

        /// <summary>One tick in pieces; at the end it is whole and hunts on.</summary>
        void Mend(Simulation sim, int id, ref Fighter f)
        {
            ref var n = ref sim.World.Npcs.Get(id);
            f.Quiet++;
            if (--n.Apart > 0) return;
            f.Hp = f.HpMax; f.Shield = f.ShieldMax;
            Reveal(sim.World, id, ref f);   // who stands beside it sees it; far off it is gone from sight again in a moment
            sim.Emit(new Event(ShipEvents.Knitted, id, 0, sim.World.Bodies.Get(id).Pos));
        }

        /// <summary>Takes what fell off: the salvage to the salvage, the ore into the hold. Ore there is no room for stays behind, as in a rock.</summary>
        void LootShed(Simulation sim, in Event e, ref Wreck w)
        {
            var world = sim.World;
            var at = world.Bodies.Get(e.Other).Pos;
            Wreck rest = default;
            var got = 0;
            for (int i = 0; i < w.Loot.Length; i++)
            {
                var n = w.Pieces[i];
                if (!IsOre(w.Loot[i])) { n = Perks.Pieces(world, e.Entity, Perk.Salvage, n, sim.Rng); salvage.Get(e.Entity).Items.Add(w.Loot[i], n); }
                else if (Hold.Put(world, e.Entity, w.Loot[i], n) is var fits && fits < n)
                {
                    if (rest.Loot == null) rest = new Wreck { Loot = w.Loot, Pieces = new int[w.Loot.Length], Size = w.Size, Foe = w.Foe };
                    rest.Pieces[i] = n - fits;
                    n = fits;
                }
                w.Pieces[i] = n; got += n;
            }
            if (got == 0 && rest.Loot != null) { w.Pieces = rest.Pieces; sim.Emit(new Event(Combat.NoRoom, e.Entity, e.Other, at)); return; }   // nothing fitted: it lies there as before
            world.Pickups.Get(e.Other).Taken = sim.Tick;
            sim.Emit(new Event(Combat.Looted, e.Entity, e.Other, at, got));
            if (rest.Loot != null) sim.Emit(new Event(Combat.NoRoom, e.Entity, Lay(world, rest, at), at));
        }
    }
}
