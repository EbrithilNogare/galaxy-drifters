using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.UI;

namespace GD.Features.Combat.View
{
    public sealed partial class CombatView
    {
        /// <summary>Said when ore that fell off a ship did not fit into the hold: it stays where it lies.</summary>
        public const string NoRoomText = "No room in the hold: the ore stays there";
        long noRoomUntil;

        /// <summary>After every tick: what a wreck gave the player, one pickup line for each thing in it (docs/design/02-resources.md → How to collect).</summary>
        void Looted(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Type == Sim.Combat.NoRoom && e.Entity == view.Player) noRoomUntil = sim.Tick + (long)lockedTicks;
                if (e.Type != Sim.Combat.Looted || e.Entity != view.Player || !(sim.World.Find<Wreck>() is { } store) || !store.Has(e.Other)) continue;
                ref var wreck = ref store.Get(e.Other);
                var ticks = sim.World.Pickups.Get(e.Other).Ticks(pickup);
                if (wreck.Lode > 0) view.Notes.Add("lode", "Lode", Palette.LodeText, "Lode", wreck.Lode, ticks, e.Other, false);
                for (int i = 0; wreck.Loot != null && i < wreck.Loot.Length; i++)
                {
                    var thing = Resource.Find(view.Data, wreck.Loot[i]);
                    var ore = thing != null && thing.Src == Resource.Asteroid;   // it went into the hold
                    view.Notes.Add(thing, ore ? "Ore" : "Cargo", wreck.Pieces[i], ticks, e.Other, ore);
                }
            }
        }
    }
}
