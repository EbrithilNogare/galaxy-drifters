using GD.Core.Sim;
using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.DevTools.Bot
{
    /// <summary>A ship class as the bot needs it (data/ships.json).</summary>
    public sealed class ShipInfo
    {
        public string Id;
        public int Level, Price, Floors, W, H, Engines, Outer, Hull, Cargo;
        public int Inner => Floors * W * H;
    }

    /// <summary>A module kind (data/modules.json): <see cref="Slot"/> 0 = inner grid, 1 = engine slot, 2 = laser slot. <see cref="Dps"/>, <see cref="ShieldPoints"/> and <see cref="Regen"/> are what one at Mark 1 gives (0 for other kinds).</summary>
    public sealed class ModuleInfo
    {
        public string Id;
        public int Price, Slot;
        public float Dps, ShieldPoints, Regen;
    }

    /// <summary>The shop of a station (data/shops.json): each module of it is sold at the mark of the same index in <see cref="Marks"/>.</summary>
    public sealed class ShopInfo
    {
        public string Station;
        public string[] Modules;
        public int[] Marks;
    }

    /// <summary>What the bot reads from the game's data, the way a player reads a shop window: raw JSON topics (data/*.json) parsed into the few numbers it needs, never the features' code.</summary>
    public sealed class BotData
    {
        public readonly Dictionary<string, ShipInfo> Ships = new Dictionary<string, ShipInfo>();
        public readonly Dictionary<string, ModuleInfo> Modules = new Dictionary<string, ModuleInfo>();
        public readonly List<ShopInfo> Shops = new List<ShopInfo>();
        /// <summary>The main missions in order up to the first that sends the bot to another system (data/missions.json ids), the contract slots, the pickup queue length.</summary>
        public readonly List<string> Missions = new List<string>();
        /// <summary>Where the delivery missions go (mission id → the place): the bot loads at the station, then flies there.</summary>
        public readonly Dictionary<string, Vec2> Deliveries = new Dictionary<string, Vec2>();
        public int ContractSlots = 3, PickupQueue = 8;
        /// <summary>Foes by ship class: shield and damage per second (data/foes.json); duty = the share of time a beam burns (data/combat.json); reach = laser reach in cells at level 1.</summary>
        public readonly Dictionary<string, float[]> Foes = new Dictionary<string, float[]>();
        /// <summary>The ship class each foe flies (data/foes.json "class", else its own id).</summary>
        public readonly Dictionary<string, string> FoeClass = new Dictionary<string, string>();
        public float Duty = 0.83f, Reach = 32.25f;
        /// <summary>Cells beyond a station's circle where nobody fires (data/combat.json safeMargin).</summary>
        public float SafeMargin;
        /// <summary>The lab: gas ids in order, the lode, gas and player level each collector upgrade needs (index = its level - 1), the cost of one fuel cell.</summary>
        public readonly List<string> Gases = new List<string>();
        public int[] UpLode = new int[0], UpGas = new int[0], UpLevel = new int[0];
        public int CellHydrogen = 40, CellHelium = 10;

        public static BotData Read(IReadOnlyDictionary<string, string> files)
        {
            var d = new BotData();
            foreach (var s in Topic(files, "ships"))
                d.Ships[Str(s, "id")] = new ShipInfo { Id = Str(s, "id"), Level = I(s, "level"), Price = I(s, "price"), Floors = I(s, "floors"), W = I(s, "w"), H = I(s, "h"), Engines = I(s, "engines"), Outer = I(s, "outer"), Hull = I(s, "hull"), Cargo = I(s, "cargo") };
            foreach (var m in Topic(files, "modules"))
            {
                var slot = Str(m, "slot");
                d.Modules[Str(m, "id")] = new ModuleInfo { Id = Str(m, "id"), Price = I(m, "price"), Slot = slot == "inner" ? 0 : slot == "engine" ? 1 : 2, Dps = Out(m, "dps"), ShieldPoints = Out(m, "shield"), Regen = Out(m, "regen") };
            }
            foreach (var s in Topic(files, "shops"))
            {
                var modules = new List<string>(); var marks = new List<int>();
                foreach (var x in s["items"].Items) { modules.Add(Str(x, "module")); marks.Add(I(x, "mark")); }
                d.Shops.Add(new ShopInfo { Station = Str(s, "station"), Modules = modules.ToArray(), Marks = marks.ToArray() });
            }
            foreach (var m in Topic(files, "missions"))
            {
                if (m["place"] != null) break;   // the bot plays Sol only: a mission that sends it to mine in another system (and all after it) is out of its reach
                d.Missions.Add(Str(m, "id"));
                if (m["to"] != null) d.Deliveries[Str(m, "id")] = new Vec2(F(m["to"], "x"), F(m["to"], "y"));
            }
            foreach (var c in Topic(files, "contracts")) { d.ContractSlots = I(c, "slots"); break; }
            foreach (var p in Topic(files, "pickup")) { d.PickupQueue = I(p, "queue"); break; }
            foreach (var f in Topic(files, "foes")) { d.Foes[Str(f, "id")] = new[] { F(f, "shield"), F(f, "dps") }; d.FoeClass[Str(f, "id")] = f["class"] != null ? Str(f, "class") : Str(f, "id"); }
            foreach (var c in Topic(files, "combat"))
            {
                d.Reach = F(c, "laserRange") * F(c, "rangeScale", 0) / 20f;   // Ships.PixelsPerCell
                var on = F(c, "beamOn"); d.Duty = on / (on + F(c, "beamOff"));
                d.SafeMargin = F(c, "safeMargin") / 20f;   // Ships.PixelsPerCell
                break;
            }
            foreach (var g in Topic(files, "labgases")) d.Gases.Add(Str(g, "id"));
            foreach (var t in Topic(files, "labtuning"))
            {
                d.UpLode = Ints(t["upgrade"], "lode"); d.UpGas = Ints(t["upgrade"], "gas"); d.UpLevel = Ints(t["upgrade"], "level");
                break;
            }
            foreach (var r in Topic(files, "labrecipes"))
                if (Str(r, "id") == "cell") { d.CellHydrogen = I(r["cost"], "hydrogen"); d.CellHelium = I(r["cost"], "helium"); }
            return d;
        }

        /// <summary>Whether this station sells the module at that mark (the bot buys mark 1 only: later ones need module parts and ore it does not gather).</summary>
        public bool Sells(string station, string module, int mark)
        {
            foreach (var s in Shops)
            {
                if (s.Station != station) continue;
                var at = Array.IndexOf(s.Modules, module);
                if (at >= 0 && s.Marks[at] == mark) return true;
            }
            return false;
        }

        static IEnumerable<Json> Topic(IReadOnlyDictionary<string, string> files, string name) =>
            files.TryGetValue(name, out var text) ? Json.Parse(text).Items : new List<Json>();

        static float Out(Json m, string key) => m["out"] != null && m["out"][key] != null ? m["out"][key].AsFloat() : 0f;
        static string Str(Json o, string key) => o[key].AsString();
        static int I(Json o, string key) => (int)Math.Round(o[key].AsFloat());
        static float F(Json o, string key, int at = -1) => at >= 0 ? o[key].Items[at].AsFloat() : o[key].AsFloat();

        static int[] Ints(Json o, string key)
        {
            var list = new List<int>();
            foreach (var x in o[key].Items) list.Add((int)Math.Round(x.AsFloat()));
            return list.ToArray();
        }
    }
}
