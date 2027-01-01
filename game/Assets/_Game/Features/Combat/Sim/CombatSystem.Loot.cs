using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What a wreck gives who loots it: its salvage and its lode (docs/design/02-resources.md).</summary>
    public sealed partial class CombatSystem
    {
        void Loot(Simulation sim, in Event e)
        {
            ref var w = ref wrecks.Get(e.Other);
            if (w.Shed) { LootShed(sim, e, ref w); return; }
            for (int i = 0; i < w.Loot.Length; i++) { w.Pieces[i] = Perks.Pieces(sim.World, e.Entity, Perk.Salvage, w.Pieces[i], sim.Rng); salvage.Get(e.Entity).Items.Add(w.Loot[i], w.Pieces[i]); }
            if (w.Lode > 0 && sim.World.Find<Wallet>() is { } wallets && wallets.Has(e.Entity))
            {
                wallets.Get(e.Entity).Earn(w.Lode);
                sim.Emit(new Event(Combat.Paid, e.Entity, e.Other, sim.World.Bodies.Get(e.Other).Pos, w.Lode));
            }
            sim.World.Pickups.Get(e.Other).Taken = sim.Tick;
            sim.Emit(new Event(Combat.Looted, e.Entity, e.Other, sim.World.Bodies.Get(e.Other).Pos, w.Total));
        }

        /// <summary>The lode in the wreck of that ship: its foe's own number, else by what it could take. A boss has none here: its lair pays for it.</summary>
        int LodeIn(int id, string foe)
        {
            if (foe == null || !foes.TryGetValue(foe, out var f) || f.Boss) return 0;
            return f.Lode >= 0 ? f.Lode : (int)Math.Round(t.LodeBase + (fighters.Get(id).HpMax + fighters.Get(id).ShieldMax) * t.LodePerPoint);
        }
    }
}
