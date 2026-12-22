using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Garage.Sim
{
    /// <summary>The garage (task gui-restyle; docs/design/01-ship.md → Garage, 04-combat-death.md → Ship loss): the player owns ships, one per class, and flies one. At a station's dock the player
    /// boards another owned ship or buys a new class for its price in data/ships.json (once the level it needs is reached); a ship lost in a fight is repaired for <see cref="GarageTuning.LostShare"/>
    /// of its price, with no level needed. It pays through Core's <see cref="Wallet"/> (Trade keeps the lode), so it runs before Trade in the tick. Commands (entity = the ship): <see cref="Buy"/>, <see cref="Board"/>.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is GarageView.</summary>
    public static class GarageFeature
    {
        /// <summary>Buy a ship class: type <c>garage.buy:&lt;ship id&gt;</c> (use <see cref="BuyOf"/>). Only over a dock.</summary>
        public const string Buy = "garage.buy";
        /// <summary>Fly another owned ship: type <c>garage.board:&lt;ship id&gt;</c> (use <see cref="BoardOf"/>). Only over a dock, and only when the cargo carried fits its hold.</summary>
        public const string Board = "garage.board";
        /// <summary>A ship was bought: entity = the player's ship, other = the lode it cost.</summary>
        public const string Bought = "ship.bought";
        /// <summary>The player boarded another ship: entity = the player's ship (the same entity, now of the new class).</summary>
        public const string Boarded = "ship.boarded";

        public static string BuyOf(string ship) => Buy + ":" + ship;
        public static string BoardOf(string ship) => Board + ":" + ship;

        public static Topic[] Topics() => new Topic[] { GarageTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new GarageSystem(data) };

        /// <summary>Whether a pilot of that level may buy the class: any level for a ship of theirs that was lost, else the class's level (the Sim's gate and the screen's key).</summary>
        public static bool Meets(ShipClass ship, bool lost, int level) => lost || level >= ship.Level;

        /// <summary>What buying this class costs now: its price, or the repair share of it when it was lost.</summary>
        public static int PriceOf(ShipClass ship, bool lost, GarageTuning tuning) => lost ? (int)System.Math.Round(ship.Price * tuning.LostShare) : ship.Price;

        /// <summary>The price for a pilot whose skills make a repair cheaper.</summary>
        public static int PriceFor(World world, int player, ShipClass ship, bool lost, GarageTuning tuning) => lost ? Perks.Whole(world, player, Perk.Repair, PriceOf(ship, true, tuning)) : ship.Price;
    }

    /// <summary>The ships the player owns (in the order they were first owned), the ones lost in a fight (still theirs, to repair cheaply), the class flown when Garage last looked,
    /// and why the last deal was refused (<see cref="Message"/>; <see cref="Version"/> grows with every deal, the View redraws by it).</summary>
    public struct Hangar
    {
        public List<string> Owned, Lost;
        public string Flown, Message;
        public int Version;

        public readonly bool Owns(string id) => Owned != null && Owned.Contains(id);
        public readonly bool HasLost(string id) => Lost != null && Lost.Contains(id);

        internal static ulong Hash(ulong h, in Hangar g)
        {
            if (g.Owned != null) foreach (var s in g.Owned) h = SimHash.Text(h, s);
            if (g.Lost != null) foreach (var s in g.Lost) h = SimHash.Text(SimHash.Mix(h, 7), s);
            return SimHash.Mix(SimHash.Text(h, g.Message), (ulong)(uint)g.Version);
        }

        internal static void State(in Hangar g, Json e)
        {
            var owned = Json.Arr();
            if (g.Owned != null) foreach (var s in g.Owned) owned.Add(Json.Of(s));
            var lost = Json.Arr();
            if (g.Lost != null) foreach (var s in g.Lost) lost.Add(Json.Of(s));
            e.Add("ships", owned).Add("shipsLost", lost);
            if (g.Message != null) e.Add("garageRefused", Json.Of(g.Message));
        }
    }

    /// <summary>data/garage.json (one entry, "default"): the share of its price a lost ship is repaired for (docs/design/04-combat-death.md: 10%), and how long the Garage screen plays the repair, in seconds (0: none; the Sim repairs at once and never reads it).</summary>
    public sealed class GarageTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float LostShare { get; }
        public float RepairSeconds { get; }

        public GarageTuning(Fields f)
        {
            Id = f.String("id"); LostShare = f.Float("lostShare");
            if (!(LostShare >= 0 && LostShare <= 1)) throw f.Bad("lostShare", $"is {LostShare}, must be 0 to 1");
            RepairSeconds = f.Float("repairSeconds");
            if (!(RepairSeconds >= 0 && RepairSeconds <= 30)) throw f.Bad("repairSeconds", $"is {RepairSeconds}, must be 0 to 30");
        }

        public static Topic<GarageTuning> Topic() => new Topic<GarageTuning>("garage", f => new GarageTuning(f));

        public static GarageTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "garage.json: no entry \"default\"" });
        }
    }
}
