using System;
using System.Globalization;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The steps that bring an old save up to today's format, one per version: step i turns version i+1 into i+2.
    /// A step edits the JSON tree in place and never fails on data it does not know. Never edit a step after release:
    /// add a new one (old saves in tests/saves/ must keep loading).</summary>
    public sealed class SaveUpgrades
    {
        public delegate void Step(Json save);

        readonly Step[] steps;

        public SaveUpgrades(params Step[] steps) { this.steps = steps; }

        /// <summary>The version a save has after all steps: today's format.</summary>
        public int Current => steps.Length + 1;

        public Json Upgrade(Json save)
        {
            int version = (save["version"] ?? throw new FormatException("save has no version")).AsInt();
            if (version < 1 || version > Current) throw new FormatException($"save version {version} is unknown (this game reads 1 to {Current})");
            for (; version < Current; version++)
            {
                steps[version - 1](save);
                save.Set("version", Json.Of(version + 1));
            }
            return save;
        }
    }

    /// <summary>The save: JSON with a version number (docs/architecture.md → Save). Written and read through GD.Data's JSON tree,
    /// field by field, with no reflection. Today it holds the Core state: tick, random, entities and their bodies.</summary>
    public static class Save
    {
        /// <summary>The most characters a save may have: the server stores at most 256 KB (docs/architecture.md → Save), and a bigger text
        /// must be refused before its tree can fill a phone's memory.</summary>
        public const int MaxChars = 256 * 1024;

        /// <summary>The game's upgrade steps. Version 1 is the first format, so there are none yet.</summary>
        public static SaveUpgrades Upgrades => new SaveUpgrades();

        public static string Write(Simulation sim)
        {
            var entities = Json.Arr();
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Alive(id)) continue;
                var e = Json.Obj().Add("id", Json.Of(id));
                if (world.Bodies.Has(id))
                {
                    ref var b = ref world.Bodies.Get(id);
                    e.Add("body", Json.Obj().Add("pos", Pair(b.Pos)).Add("prev", Pair(b.Prev)).Add("vel", Pair(b.Vel)));
                }
                entities.Add(e);
            }
            return Json.Obj()
                .Add("version", Json.Of(Upgrades.Current))
                .Add("tick", Json.Of(sim.Tick))
                .Add("rng", Json.Of(sim.Rng.State.ToString("x16", CultureInfo.InvariantCulture)))
                .Add("nextId", Json.Of(world.NextId))
                .Add("entities", entities)
                .ToString();
        }

        /// <summary>Loads a save into a new simulation (made with the systems of the game, nothing else done to it yet).
        /// Old versions are upgraded first. A save that is unknown, broken or hostile throws <see cref="FormatException"/>
        /// and nothing else (then throw the simulation away: it may hold part of the save).</summary>
        public static void Read(string json, Simulation into, SaveUpgrades upgrades = null)
        {
            if (into.Tick != 0 || into.World.NextId != 1) throw new InvalidOperationException("load a save only into a new simulation");
            try { ReadInto(json, into, upgrades ?? Upgrades); }
            catch (JsonException e) { throw new FormatException("save is broken: " + e.Message, e); }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is OverflowException || e is IndexOutOfRangeException)
            {
                throw new FormatException("save is broken: " + e.Message, e);
            }
        }

        static void ReadInto(string json, Simulation into, SaveUpgrades upgrades)
        {
            var save = Json.Parse(json, maxLength: MaxChars);
            save.Expect(JsonKind.Object);
            upgrades.Upgrade(save);

            // Numbers bound every loop and array: a hostile save must not freeze the game or eat its memory.
            int nextId = save.Need("nextId").AsInt(), tick = save.Need("tick").AsInt();
            if (nextId < 1 || nextId > World.MaxIds) throw new FormatException($"save: nextId {nextId} is outside 1 to {World.MaxIds}");
            if (tick < 0) throw new FormatException($"save: tick {tick} is negative");
            if (!ulong.TryParse(save.Need("rng").AsString(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rng))
                throw new FormatException("save: rng is not a hex number of at most 16 digits");
            into.Restore(tick, rng);
            foreach (var e in save.Need("entities").Items)
            {
                e.Expect(JsonKind.Object);
                int id = e.Need("id").AsInt();
                if (id < 1 || id >= nextId) throw new FormatException($"save: {e.Path}: id {id} is outside 1 to nextId - 1");
                if (into.World.Alive(id)) throw new FormatException($"save: {e.Path}: id {id} appears twice");
                into.World.CreateAt(id);
                var b = e["body"];
                if (b != null)
                    into.World.Bodies.Set(id, new Body { Pos = Pair(b.Need("pos")), Prev = Pair(b.Need("prev")), Vel = Pair(b.Need("vel")) });
            }
            into.World.SkipTo(nextId);
        }

        static Json Pair(Vec2 v) => Json.Arr().Add(Json.Of(v.X)).Add(Json.Of(v.Y));

        static Vec2 Pair(Json a)
        {
            var items = a.Items;
            if (items.Count == 2 && items[0].Kind == JsonKind.Number && items[1].Kind == JsonKind.Number) return new Vec2(items[0].AsFloat(), items[1].AsFloat());
            throw new FormatException($"save: {a.Path} needs two numbers");
        }
    }
}
