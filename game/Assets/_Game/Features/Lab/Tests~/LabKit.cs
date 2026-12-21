using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lab.Sim;

namespace GD.Features.Lab.Tests
{
    /// <summary>What the lab's tests share: the repository's data, a lab on its own (rules without a Sim) and a Sim with only the lab and the Core stores it reads (the player's level, lode and place).</summary>
    static class LabKit
    {
        public static DataSet Repo() => AppSimTests.RepoData();

        public static LabPlan Plan() => new LabPlan(Repo());

        public static LabRoom Room() => new LabRoom(Plan());

        /// <summary>A lab with empty tanks: for tests that measure what is gathered or exact amounts, not the start gas of a new lab.</summary>
        public static LabRoom Dry() { var room = Room(); System.Array.Clear(room.Gas, 0, room.Gas.Length); return room; }

        /// <summary>One whole hour of ticks.</summary>
        public const long Hour = LabPlan.Hour;

        /// <summary>Puts <paramref name="units"/> whole units of gas in a tank.</summary>
        public static void Fill(LabRoom room, string gas, long units) => room.Gas[room.Plan.PartOf(gas)] = units * LabPlan.Unit;

        public static int Units(LabRoom room, string gas) => room.Units(room.Plan.PartOf(gas));

        /// <summary>Runs a command on a lab on its own with a purse of <paramref name="lode"/> lode; returns the message (null: it worked).</summary>
        public static string Run(LabRoom room, string type, int rank = 1, int lode = 0)
        {
            var wallet = new Wallet { Lode = lode };
            room.Run(type, rank, ref wallet);
            return room.Message;
        }

        /// <summary>A Sim with the lab alone and a ship that has a level (<paramref name="rank"/>), lode and a place; after one tick the ship has its lab; <paramref name="dry"/> empties its tanks.</summary>
        public static Simulation Game(out int ship, int rank = 1, int lode = 0, string zone = "haven", bool dry = false)
        {
            var sim = new Simulation(1, LabFeature.Systems(Repo()));
            ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.AddStore<Rank>(Rank.Hash).Set(ship, new Rank { Level = rank });
            sim.World.AddStore<Wallet>(Wallet.Hash).Set(ship, new Wallet { Lode = lode });
            sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Zone = zone });
            sim.Step();
            if (dry) System.Array.Clear(LabFeature.RoomOf(sim.World, ship).Gas, 0, Plan().Gases);   // the start gas is not wanted
            return sim;
        }

        public static LabRoom RoomOf(Simulation sim, int ship) => LabFeature.RoomOf(sim.World, ship);
    }
}
