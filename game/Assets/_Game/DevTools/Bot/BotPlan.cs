using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.DevTools.Bot
{
    /// <summary>One thing the bot saves up for: a ship class ("ship") or all collectors of the lab at a level ("collectors").</summary>
    public sealed class Want
    {
        public string Kind, Ship;
        public int Level;
        public float By;
    }

    /// <summary>What the bot is told about the year plan: what to buy, in the order the plan wants it, and which amounts of cargo to note the time of. The bot knows no more of the plan than a player who read it.</summary>
    public sealed class BotPlan
    {
        public readonly List<Want> Wants = new List<Want>();
        /// <summary>Cargo amounts whose first time is a milestone: (resource, pieces).</summary>
        public readonly List<KeyValuePair<string, int>> Watch = new List<KeyValuePair<string, int>>();

        /// <summary>The plan from its JSON (<c>{"wants":[{"kind","ship","level","by"}],"watch":[{"res","n"}]}</c>); null text gives <see cref="Basic"/>.</summary>
        public static BotPlan Read(string text, BotData data)
        {
            if (string.IsNullOrEmpty(text)) return Basic(data);
            var plan = new BotPlan();
            var j = Json.Parse(text);
            if (j["wants"] != null)
                foreach (var w in j["wants"].Items)
                    plan.Wants.Add(new Want { Kind = w["kind"].AsString(), Ship = w["ship"] != null ? w["ship"].AsString() : null, Level = w["level"] != null ? (int)w["level"].AsFloat() : 0, By = w["by"] != null ? w["by"].AsFloat() : 0 });
            if (j["watch"] != null)
                foreach (var w in j["watch"].Items) plan.Watch.Add(new KeyValuePair<string, int>(w["res"].AsString(), (int)w["n"].AsFloat()));
            return plan;
        }

        /// <summary>No plan given: the ships dearest last, and the collectors at level 2 after the second ship.</summary>
        public static BotPlan Basic(BotData data)
        {
            var plan = new BotPlan();
            var ships = new List<ShipInfo>(data.Ships.Values);
            ships.Sort((a, b) => a.Price.CompareTo(b.Price));
            for (int i = 1; i < ships.Count; i++) plan.Wants.Add(new Want { Kind = "ship", Ship = ships[i].Id, By = i });
            plan.Wants.Insert(Math.Min(2, plan.Wants.Count), new Want { Kind = "collectors", Level = 2 });
            plan.Watch.Add(new KeyValuePair<string, int>("iron", 5));
            return plan;
        }
    }

    /// <summary>The things that happened first, each once: key, game tick, a short note. In the order they came.</summary>
    public sealed class Milestones
    {
        public sealed class Item
        {
            public string Key, Note;
            public int Tick;
        }

        public readonly List<Item> Items = new List<Item>();
        readonly HashSet<string> seen = new HashSet<string>();

        public bool Has(string key) => seen.Contains(key);

        public int TickOf(string key)
        {
            foreach (var i in Items) if (i.Key == key) return i.Tick;
            return -1;
        }

        /// <summary>Notes the key the first time only; returns whether it was new.</summary>
        public bool Add(string key, int tick, string note = "")
        {
            if (!seen.Add(key)) return false;
            Items.Add(new Item { Key = key, Tick = tick, Note = note });
            return true;
        }

        public Json ToJson()
        {
            var a = Json.Arr();
            foreach (var i in Items) a.Add(Json.Obj().Add("key", Json.Of(i.Key)).Add("tick", Json.Of(i.Tick)).Add("note", Json.Of(i.Note)));
            return a;
        }
    }
}
