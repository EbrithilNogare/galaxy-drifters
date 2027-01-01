using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Keys.Sim
{
    /// <summary>One key of a fight, an entry of data/keys.json. Two kinds: a <see cref="Shot"/> is chosen and stays chosen, each burst of the guns takes a charge; a <see cref="Use"/> does its thing once for a charge, then rests.
    /// What it does is another feature's: the key sends its <see cref="Command"/> (point.x = <see cref="Power"/>, point.y = <see cref="Seconds"/>) and a charge is gone when its <see cref="Event"/> answers. So a new key is an entry here and a small class that answers it.</summary>
    public sealed class FightKey : IEntry
    {
        public const string Shot = "shot", Use = "use";

        public string Id { get; }
        /// <summary>Its name and one sentence about it, for the player.</summary>
        public string Name { get; }
        public string Text { get; }
        public string Kind { get; }
        public float Power { get; }
        /// <summary>How long it works and how long it rests from the press on, seconds (only of a <see cref="Use"/>).</summary>
        public float Seconds { get; }
        public float Rest { get; }
        /// <summary>The most charges the pilot can have; 0: it is free and always there (one shot is).</summary>
        public int Most { get; }
        /// <summary>What <see cref="Pack"/> charges cost at a station, and the docks that sell them (data/systems.json stations).</summary>
        public int Price { get; }
        public int Antimatter { get; }
        public int Pack { get; }
        public string[] Stations { get; }
        public string Command { get; }
        public string Event { get; }
        /// <summary>The answer that says it would do nothing now (none: null), and what the player reads then.</summary>
        public string RefusedEvent { get; }
        public string Refused { get; }
        /// <summary>Its place in the data.</summary>
        public int Number { get; internal set; }

        public bool IsShot => Kind == Shot;
        public bool Free => Most == 0;

        public FightKey(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Text = f.String("text"); Kind = f.String("kind"); Command = f.String("command"); Event = f.String("event");
            if (Kind != Shot && Kind != Use) throw f.Bad("kind", $"is \"{Kind}\", must be \"{Shot}\" or \"{Use}\"");
            Power = Range(f, "power", IsShot ? 1f : .01f, IsShot ? 10f : 1f);
            Most = Whole(f, "most", 0, 1, 1000); Price = Whole(f, "price", 0, 1, 1000000); Antimatter = Whole(f, "antimatter", 0, 1, 1000); Pack = Whole(f, "pack", 1, 1, 1000);
            Stations = f.Has("stations") ? f.Strings("stations") : Array.Empty<string>();
            if (!IsShot)
            {
                Seconds = Range(f, "seconds", .1f, 60f); Rest = Range(f, "rest", 1f, 600f);
                if (Rest <= Seconds) throw f.Bad("rest", $"is {Rest}, must be more than seconds ({Seconds})");
                if (Free) throw f.Bad("kind", $"is \"{Use}\", which needs charges: \"most\"");
            }
            if (Free ? Price + Antimatter + Stations.Length > 0 : Price + Antimatter == 0 || Stations.Length == 0) throw f.Bad("id", $"is \"{Id}\": a key with charges (\"most\") has a price and stations, a free one has none");
            if (Pack > Math.Max(1, Most)) throw f.Bad("pack", $"is {Pack}, more than the most ({Most})");
            if (f.Has("refusedEvent")) { RefusedEvent = f.String("refusedEvent"); Refused = f.String("refused"); }
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        /// <summary>An optional whole number.</summary>
        static int Whole(Fields f, string name, int none, int min, int max)
        {
            if (!f.Has(name)) return none;
            var v = f.Int(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<FightKey> Topic() => new Topic<FightKey>("keys", f => new FightKey(f));

        /// <summary>Every key in the order of the data, checked against each other.</summary>
        public static FightKey[] All(DataSet data)
        {
            var keys = new List<FightKey>(data.Get(Topic()));
            var free = 0;
            for (var i = 0; i < keys.Count; i++)
            {
                keys[i].Number = i;
                if (keys[i].Free) free++;
                for (var j = 0; j < i; j++)
                    if (keys[j].Event == keys[i].Event && !(keys[i].IsShot && keys[j].IsShot)) throw new DataException(new[] { $"keys.json: {keys[i].Id} and {keys[j].Id} have the same event \"{keys[i].Event}\": nobody could tell which one was used" });
            }
            if (free != 1) throw new DataException(new[] { $"keys.json: {free} keys are free (no \"most\"), must be one: the normal shot" });
            if (keys.Count > KeysSave.MaxKeys) throw new DataException(new[] { $"keys.json: {keys.Count} keys, the save has room for {KeysSave.MaxKeys}" });
            return keys.ToArray();
        }
    }
}
