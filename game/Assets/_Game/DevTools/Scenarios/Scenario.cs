using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>A scenario that cannot be read or run. The message names the place (<c>steps[3].at: ...</c>); <see cref="Step"/> is the
    /// index of the step it is about, or -1.</summary>
    public sealed class ScenarioException : Exception
    {
        public int Step { get; }
        public ScenarioException(string message, int step = -1) : base(message) { Step = step; }
    }

    public enum StepKind { Command, Expect, Snapshot }

    /// <summary>What a step expects: a value (or bounds) at a path of the state, or a count of events seen so far.</summary>
    public sealed class Expectation
    {
        /// <summary>The state path (null for an event expectation).</summary>
        public string Path { get; init; }
        public StatePath Parsed { get; init; }
        /// <summary>The exact value to find (a number is compared with <see cref="Tolerance"/>), or null when only bounds are given.</summary>
        public Json Value { get; init; }
        public float Tolerance { get; init; }
        public float? Min { get; init; }
        public float? Max { get; init; }
        /// <summary>The event type (null for a path expectation); <see cref="Entity"/> 0 = any entity.</summary>
        public string Event { get; init; }
        public int Entity { get; init; }
        public int MinCount { get; init; }
        public int MaxCount { get; init; } = -1;
    }

    public sealed class Step
    {
        public int Index { get; init; }
        /// <summary>The tick the step runs at: after the Sim has done this many ticks.</summary>
        public int At { get; init; }
        public StepKind Kind { get; init; }
        public Command Command { get; init; }
        /// <summary>A command's entity found by what it is, not by its number: a path to an entity of the state (<c>"entities[wreck=midt]"</c>), looked up when the step runs; null: <see cref="Command"/> names it.</summary>
        public StatePath CommandEntity { get; init; }
        public Expectation Expect { get; init; }
        public string Snapshot { get; init; }
        /// <summary>A snapshot's earlier snapshot whose picture this one must differ from (the real build checks it: the View drew the change).</summary>
        public string Differs { get; init; }
        /// <summary>A snapshot of the real build may show a menu screen: its id ("Lab", "Trade"), or "" to close the open one; null leaves the GUI as it is. The Sim runner ignores it.</summary>
        public string Screen { get; init; }
        /// <summary>With <see cref="Screen"/>: the moment of the screen's own animation to freeze it at, in seconds (the Lab's zoom), or -1 to let it run.</summary>
        public float ScreenAt { get; init; } = -1f;
        /// <summary>With <see cref="Screen"/>: the tab to show ("Craft"), or null.</summary>
        public string ScreenTab { get; init; }
    }

    public sealed class StartBody
    {
        public Vec2 Pos { get; init; }
        public Vec2 Vel { get; init; }
    }

    /// <summary>A scenario read from JSON (format: docs/testing.md → Scenarios). Strict: an unknown key, a wrong kind of value or steps out of
    /// order is an error that names the place, so a typo never passes silently.</summary>
    public sealed class Scenario
    {
        public const int MaxLength = 1 << 20, MaxSteps = 10000, MaxTick = 1 << 20, MaxBodies = 1000;

        public string Name { get; private set; }
        public int Seed { get; private set; }
        /// <summary>The system a new game starts in (the key <c>start.system</c>, an id of data/systems.json: the player stands at its start point); null: the start kit's (Sol).</summary>
        public string System { get; private set; }
        public string DataHash { get; private set; }
        public IReadOnlyList<StartBody> Bodies { get; private set; }
        public IReadOnlyList<Step> Steps { get; private set; }

        public static Scenario Parse(string text)
        {
            Json root;
            try { root = Json.Parse(text, 16, MaxLength); }
            catch (JsonException e) { throw new ScenarioException("not JSON: " + e.Message); }
            try { return Read(root); }
            catch (JsonException e) { throw new ScenarioException(e.Message); }
        }

        static Scenario Read(Json root)
        {
            Only(root, "", "version", "name", "note", "start", "steps");
            if (root["note"] != null) root["note"].AsString();   // free text for people: what the scenario shows, and what is true only today
            if (root["version"] != null && root["version"].AsInt() != 1) throw new ScenarioException("version: only version 1 is known");
            var name = root["name"] == null ? null : root["name"].AsString();
            if (name != null && !Names.Ok(name)) throw new ScenarioException($"name: \"{name}\" must be 1 to 40 letters, digits, - or _");

            var start = root.Need("start");
            Only(start, "start", "seed", "system", "dataHash", "bodies", "save", "fixture");
            foreach (var later in new[] { "save", "fixture" })
                if (start[later] != null) throw new ScenarioException($"start.{later}: not yet: a scenario starts from a seed (starting from a save or a fixture comes with the save feature)");
            var system = start["system"] == null ? null : start["system"].AsString();
            if (system != null && (system.Length == 0 || system.Length > 40)) throw new ScenarioException("start.system: must be 1 to 40 characters (an id of data/systems.json)");
            var seed = start.Need("seed").AsInt();
            if (seed < 0) throw new ScenarioException("start.seed: must be 0 or more");
            var bodies = new List<StartBody>();
            if (start["bodies"] != null)
            {
                var list = start["bodies"].Items;
                if (list.Count > MaxBodies) throw new ScenarioException($"start.bodies: at most {MaxBodies}");
                foreach (var b in list)
                {
                    Only(b, "start.bodies", "pos", "vel");
                    bodies.Add(new StartBody { Pos = Point(b.Need("pos")), Vel = b["vel"] == null ? Vec2.Zero : Point(b["vel"]) });
                }
            }

            var steps = new List<Step>();
            var items = root.Need("steps").Items;
            if (items.Count > MaxSteps) throw new ScenarioException($"steps: at most {MaxSteps}");
            var snapshots = new Dictionary<string, int>();
            for (int i = 0; i < items.Count; i++)
            {
                var step = ReadStep(items[i], i);
                if (steps.Count > 0 && step.At < steps[steps.Count - 1].At)
                    throw new ScenarioException($"steps[{i}].at: {step.At} is before steps[{i - 1}] (tick {steps[steps.Count - 1].At}): steps go in time order", i);
                if (step.Kind == StepKind.Snapshot)
                {
                    if (snapshots.TryGetValue(step.Snapshot, out var first)) throw new ScenarioException($"steps[{i}].snapshot: \"{step.Snapshot}\" is already used by steps[{first}]", i);
                    if (step.Differs != null && !snapshots.ContainsKey(step.Differs))
                        throw new ScenarioException($"steps[{i}].differs: \"{step.Differs}\" is not an earlier snapshot", i);
                    snapshots[step.Snapshot] = i;
                }
                steps.Add(step);
            }
            return new Scenario
            {
                Name = name, Seed = seed, System = system, Bodies = bodies, Steps = steps,
                DataHash = start["dataHash"] == null ? null : start["dataHash"].AsString(),
            };
        }

        static Step ReadStep(Json s, int i)
        {
            var where = $"steps[{i}]";
            try
            {
                Only(s, where, "at", "command", "expect", "snapshot", "camera", "differs", "screen", "screenAt", "screenTab");
                int at = s.Need("at").AsInt();
                if (at < 0 || at > MaxTick) throw new ScenarioException($"{where}.at: {at} is outside 0 to {MaxTick}", i);
                int kinds = (s["command"] != null ? 1 : 0) + (s["expect"] != null ? 1 : 0) + (s["snapshot"] != null ? 1 : 0);
                if (kinds != 1) throw new ScenarioException($"{where}: needs exactly one of command, expect, snapshot (found {kinds})", i);
                if (s["camera"] != null) throw new ScenarioException($"{where}.camera: not yet: a snapshot is drawn by the default camera (a camera API for the View comes later)", i);
                if (s["differs"] != null && s["snapshot"] == null) throw new ScenarioException($"{where}.differs: only a snapshot can differ from another", i);
                if (s["snapshot"] == null && (s["screen"] != null || s["screenAt"] != null || s["screenTab"] != null)) throw new ScenarioException($"{where}: screen, screenAt and screenTab belong to a snapshot", i);
                if (s["command"] != null)
                {
                    var c = s["command"];
                    var byPath = c["entity"] != null && c["entity"].Kind == JsonKind.String ? StatePath.Parse(c["entity"].AsString()) : null;
                    return new Step { Index = i, At = at, Kind = StepKind.Command, Command = ReadCommand(c), CommandEntity = byPath };
                }
                if (s["expect"] != null) return new Step { Index = i, At = at, Kind = StepKind.Expect, Expect = Expectations.Read(s["expect"]) };
                var name = s["snapshot"].AsString();
                if (!Names.Ok(name)) throw new ScenarioException($"{where}.snapshot: \"{name}\" must be 1 to 40 letters, digits, - or _ (it names files)", i);
                var screen = s["screen"] == null ? null : s["screen"].AsString();
                if (screen != null && screen.Length > 0 && !Names.Ok(screen)) throw new ScenarioException($"{where}.screen: \"{screen}\" must be a screen id (letters and digits), or \"\" to close", i);
                var screenAt = s["screenAt"] == null ? -1f : s["screenAt"].AsFloat();
                if (screenAt > 60f) throw new ScenarioException($"{where}.screenAt: {screenAt} is more than 60 seconds", i);
                var tab = s["screenTab"] == null ? null : s["screenTab"].AsString();
                if ((s["screenAt"] != null || tab != null) && screen == null) throw new ScenarioException($"{where}: screenAt and screenTab need a screen", i);
                if (tab != null && !Names.Ok(tab)) throw new ScenarioException($"{where}.screenTab: \"{tab}\" must be a tab name (letters and digits)", i);
                return new Step { Index = i, At = at, Kind = StepKind.Snapshot, Snapshot = name, Differs = s["differs"] == null ? null : s["differs"].AsString(), Screen = screen, ScreenAt = screenAt, ScreenTab = tab };
            }
            catch (JsonException e) { throw new ScenarioException(e.Message, i); }
            catch (ScenarioException e) when (e.Step < 0) { throw new ScenarioException(e.Message, i); }
        }

        /// <summary>The command JSON of the TestBridge: <c>{type, entity, point:[x, y]}</c>; in a scenario the entity may be a path to it in the state (<see cref="Step.CommandEntity"/>).</summary>
        static Command ReadCommand(Json c)
        {
            Only(c, c.Path, "type", "entity", "point");
            var type = c.Need("type").AsString();
            if (type.Length == 0 || type.Length > 64) throw new ScenarioException($"{c.Path}.type: 1 to 64 characters");
            return new Command(type, c["entity"] == null || c["entity"].Kind == JsonKind.String ? 0 : c["entity"].AsInt(), c["point"] == null ? Vec2.Zero : Point(c["point"]));
        }

        internal static Vec2 Point(Json p)
        {
            if (p.Kind != JsonKind.Array || p.Count != 2) throw new ScenarioException($"{p.Path}: expected [x, y]");
            return new Vec2(p.Items[0].AsFloat(), p.Items[1].AsFloat());
        }

        internal static void Only(Json o, string where, params string[] allowed)
        {
            o.Expect(JsonKind.Object);
            foreach (var key in o.Keys)
                if (Array.IndexOf(allowed, key) < 0)
                    throw new ScenarioException($"{(where.Length == 0 ? "the scenario" : where)}: unknown key \"{key}\" (allowed: {string.Join(", ", allowed)})");
        }
    }

    static class Names
    {
        internal static bool Ok(string name)
        {
            if (name.Length == 0 || name.Length > 40) return false;
            foreach (var c in name)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false;
            return true;
        }
    }
}
