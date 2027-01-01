using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Keys.Sim
{
    /// <summary>The keys of a fight (docs/design/04-combat-death.md → Keys in a fight): stronger shots, leech shots and shield cells that the pilot buys at stations and uses with keys 1 to 9. Commands (entity = the ship): <see cref="PressOf"/>, <see cref="MoveOf"/>, <see cref="BuyOf"/>.
    /// The questions of a View are below: <see cref="Bar"/> and, for a key of it, <see cref="Count"/>, <see cref="RestShare"/>, <see cref="LeftShare"/>, <see cref="Chosen"/>; in a shop <see cref="SoldAt"/> and <see cref="OfferOf"/>.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>.</summary>
    public static class KeysFeature
    {
        /// <summary>Use a key of the bar (a shot: choose it).</summary>
        public const string Press = "keys.press";
        /// <summary>Put a key at a place of the bar, counted from 0 among the keys it shows; the others close up.</summary>
        public const string Move = "keys.move";
        /// <summary>Fill a key up at the station, or as far as the money goes.</summary>
        public const string Buy = "keys.buy";
        public static string PressOf(string key) => Press + ":" + key;
        public static string MoveOf(string key, int place) => Move + ":" + key + ":" + place.ToString(CultureInfo.InvariantCulture);
        public static string BuyOf(string key) => Buy + ":" + key;

        /// <summary>A charge was used (entity = the ship, other = the key's <see cref="FightKey.Number"/>, value = the charges left).</summary>
        public const string Used = "key.used";
        /// <summary>That was the last one (same fields); after a shot the guns go on with normal ones.</summary>
        public const string Empty = "key.empty";
        /// <summary>A shot was chosen (other = its number).</summary>
        public const string Picked = "key.picked";
        /// <summary>Charges were bought (other = the key's number, value = how many).</summary>
        public const string Bought = "key.bought";

        /// <summary>The bar has the keys 1 to 9.</summary>
        public const int Places = 9;

        public static Topic[] Topics() => new Topic[] { FightKey.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new KeysSystem(data) };

        static bool Has(World world, int ship, out KeyRing ring)
        {
            var rings = world.Find<KeyRing>();
            var has = rings != null && rings.Has(ship);
            ring = has ? rings.Get(ship) : default;
            return has;
        }

        /// <summary>The keys the bar shows, in the player's order: those with charges, and the normal shot as soon as there is another one to choose. Fills <paramref name="into"/> (no allocation once it is big enough); <paramref name="keys"/> is <see cref="FightKey.All"/>.</summary>
        public static void Bar(World world, int ship, FightKey[] keys, List<FightKey> into)
        {
            into.Clear();
            if (!Has(world, ship, out var ring)) return;
            foreach (var n in ring.Order) if (into.Count < Places && Shown(ring, keys, keys[n])) into.Add(keys[n]);
        }

        internal static bool Shown(in KeyRing ring, FightKey[] keys, FightKey key)
        {
            if (!key.Free) return ring.Count[key.Number] > 0;
            foreach (var k in keys) if (k.IsShot && ring.Count[k.Number] > 0) return true;
            return false;
        }

        /// <summary>The charges of a key (the free shot: 0, it needs none).</summary>
        public static int Count(World world, int ship, FightKey key) => Has(world, ship, out var ring) ? ring.Count[key.Number] : 0;

        /// <summary>The share of its rest that is still to go: 1 right after the press, 0 when it can be used.</summary>
        public static float RestShare(World world, int ship, FightKey key) => key.IsShot || !Has(world, ship, out var ring) ? 0f : ring.Rest[key.Number] / (float)Simulation.Ticks(key.Rest);

        /// <summary>The share of its time that is still to go: above 0 while it works.</summary>
        public static float LeftShare(World world, int ship, FightKey key) => key.IsShot || !Has(world, ship, out var ring) ? 0f : ring.Left[key.Number] / (float)Simulation.Ticks(key.Seconds);

        /// <summary>That shot is the one the guns fire.</summary>
        public static bool Chosen(World world, int ship, FightKey key) => Has(world, ship, out var ring) ? ring.Chosen == key.Number : key.Free;

        /// <summary>Why the last order was refused, how many were, and the number that grows with every change; nothing when the ship has no ring yet.</summary>
        public static (string Message, int Refused, int Version) Answer(World world, int ship) => Has(world, ship, out var ring) ? (ring.Message, ring.Refused, ring.Version) : default;

        /// <summary>The keys a station sells, in the order of the data.</summary>
        public static void SoldAt(FightKey[] keys, string station, List<FightKey> into)
        {
            into.Clear();
            foreach (var k in keys) if (Array.IndexOf(k.Stations, station) >= 0) into.Add(k);
        }

        /// <summary>What one press on Buy does now.</summary>
        public static Offer OfferOf(World world, int ship, FightKey key)
        {
            if (!Dock.At(world, world.Bodies.Get(ship).Pos, out var dock)) return new Offer("Only at a station.");
            if (Array.IndexOf(key.Stations, dock.Name) < 0) return new Offer("This is not sold here.");
            if (Speech.WhyNot(world, ship, dock) is { } no) return new Offer(no);
            var packs = (key.Most - Count(world, ship, key)) / key.Pack;
            if (packs <= 0) return new Offer("You cannot carry more.");
            if (key.Price > 0)
            {
                if (!(world.Find<Wallet>() is { } wallets) || !wallets.Has(ship)) return new Offer("Nobody here takes lode.");
                packs = Math.Min(packs, wallets.Get(ship).Free / key.Price);
                if (packs <= 0) return new Offer("Not enough lode.");
            }
            if (key.Antimatter > 0)
            {
                packs = Math.Min(packs, world.Find<Antimatter>() is { } amounts && amounts.Has(ship) ? amounts.Get(ship).Amount / key.Antimatter : 0);
                if (packs <= 0) return new Offer("Not enough Antimatter.");
            }
            return new Offer(packs * key.Pack, packs * key.Price, packs * key.Antimatter);
        }
    }

    /// <summary>What a press on Buy brings (<see cref="Charges"/>) and takes, or why it does nothing (<see cref="No"/>).</summary>
    public readonly struct Offer
    {
        public readonly int Charges, Lode, Antimatter;
        public readonly string No;

        public Offer(int charges, int lode, int antimatter) { Charges = charges; Lode = lode; Antimatter = antimatter; No = null; }
        public Offer(string no) { Charges = Lode = Antimatter = 0; No = no; }
    }
}
