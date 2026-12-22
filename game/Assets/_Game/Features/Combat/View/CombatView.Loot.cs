using GD.Core.Sim;
using GD.Features.Combat.Sim;

namespace GD.Features.Combat.View
{
    public sealed partial class CombatView
    {
        /// <summary>After every tick: what a wreck gave the player, one pickup line for each thing in it (docs/design/02-resources.md → How to collect).</summary>
        void Looted(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Type != Sim.Combat.Looted || e.Entity != view.Player || !(sim.World.Find<Wreck>() is { } store) || !store.Has(e.Other)) continue;
                ref var wreck = ref store.Get(e.Other);
                var ticks = sim.World.Pickups.Get(e.Other).Ticks(pickup);
                for (int i = 0; wreck.Loot != null && i < wreck.Loot.Length; i++)
                    view.Notes.Add(Resource.Find(view.Data, wreck.Loot[i]), "Cargo", wreck.Pieces[i], ticks, e.Other, false);
            }
        }
    }
}
