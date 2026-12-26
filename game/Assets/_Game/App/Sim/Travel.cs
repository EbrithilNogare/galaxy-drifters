using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Map.Sim;
using GD.Features.Sol.Sim;

namespace GD.App.Sim
{
    /// <summary>Jumps between systems where the features meet (docs/design/05-energy-flight.md → Jumps between systems): the jump feature knows arcs and charges, the Map feature who borders whom and where the map draws each system, Sol
    /// which systems can be flown and how big each is; only the composition root may know all three. <see cref="Gates"/> gives the jump feature the arcs of a system and <see cref="Uncharted"/> its neighbours with no arc yet,
    /// <see cref="Hole"/> where the system's black hole is, <see cref="After"/> turns a finished jump or crossing into the save the next system is built from.</summary>
    public static class Travel
    {
        /// <summary>The arcs of <paramref name="system"/>: one for each neighbour on the Map (data/starmap.json) that data/systems.json lays out (decisions 2026-12-19), centred on the direction the map draws the line to it
        /// (<see cref="MapPlan.Position"/>, whose y is down: north up, as in the system; decisions 2026-12-15 "its direction on the Map"). None for a system the map does not chart. Each with its toll: what this system asks on the way out and the neighbour on the way in (the key "toll").</summary>
        public static JumpGate[] Gates(DataSet data, string system)
        {
            var plan = new MapPlan(data);
            var here = plan.SystemIndex(system);
            if (here < 0) return Array.Empty<JumpGate>();
            var gates = new List<JumpGate>();
            var leave = StarSystem.Find(data, system)?.Toll ?? 0;
            foreach (var n in plan.Neighbours(here))
            {
                var there = n < 0 ? null : StarSystem.Find(data, plan.Systems[n].Id);
                if (there == null) continue;
                gates.Add(new JumpGate(there.Id, plan.Systems[n].Name, Drawn(plan, here, n), leave + there.Toll));
            }
            return gates.ToArray();
        }

        /// <summary>The rule of the whole of <paramref name="system"/> (the key "rule" of data/starmap.json: radiation, dark or heat), or "".</summary>
        public static string Rule(DataSet data, string system)
        {
            foreach (var n in data.Get(StarNode.Topic()))
                if (n.Id == system) return n.Rule;
            return "";
        }

        /// <summary>The galaxy of <paramref name="system"/> (the key "galaxy" of data/starmap.json), or "" for a system the map does not chart.</summary>
        public static string Galaxy(DataSet data, string system)
        {
            foreach (var n in data.Get(StarNode.Topic()))
                if (n.Id == system) return n.Galaxy;
            return "";
        }

        /// <summary>The black hole of <paramref name="system"/> (the key "hole" of data/systems.json: it is the middle of the circle), or none.</summary>
        public static JumpHole Hole(DataSet data, string system)
        {
            var home = StarSystem.Find(data, system);
            if (home?.Hole == null) return default;
            var on = home.Hole.On;
            return new JumpHole(home.Middle, home.Hole.Radius, home.Hole.To, NameOf(data, home.Hole.To), home.Hole.Free, on == null ? default : new JumpOn(on.To, NameOf(data, on.To), on.Technology));
        }

        static string NameOf(DataSet data, string system) => StarSystem.Find(data, system)?.Name ?? system;

        /// <summary>What the skill Earth and back needs: this system, the start kit's (Earth's), and the names of the systems the game can lay out.</summary>
        public static JumpFar Far(DataSet data, string system) => new JumpFar(system, StartKit.Of(data).SystemId, id => StarSystem.Find(data, id)?.Name,
            id => (StarSystem.Find(data, system)?.Toll ?? 0) + (StarSystem.Find(data, id)?.Toll ?? 0));

        /// <summary>The neighbours of <paramref name="system"/> on the Map that data/systems.json does not lay out yet: no arc leads there.</summary>
        public static string[] Uncharted(DataSet data, string system)
        {
            var plan = new MapPlan(data);
            var here = plan.SystemIndex(system);
            var ids = new List<string>();
            if (here >= 0)
                foreach (var n in plan.Neighbours(here))
                    if (n >= 0 && StarSystem.Find(data, plan.Systems[n].Id) == null) ids.Add(plan.Systems[n].Id);
            return ids.ToArray();
        }

