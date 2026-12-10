using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GD.Core.Sim
{
    /// <summary>The steps that bring an old save up to today's format, one per version: step i turns version i+1 into i+2.
    /// A step edits the JSON tree in place and never fails on data it does not know. Never edit a step after release:
    /// add a new one (old saves in tests/saves/ must keep loading).</summary>
    public sealed class SaveUpgrades
    {
        public delegate void Step(JObject save);

        readonly Step[] steps;

        public SaveUpgrades(params Step[] steps) { this.steps = steps; }

        /// <summary>The version a save has after all steps: today's format.</summary>
        public int Current => steps.Length + 1;

        public JObject Upgrade(JObject save)
        {
            int version = save.Value<int?>("version") ?? throw new FormatException("save has no version");
            if (version < 1 || version > Current) throw new FormatException($"save version {version} is unknown (this game reads 1 to {Current})");
            for (; version < Current; version++)
            {
                steps[version - 1](save);
                save["version"] = version + 1;
            }
            return save;
        }
    }

    /// <summary>The save: JSON with a version number (docs/architecture.md → Save). Written and read through the JSON tree,
    /// field by field, with no reflection. Today it holds the Core state: tick, random, entities and their bodies.</summary>
    public static class Save
    {
        /// <summary>The game's upgrade steps. Version 1 is the first format, so there are none yet.</summary>
        public static SaveUpgrades Upgrades => new SaveUpgrades();

        public static string Write(Simulation sim)
        {
            var entities = new JArray();
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Alive(id)) continue;
                var e = new JObject { ["id"] = id };
                if (world.Bodies.Has(id))
                {
                    ref var b = ref world.Bodies.Get(id);
                    e["body"] = new JObject { ["pos"] = Pair(b.Pos), ["prev"] = Pair(b.Prev), ["vel"] = Pair(b.Vel) };
                }
                entities.Add(e);
            }
            var save = new JObject
            {
                ["version"] = Upgrades.Current,
                ["tick"] = sim.Tick,
                ["rng"] = sim.Rng.State.ToString("x16", CultureInfo.InvariantCulture),
                ["nextId"] = world.NextId,
                ["entities"] = entities,
            };
            return save.ToString(Formatting.None);
        }

        /// <summary>Loads a save into a new simulation (made with the systems of the game, nothing else done to it yet).
        /// Old versions are upgraded first. A save that is unknown, broken or hostile throws <see cref="FormatException"/>
        /// and nothing else (then throw the simulation away: it may hold part of the save).</summary>
        public static void Read(string json, Simulation into, SaveUpgrades upgrades = null)
        {
            if (into.Tick != 0 || into.World.NextId != 1) throw new InvalidOperationException("load a save only into a new simulation");
            try { ReadInto(json, into, upgrades ?? Upgrades); }
            catch (Exception e) when (e is JsonException || e is InvalidCastException || e is ArgumentException || e is InvalidOperationException
                || e is OverflowException || e is IndexOutOfRangeException || e is NullReferenceException)
            {
                throw new FormatException("save is broken: " + e.Message, e);
            }
        }

        static void ReadInto(string json, Simulation into, SaveUpgrades upgrades)
        {
            var save = JObject.Parse(json);
            upgrades.Upgrade(save);

            // Numbers bound every loop and array: a hostile save must not freeze the game or eat its memory.
            int nextId = Need<int>(save, "nextId"), tick = Need<int>(save, "tick");
            if (nextId < 1 || nextId > World.MaxIds) throw new FormatException($"save: nextId {nextId} is outside 1 to {World.MaxIds}");
            if (tick < 0) throw new FormatException($"save: tick {tick} is negative");
            if (!ulong.TryParse(Need<string>(save, "rng"), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rng))
                throw new FormatException("save: rng is not a hex number of at most 16 digits");
            into.Restore(tick, rng);
            foreach (var token in Need<JArray>(save, "entities"))
            {
                if (!(token is JObject e)) throw new FormatException($"save: {token.Path} is not an entity object");
                int id = Need<int>(e, "id");
                if (id < 1 || id >= nextId) throw new FormatException($"save: {e.Path}: id {id} is outside 1 to nextId - 1");
                if (into.World.Alive(id)) throw new FormatException($"save: {e.Path}: id {id} appears twice");
                into.World.CreateAt(id);
                if (e["body"] is JObject b)
                    into.World.Bodies.Set(id, new Body { Pos = Pair(Need<JArray>(b, "pos")), Prev = Pair(Need<JArray>(b, "prev")), Vel = Pair(Need<JArray>(b, "vel")) });
            }
            into.World.SkipTo(nextId);
        }

        static T Need<T>(JObject o, string name)
        {
            var token = o[name] ?? throw new FormatException($"save: {o.Path}.{name} is missing");
            if (token is T same) return same;
            try { return token.Value<T>(); }
            catch (Exception e) when (e is FormatException || e is InvalidCastException || e is OverflowException || e is ArgumentException)
            {
                throw new FormatException($"save: {token.Path} has the wrong type", e);
            }
        }

        static JArray Pair(Vec2 v) => new JArray(v.X, v.Y);
        static Vec2 Pair(JArray a)
        {
            if (a.Count == 2 && IsNumber(a[0]) && IsNumber(a[1])) return new Vec2((float)a[0], (float)a[1]);
            throw new FormatException($"save: {a.Path} needs two numbers");
        }

        static bool IsNumber(JToken t) => t.Type == JTokenType.Float || t.Type == JTokenType.Integer;
    }
}
