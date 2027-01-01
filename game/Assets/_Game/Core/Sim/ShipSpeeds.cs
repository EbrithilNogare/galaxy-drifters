using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The one rule of speed (decisions 2026-12-19, docs/design/01-ship.md): a ship's top speed is the thrust of its fitted engines over its class's mass, in Full HD pixels a second;
    /// no engine, no speed. The fitting feature works that out for a ship with a fitting (<see cref="Of"/>). Whoever needs the speed of a class that has no fitting (the pilots of Sol, the
    /// system's size, the exhaust of a pilot, flight when no feature fits ships, the garage's list) asks this: the class's speed with the standard engine (the first module for an engine slot that gives thrust,
    /// at mark 1) in every engine slot and the mass an NPC flies (<see cref="ShipClass.NpcMass"/>), worked out from the data, never a number of its own. Made once from the data (it keeps the answers).</summary>
    public sealed class ShipSpeeds
    {
        /// <summary>What the game says when a ship has no engine: the Fit screen's warning and the line after a refused move order.</summary>
        public const string NoEngine = "No engine fitted: this ship cannot fly.";

        readonly Dictionary<string, float> pixels = new Dictionary<string, float>();

        public ShipSpeeds(DataSet data)
        {
            var engine = Engine(data);
            var mark = Mark.Find(data, 1);
            var thrust = engine == null || mark == null ? 0f : engine.Of("thrust") * mark.FactorFor(engine);
            foreach (var s in data.Get(Ships.Topic())) pixels[s.Id] = Of(thrust * s.Shape.Engines, s.NpcMass);
        }

        /// <summary>The speed in pixels a second of thrust moved by a mass: 0 for a mass that is not above 0 (no division by 0, no NaN).</summary>
        public static float Of(float thrust, float mass) => thrust > 0f && mass > 0f ? thrust / mass : 0f;

        /// <summary>The standard engine of the data: the first module of an engine slot that gives thrust, or null when there is none (then no ship flies).</summary>
        public static ModuleKind Engine(DataSet data)
        {
            foreach (var m in data.Get(ModuleKind.Topic())) if (m.Kind == SlotKind.Engine && m.IsEngine) return m;
            return null;
        }

        /// <summary>Does the class exist in the data?</summary>
        public bool Knows(string shipClass) => shipClass != null && pixels.ContainsKey(shipClass);

        /// <summary>The class's speed with a standard M1 engine in every engine slot, in Full HD pixels a second; 0 for a class the data does not have.</summary>
        public float Pixels(string shipClass) => shipClass != null && pixels.TryGetValue(shipClass, out var v) ? v : 0f;

        /// <summary>The same in cells a second, the Sim's unit.</summary>
        public float Cells(string shipClass) => Ships.Cells(Pixels(shipClass));

        /// <summary>The slowest class's speed in pixels a second (0 when the data has no class or no engine).</summary>
        public float SlowestPixels
        {
            get
            {
                var slowest = float.MaxValue;
                foreach (var v in pixels.Values) if (v < slowest) slowest = v;
                return slowest == float.MaxValue ? 0f : slowest;
            }
        }
    }
}
