using System;
using GD.Core.Sim;

namespace GD.Features.Lab.Sim
{
    public static partial class LabFeature
    {
        /// <summary>The lab of this ship as a save keeps it; <paramref name="unixNow"/> (seconds since 1970) says when, so the next start can work out how long the game was closed. A game without the lab, or a ship that has none yet, gives a new lab.</summary>
        public static LabSave Export(World world, int ship, long unixNow)
        {
            var room = RoomOf(world, ship);
            if (room == null) return new LabSave { Saved = unixNow };
            Pull(world, ship, room);
            return room.Export(unixNow);
        }

        /// <summary>Puts a saved lab into the ship's lab, made to fit today's data, then runs <paramref name="secondsAway"/> seconds of the time the game was closed through it (at most the data's offline hours; none when it is 0 or less).
        /// The lab is given to a ship on the first tick, so step the Sim once before this. A game without the lab does nothing.</summary>
        public static void Import(Simulation sim, int ship, LabSave save, long secondsAway)
        {
            if (sim.World.Find<Laboratory>() == null) return;
            var room = RoomOf(sim.World, ship) ?? throw new InvalidOperationException($"the ship {ship} has no lab yet: the lab is given on the first tick, step the Sim once first");
            room.Load(save);
            var most = room.Plan.OfflineHours * 3600L;
            room.Advance(Math.Min(Math.Max(secondsAway, 0), most) * Simulation.TickRate);
            Push(sim.World, ship, room);
        }

        /// <summary>The cells and parts of Core's stores are the truth between ticks (Trade may have changed them).</summary>
        internal static void Pull(World world, int ship, LabRoom room)
        {
            var cells = world.Find<Cells>();
            if (cells != null && cells.Has(ship)) room.Cells = Math.Max(0, Math.Min(cells.Get(ship).Count, room.CellCapacity));
            var parts = world.Find<ModuleParts>();
            if (parts != null && parts.Has(ship)) room.Parts = Math.Max(0, Math.Min(parts.Get(ship).Count, room.Plan.PartsMax));
        }

        /// <summary>Writes what the lab holds into Core's stores.</summary>
        internal static void Push(World world, int ship, LabRoom room)
        {
            var cells = world.Find<Cells>();
            if (cells != null) cells.Set(ship, new Cells { Count = room.Cells, Max = room.CellCapacity, Queued = room.Queued(LabPlan.MakesCell) });
            var parts = world.Find<ModuleParts>();
            if (parts != null) parts.Set(ship, new ModuleParts { Count = room.Parts, Max = room.Plan.PartsMax, Queued = room.Queued(LabPlan.MakesParts) });
        }
    }
}