        /// <summary>The direction of the map's line from system <paramref name="from"/> to <paramref name="to"/> (indexes of <see cref="MapPlan.Systems"/>), degrees from east toward north.</summary>
        public static double Drawn(MapPlan plan, int from, int to)
        {
            var (x0, y0) = plan.Position(from);
            var (x1, y1) = plan.Position(to);
            return Math.Atan2(-(y1 - y0), x1 - x0) * 180.0 / Math.PI;
        }

        /// <summary>The save a finished jump (<see cref="JumpFeature.Done"/>) leads to: the game now (<see cref="GameSave.Capture"/> over <paramref name="basis"/>), moved to the next system's arc that faces back (the map's line the other way),
        /// at <see cref="JumpTuning.Arrive"/> of its radius. Everything else (cargo, cells, the ship) stays as it is. Null when the event leads nowhere this data knows.</summary>
        public static SaveData After(DataSet data, Simulation sim, int player, SaveData basis, in Event done, long unixNow)
        {
            var target = JumpFeature.TargetOf(sim, done);
            var next = target == null ? null : StarSystem.Find(data, target);
            if (next == null) return null;
            var crossing = JumpFeature.Crossing(done);
            var save = GameSave.Capture(sim, player, basis, unixNow);
            var far = (int)done.Value == JumpFeature.Far;
            var back = far && target == save.Back;
            var at = back ? new Vec2(save.BackX, save.BackY) : far ? next.Stations[0].At   // the skill Earth and back: over Earth's station, or where it began
                : crossing ? next.Start   // out of a black hole: the start point of the system on the other side (it has no arc facing back)
                : JumpFeature.Arrival(JumpTuning.Of(data), next.Middle, Chart.Radius(data, next), JumpFeature.Of(sim).Gates[(int)done.Value].Degrees);
            if (!far || back) { save.Back = ""; save.BackX = save.BackY = 0f; }   // used, or left behind by another jump
            save.System = next.Id; save.X = at.X; save.Y = at.Y;
            if (!far && !crossing) save.Head = Heading.Of(done.Point);   // the nose stays the way of the jump; out of a black hole and to or from Earth it stays as it was
            return save;
        }

        /// <summary>Every system the data has, as the Debug menu lists them.</summary>
        public static IReadOnlyList<(string Id, string Name)> Systems(DataSet data)
        {
            var all = new List<(string, string)>();
            foreach (var system in data.Get(StarSystem.Topic())) all.Add((system.Id, system.Name));
            return all;
        }

        /// <summary>The Debug menu's jump to any system: the game now, standing at that system's start point, no fuel cell spent; null for a system this data does not have.</summary>
        public static SaveData To(DataSet data, Simulation sim, int player, SaveData basis, string system, long unixNow)
        {
            var next = StarSystem.Find(data, system);
            if (next == null) return null;
            var save = GameSave.Capture(sim, player, basis, unixNow);
            save.System = next.Id; save.X = next.Start.X; save.Y = next.Start.Y; save.Back = ""; save.BackX = save.BackY = 0f;
            return save;
        }

        /// <summary>The trip of <see cref="Respawn"/> gave up: the ship stays where it woke.</summary>
        public static void StayHere(Simulation sim) => SolFeature.StayHere(sim);

        /// <summary>The save a lost ship's game goes on from when its last station is in another system (<see cref="SolFeature.FarWake"/>, docs/design/04-combat-death.md): the game now (cargo lost, the free ship), standing in that system's station;
        /// null when the ship wakes in this system.</summary>
        public static SaveData Respawn(DataSet data, Simulation sim, int player, SaveData basis, long unixNow)
        {
            var target = SolFeature.FarWake(sim);
            var next = target == null ? null : StarSystem.Find(data, target);
            if (next == null || next.Stations.Length == 0) return null;
            var save = GameSave.Capture(sim, player, basis, unixNow);
            save.System = next.Id; save.Home = next.Id; save.X = next.Stations[0].At.X; save.Y = next.Stations[0].At.Y;
            return save;
        }
    }
}
