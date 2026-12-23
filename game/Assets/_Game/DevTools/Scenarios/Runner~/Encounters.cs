using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Sol.Sim;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>How often the player meets somebody (docs/testing.md → The playthrough). The start kit's ship flies about one spot (near the station, or far out at four points seven tenths of the system's radius
    /// from its middle, or on the straight way from the station to each jump arc) while a new game runs, and every pilot or foe that comes onto the screen is one meeting. The screen is the game camera's at the zoom a game starts with, on a 16:9 screen, the ship in its
    /// middle (Core's <see cref="CameraRig"/>); a ship that leaves the screen counts again only after <see cref="ForgetSeconds"/> off it. The player is healed every second, so no fight ends a measurement.
    /// It only measures: nothing of the game is changed.</summary>
    static class Encounters
    {
        const float Aspect = 16f / 9f, Far = 0.7f, NearRoam = 40f, FarRoam = 30f;
        const int WarmSeconds = 60, ForgetSeconds = 30, Sample = 10;

        public static Json Measure(Host host, ulong seed, string[] systems, int nearMinutes, int farMinutes)
        {
            var rows = Json.Arr();
            foreach (var id in systems)
            {
                var system = StarSystem.Find(host.Data, id) ?? throw new DataException(new[] { $"systems.json: no system \"{id}\"" });
                var near = new Count();
                Watch(host, seed, id, system.Stations[0].At, NearRoam, nearMinutes, near);
                rows.Add(near.Row(id, "near the station"));
                var far = new Count();
                var reach = Far * Chart.Radius(host.Data, system);
                foreach (var (x, y) in new[] { (0f, 1f), (1f, 0f), (0f, -1f), (-1f, 0f) })
                    Watch(host, seed, id, system.Middle + new Vec2(x, y) * reach, FarRoam, farMinutes, far);
                rows.Add(far.Row(id, "far out"));
                var way = new Count();
                var place = new Place { Middle = system.Middle, Radius = Chart.Radius(host.Data, system) };
                foreach (var gate in Travel.Gates(host.Data, id))
                    Watch(host, seed, id, system.Stations[0].At, NearRoam, farMinutes, way, JumpFeature.CourseTo(JumpTuning.Of(host.Data), gate, place, system.Stations[0].At));
                rows.Add(way.Row(id, "on the way to a jump arc"));
            }
            return rows;
        }

        sealed class Count
        {
            public int Ships, Foes, Samples;
            public long OnScreen;

            public Json Row(string system, string where)
            {
                var minutes = Samples * Sample / (float)(60 * Simulation.TickRate);
                return Json.Obj().Add("system", Json.Of(system)).Add("where", Json.Of(where)).Add("minutes", Json.Of(minutes))
                    .Add("ships", Json.Of(Ships / minutes)).Add("foes", Json.Of(Foes / minutes)).Add("onScreen", Json.Of(OnScreen / (float)Samples));
            }
        }

        static void Watch(Host host, ulong seed, string system, Vec2 spot, float roam, int minutes, Count into, Vec2? goal = null)
        {
            var kit = StartKit.Of(host.Data);
            var save = new SaveData { System = system, Flying = kit.Ship, X = spot.X, Y = spot.Y };
            save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new ShipSetup { Ship = kit.Ship, Fitting = new List<Placed>(kit.Fitting) });
            var sim = NewGame.Create(seed, host.Data, out var player, save, 0);

            var heights = HeightTuning.Of(host.Data);
            var zoom = CameraTuning.Of(host.Data).ZoomMax;
            var lift = CameraRig.Lift(heights.Player);
            var rng = new Rng(seed ^ 0x5EE7UL);
            var seen = new Dictionary<int, int>();   // ship -> the last tick it was on the screen
            int warm = WarmSeconds * Simulation.TickRate, end = warm + minutes * 60 * Simulation.TickRate;
            while (sim.Tick < end)
            {
                if (goal.HasValue) { if (sim.Tick >= warm && sim.Tick % (5 * Simulation.TickRate) == 0) sim.Send(new Command(Commands.MoveTo, player, goal.Value)); }
                else if (sim.Tick % (5 * Simulation.TickRate) == 0)
                    sim.Send(new Command(Commands.MoveTo, player, spot + new Vec2(rng.NextFloat() * 2f - 1f, rng.NextFloat() * 2f - 1f) * roam));
                if (sim.Tick % Simulation.TickRate == 0) sim.Send(new Command(Combat.Heal, player));
                sim.Step();
                if (sim.Tick % Sample != 0) continue;
                var me = sim.World.Bodies.Get(player).Pos;
                var eye = CameraRig.Eye(me.X, me.Y, zoom, lift);
                var counted = sim.Tick > warm;
                if (counted) into.Samples++;
                for (int id = 1; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Npcs.Has(id) || !sim.World.Bodies.Has(id)) continue;
                    var at = sim.World.Bodies.Get(id).Pos;
                    var (x, y, depth) = CameraRig.Project(eye, at.X, heights.Npc, at.Y);
                    if (depth <= 0f || Math.Abs(x) > Aspect || Math.Abs(y) > 1f) continue;
                    var fresh = !seen.TryGetValue(id, out var last) || sim.Tick - last > ForgetSeconds * Simulation.TickRate;
                    seen[id] = sim.Tick;
                    if (!counted) continue;
                    into.OnScreen++;
                    if (!fresh) continue;
                    into.Ships++;
                    if (!sim.World.Npcs.Get(id).Friendly) into.Foes++;
                }
            }
        }
    }
}
