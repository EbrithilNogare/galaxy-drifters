using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Jump.Sim
{
    /// <summary>Gives a pilot the drive when an event of data/jump.json "giveEvents" comes for their ship (a mission that gives it says so): owned from then on, in every ship, saved as before. An event of "crossEvents" gives the crossing of black holes the same way (not saved: Missions says it again in the first tick of a loaded game). It runs after the feature that says the event
    /// (see <see cref="JumpFeature.Gift"/>): the Sim clears events as a step begins, so a system that runs earlier in the order never sees this tick's. Nothing here reads a clock or a random number, and a drive already owned stays as it is.</summary>
    public sealed class JumpGiftSystem : ISystem
    {
        readonly string[] events, crossEvents;
        Store<JumpDrive> drives;

        public JumpGiftSystem(DataSet data)
        {
            var t = JumpTuning.Of(data);
            events = t.GiveEvents; crossEvents = t.CrossEvents;
        }

        public void Tick(Simulation sim)
        {
            if (events.Length == 0 && crossEvents.Length == 0) return;
            drives ??= sim.World.Find<JumpDrive>();   // made by JumpSystem; without it there is no drive to give
            if (drives == null) return;
            var items = sim.Events.Items;
            for (int i = 0; i < items.Length; i++)
            {
                var drive = System.Array.IndexOf(events, items[i].Type) >= 0;
                if (!drive && System.Array.IndexOf(crossEvents, items[i].Type) < 0) continue;
                var ship = items[i].Entity;
                if (!sim.World.Alive(ship) || !sim.World.Ships.Has(ship)) continue;
                if (!drives.Has(ship)) drives.Set(ship, default);
                if (drive) drives.Get(ship).Owned = true; else drives.Get(ship).Crosses = true;   // the crossing is no drive: a ship may hold either
            }
        }
    }
}
