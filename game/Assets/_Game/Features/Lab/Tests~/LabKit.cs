using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lab.Sim;

namespace GD.Features.Lab.Tests
{
    /// <summary>What the lab's tests share: the repository's data, a lab on its own (rules without a Sim) and a Sim with only the lab and the Core stores it reads (the player's level, coins and place).</summary>
    static class LabKit
    {
        public static DataSet Repo() => AppSimTests.RepoData();

        public static LabPlan Plan() => new LabPlan(Repo());

        public static LabRoom Room() => new LabRoom(Plan());

        /// <summary>One whole hour of ticks.</summary>
        public const long Hour = LabPlan.Hour;

        /// <summary>Puts <paramref name="units"/> whole units of gas in a tank.</summary>
        public static void Fill(LabRoom room, string gas, long units) => room.Gas[room.Plan.PartOf(gas)] = units * LabPlan.Unit;

        public static int Units(LabRoom room, string gas) => room.Units(room.Plan.PartOf(gas));

        /// <summary>Runs a command on a lab on its own with a purse of <paramref name="coins"/> coins; returns the message (null: it worked).</summary>
        public static string Run(LabRoom room, string type, int rank = 1, int coins = 0)
        {
            var wallet = new Wallet { Coins = coins };
            room.Run(type, rank, ref wallet);
            return room.Message;
        }

        /// <summary>A Sim with the lab alone and a ship that has a level (<paramref name="rank"/>), coins and a place; after one tick the ship has its lab.</summary>
        public static Simulation Game(out int ship, int rank = 1, int coins = 0, string zone = "haven")
        {
            var sim = new Simulation(1, LabFeature.Systems(Repo()));
            ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.World.AddStore<Rank>(Rank.Hash).Set(ship, new Rank { Level = rank });
            sim.World.AddStore<Wallet>(Wallet.Hash).Set(ship, new Wallet { Coins = coins });
            sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Zone = zone });
            sim.Step();
            return sim;
        }

        public static LabRoom RoomOf(Simulation sim, int ship) => LabFeature.RoomOf(sim.World, ship);
    }
}
