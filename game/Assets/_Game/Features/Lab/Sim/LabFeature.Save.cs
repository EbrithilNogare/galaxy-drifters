using System;
using GD.Core.Sim;
using GD.Data;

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
        /// A ship that has no lab yet (the lab is given on the first tick) gets one here, made from <paramref name="data"/>, so loading does not depend on whether the Sim has stepped. A game without the lab does nothing.</summary>
        public static void Import(DataSet data, Simulation sim, int ship, LabSave save, long secondsAway, string rule = "")
        {
            var labs = sim.World.Find<Laboratory>();
            if (labs == null) return;
            if (!sim.World.Ships.Has(ship)) throw new InvalidOperationException($"entity {ship} is not a ship");
            if (!labs.Has(ship)) labs.Set(ship, new Laboratory { Room = new LabRoom(new LabPlan(data)) });   // the system gives every ship its lab on its first tick: it finds this one there
            var room = labs.Get(ship).Room;
            Skills(sim.World, ship, room);
            room.Rule = rule;
            room.Load(save);
            var most = room.OfflineHours * 3600L;
            room.Catch(Math.Min(Math.Max(secondsAway, 0), most));
            Push(sim.World, ship, room);
        }

        /// <summary>What the pilot's skills change in the lab.</summary>
        internal static void Skills(World world, int ship, LabRoom room)
        {
            room.SkillGas = Perks.PercentOf(world, ship, Perk.Gas); room.SkillTank = Perks.PercentOf(world, ship, Perk.Tank); room.SkillCraft = Perks.PercentOf(world, ship, Perk.Craft);
            room.SkillStudy = Perks.PercentOf(world, ship, Perk.Study); room.SkillUpgrade = Perks.PercentOf(world, ship, Perk.LabUpgrade); room.LongShift = Perks.Has(world, ship, BigPerk.LongShift);
        }

        /// <summary>The cells and parts of Core's stores are the truth between ticks (Trade may have changed them), and what others burned of the xenon leaves its tank.</summary>
        internal static void Pull(World world, int ship, LabRoom room)
        {
            var cells = world.Find<Cells>();
            if (cells != null && cells.Has(ship)) room.Cells = Math.Max(0, Math.Min(cells.Get(ship).Count, room.CellCapacity));
            var xenon = world.Find<Xenon>();
            var tank = room.Plan.PartOf(Xenon.Gas);
            if (xenon != null && xenon.Has(ship) && tank >= 0)
            {
                room.Gas[tank] = Math.Max(0L, room.Gas[tank] - xenon.Get(ship).Spent * (long)LabPlan.Unit);
                xenon.Get(ship).Spent = 0;
            }
            var parts = world.Find<ModuleParts>();
            if (parts != null && parts.Has(ship)) room.Parts = Math.Max(0, Math.Min(parts.Get(ship).Count, room.Plan.PartsMax));
        }

        /// <summary>Writes what the lab holds into Core's stores.</summary>
        internal static void Push(World world, int ship, LabRoom room)
        {
            var cells = world.Find<Cells>();
            if (cells != null) cells.Set(ship, new Cells { Count = room.Cells, Max = room.CellCapacity, Queued = room.Queued(LabPlan.MakesCell) });
            var tank = room.Plan.PartOf(Xenon.Gas);
            if (tank >= 0) world.Find<Xenon>()?.Set(ship, new Xenon { Units = room.Units(tank) });
            var parts = world.Find<ModuleParts>();
            if (parts != null) parts.Set(ship, new ModuleParts { Count = room.Parts, Max = room.Plan.PartsMax, Queued = room.Queued(LabPlan.MakesParts) });
        }
    }
}
