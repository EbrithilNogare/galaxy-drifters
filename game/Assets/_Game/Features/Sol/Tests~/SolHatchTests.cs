using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The traffic's turns at the opening of Earth Station's deck (data/hatch.json, <see cref="Pilots.Ride"/>): one ship at a time, a ship that leaves stands still until it has climbed out, one that comes in
    /// waits outside; a new ship of the player's has it to itself; a station without an opening works as before.</summary>
    public class SolHatchTests
    {
        static readonly Vec2 Earth = new Vec2(89, 6);

        static List<int> InIt(Simulation sim, HatchTuning h)
        {
            var store = sim.World.Find<Pilot>();
            var ids = new List<int>();
            for (int id = 1; id < sim.World.NextId; id++) if (store.Has(id) && store.Get(id).Kind == CastKind.Traffic && Pilots.Ride(h, store.Get(id)) >= 0f) ids.Add(id);
            return ids;
        }

        [Test]
        public void OneShipAtATimeUsesTheOpeningAndEveryOneStandsOverIt()
        {
            var data = AppSimTests.RepoData();
            var h = HatchTuning.Of(data);
            var sim = NewGame.Create(1, data, out _);
            sim.Step(2);
            var pilots = sim.World.Find<Pilot>();
            int last = 0, outward = 0, inward = 0, inUse = 0;
            var mode = new Dictionary<int, byte>();
            for (int i = 0; i < 30 * 600; i++)
            {
                sim.Step();
                var now = InIt(sim, h);
                Assert.That(now, Has.Count.LessThanOrEqualTo(1), "tick " + sim.Tick);
                for (int id = 1; id < sim.World.NextId; id++)
                {
                    if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic) continue;
                    var p = pilots.Get(id);
                    var was = mode.TryGetValue(id, out var m) ? m : p.Mode;
                    mode[id] = p.Mode;
                    if (was == Pilot.Docked && p.Mode == Pilot.Leaving) Assert.That(Pilots.Ride(h, p), Is.LessThan(0.1f), "it starts under the closed field");
                    if (was == Pilot.Arriving && p.Mode == Pilot.Docked) Assert.That(last, Is.EqualTo(id), "it was in the opening until the field had closed");
                }
                if (now.Count == 0) { last = 0; continue; }
                inUse++;
                var it = pilots.Get(now[0]);
                var away = (sim.World.Bodies.Get(now[0]).Pos - Earth).Length;
                if (now[0] != last) { if (it.Mode == Pilot.Leaving) outward++; else inward++; }
                last = now[0];
                if (Pilots.Ride(h, it) < h.Ride - 0.05f) Assert.That(away, Is.LessThanOrEqualTo(it.Mode == Pilot.Leaving ? 1e-3f : h.Over + 0.5f), "over the opening while it climbs or sinks");
            }
            TestContext.Out.WriteLine($"{outward} out, {inward} in, in use {inUse / 180.0:0} % of ten minutes");
            Assert.That(outward, Is.GreaterThan(20), "the station stays busy");
            Assert.That(inward, Is.GreaterThan(20));
        }

        [Test]
        public void ANewShipOfThePlayersHasTheOpeningToItselfUntilItLeaves()
        {
            var data = AppSimTests.RepoData();
            var h = HatchTuning.Of(data);
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(30 * 60);
            sim.World.Bodies.Set(player, Body.At(Earth));
            sim.World.Ships.Get(player).Class = "mili";
            sim.Step(Simulation.Ticks(h.Use) + 2);   // whoever was in it is through
            for (int i = 0; i < 30 * (h.Keep - h.Use - 1); i++) { sim.Step(); Assert.That(InIt(sim, h), Is.Empty, "tick " + sim.Tick); }
            var used = 0;
            for (int i = 0; i < 30 * 20; i++) { sim.Step(); used += InIt(sim, h).Count; }
            Assert.That(used, Is.GreaterThan(0), "then the traffic goes on");
            sim.World.Ships.Get(player).Class = "nano";
            sim.Step(Simulation.Ticks(h.Use) + 2);
            sim.World.Bodies.Set(player, Body.At(new Vec2(0, 0)));
            used = 0;
            for (int i = 0; i < 30 * 20; i++) { sim.Step(); used += InIt(sim, h).Count; }
            Assert.That(used, Is.GreaterThan(0), "or when it has left");
        }

        [Test]
        public void AStationWithoutAnOpeningWorksAsBefore()
        {
            var data = AppSimTests.RepoData();
            var h = HatchTuning.Of(data);
            Assert.That(h.Has("station_hoop"), Is.True);
            Assert.That(h.Has("station_sunflower"), Is.False);
            var sim = NewGame.Create(1, data, out _, new SaveData { System = "narrows" }, 0);
            sim.Step(2);
            var pilots = sim.World.Find<Pilot>();
            var left = 0;
            var mode = new Dictionary<int, byte>();
            for (int i = 0; i < 30 * 120; i++)
            {
                sim.Step();
                for (int id = 1; id < sim.World.NextId; id++)
                {
                    if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic) continue;
                    var p = pilots.Get(id);
                    if (mode.TryGetValue(id, out var was) && was == Pilot.Docked && p.Mode == Pilot.Leaving) { left++; Assert.That(p.Wait, Is.LessThanOrEqualTo(0), "it flies at once"); }
                    mode[id] = p.Mode;
                    if (p.Mode == Pilot.Arriving) Assert.That(p.Wait, Is.LessThanOrEqualTo(0));
                }
            }
            Assert.That(left, Is.GreaterThan(0));
        }
    }
}
