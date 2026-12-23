using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Bot
{
    /// <summary>A thing in the world the bot may go to: a rock, a foe or a wreck.</summary>
    public sealed class Thing
    {
        public int Id, Amount;
        public Vec2 Pos;
        public float Hp, Shield;
        public string Kind;
    }

    /// <summary>What the player sees, read from the state document (<see cref="GD.DevTools.Scenarios.StateJson"/>): the own ship, the station, rocks, foes and wrecks, the lab and the orders.</summary>
    public sealed class BotView
    {
        public int Tick, Id, Level, Xp, Lode, CargoMax, CargoUsed, Target, QueueLength, MainDone, MainProgress, Offers, ContractsDone, CellsCount, CellsMax, CellsQueued, LabQueue;
        public Vec2 Pos;
        public string Ship, Dock;
        /// <summary>The order the HUD tracks ("m", "c0".., "" none).</summary>
        public string Track = "";
        public float Hp, Shield, ShieldMax, Dps, Regen;
        public bool Firing, Upgrading, Moving;
        public Vec2 StationPos;
        public float StationRadius;
        /// <summary>The pilot owns the jump drive; a charge runs; a study runs in the lab.</summary>
        public bool JumpOwned, JumpCharging, Studying;
        /// <summary>The lab's topics that wait to be studied (a whole book, a drop) and those already studied.</summary>
        public readonly List<string> Topics = new List<string>(), Studied = new List<string>();
        public readonly Dictionary<string, int> Cargo = new Dictionary<string, int>(), Gas = new Dictionary<string, int>(), Collectors = new Dictionary<string, int>();
        public readonly Dictionary<int, string> Fitted = new Dictionary<int, string>();
        public readonly Dictionary<string, int> Free = new Dictionary<string, int>();
        public readonly List<string> Owned = new List<string>();
        /// <summary>Taken contracts as (resource, pieces still wanted).</summary>
        public readonly List<KeyValuePair<string, int>> Contracts = new List<KeyValuePair<string, int>>();
        public readonly List<Thing> Rocks = new List<Thing>(), Foes = new List<Thing>(), Wrecks = new List<Thing>();
        public readonly HashSet<int> Queued = new HashSet<int>();

        public bool Docked => Dock != null && (Pos - StationPos).Length <= StationRadius - 2f;
        public float Free01 => CargoMax <= 0 ? 0f : 1f - (float)CargoUsed / CargoMax;

        public static BotView Read(Json state)
        {
            var v = new BotView { Tick = N(state, "tick") };
            foreach (var e in state["entities"].Items)
            {
                if (e["ship"] != null) v.ReadMe(e);
                else if (e["dock"] != null) { v.Dock = e["dock"].AsString(); v.StationPos = P(e); v.StationRadius = F(e, "cells") / 2f; }
                else if (e["rock"] != null && e["taken"] == null) v.Rocks.Add(new Thing { Id = N(e, "id"), Pos = P(e), Amount = N(e, "left"), Kind = e["rock"].AsString() });
                else if (e["wreck"] != null && e["taken"] == null) v.Wrecks.Add(new Thing { Id = N(e, "id"), Pos = P(e), Amount = N(e, "pieces"), Kind = e["foe"] != null ? e["foe"].AsString() : e["wreck"].AsString() });   // the enemy of data/foes.json, as below
                else if (e["pilot"] != null && e["hp"] != null && e["friendly"] == null) v.Foes.Add(new Thing { Id = N(e, "id"), Pos = P(e), Hp = F(e, "hp"), Shield = F(e, "shield"), Kind = e["foe"] != null ? e["foe"].AsString() : e["pilot"].AsString() });   // the foe of data/foes.json (the state says it when it is not the class)
            }
            return v;
        }

        void ReadMe(Json e)
        {
            Id = N(e, "id"); Pos = P(e); Ship = e["ship"].AsString(); Level = N(e, "level"); Xp = N(e, "xp"); Lode = N(e, "lode");
            CargoMax = N(e, "cargoMax"); CargoUsed = N(e, "cargoUsed"); Hp = F(e, "hp"); Shield = F(e, "shield"); Target = N(e, "target"); Firing = e["firing"] != null && e["firing"].AsBool();
            Moving = e["dest"] != null && e["dest"].Kind == JsonKind.Array;
            if (e["stats"] != null) { ShieldMax = F(e["stats"], "shield"); Dps = F(e["stats"], "dps"); Regen = F(e["stats"], "regen"); }
            Ints(e["cargo"], Cargo);
            if (e["queue"] != null) { QueueLength = e["queue"].Count; foreach (var q in e["queue"].Items) Queued.Add(q.AsInt()); }
            var prefix = Ship + "_";
            if (e["fitted"] != null)
                foreach (var k in e["fitted"].Keys)
                    if (k.StartsWith(prefix, StringComparison.Ordinal)) Fitted[int.Parse(k.Substring(prefix.Length))] = e["fitted"][k].AsString();
            if (e["spare"] != null) Ints(e["spare"]["free"], Free);
            if (e["ships"] != null) foreach (var s in e["ships"].Items) Owned.Add(s.AsString());
            var m = e["missions"];
            if (m != null)
            {
                Track = m["track"] != null && m["track"].Kind == JsonKind.String ? m["track"].AsString() : ""; MainDone = N(m, "mainDone"); MainProgress = N(m, "progress"); Offers = N(m, "offers"); ContractsDone = N(m, "contractsDone");
                foreach (var c in m["contracts"].Items) Contracts.Add(new KeyValuePair<string, int>(c["res"].AsString(), N(c, "n") - N(c, "done")));
            }
            var lab = e["lab"];
            if (lab != null)
            {
                Ints(lab["gas"], Gas); Ints(lab["levels"], Collectors);
                Upgrading = lab["upgrade"] != null && lab["upgrade"].Kind == JsonKind.Object;
                LabQueue = lab["queue"].Count;
                Studying = lab["research"] != null && lab["research"].Kind == JsonKind.Object;
                foreach (var x in lab["owned"].Items) Topics.Add(x.AsString());
                foreach (var x in lab["done"].Items) Studied.Add(x.AsString());
            }
            var jump = e["jump"];
            if (jump != null) { JumpOwned = jump["owned"].AsBool(); JumpCharging = jump["charging"].AsBool(); }
            if (e["cells"] != null) { CellsCount = N(e["cells"], "count"); CellsMax = N(e["cells"], "max"); CellsQueued = N(e["cells"], "queued"); }
        }

        static void Ints(Json o, Dictionary<string, int> into)
        {
            if (o == null || o.Kind != JsonKind.Object) return;
            foreach (var k in o.Keys) into[k] = (int)Math.Round(o[k].AsFloat());
        }

        static int N(Json o, string key) => o != null && o[key] != null && o[key].Kind == JsonKind.Number ? (int)Math.Round(o[key].AsFloat()) : 0;
        static float F(Json o, string key) => o != null && o[key] != null && o[key].Kind == JsonKind.Number ? o[key].AsFloat() : 0f;
        static Vec2 P(Json e) => new Vec2(e["pos"].Items[0].AsFloat(), e["pos"].Items[1].AsFloat());
    }
}
