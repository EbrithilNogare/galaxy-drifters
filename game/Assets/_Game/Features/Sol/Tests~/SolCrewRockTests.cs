using System;
using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>Every crew of Sol has rocks to mine at its home (data/orefield.json → sites, docs/design/02-resources.md → The ore field).</summary>
    public class SolCrewRockTests
    {
        const int Wanted = 3, TenMinutes = 600 * Simulation.TickRate;

        static DataSet Data() => AppSimTests.RepoData();

        static StarSystem Sol() => SolFeature.Home(Data());

        static Home[] CrewHomes() => Sol().Homes.Where(h => Sol().Cast.Any(c => c.Kind == CastKind.Crew && c.HomeId == h.Id)).ToArray();

        static Simulation Game(out int player, ulong seed = 1, DataSet data = null)
        {
            var sim = NewGame.Create(seed, data ?? Data(), out player);
            sim.Step(2);
            return sim;
        }

        static List<(int Id, Vec2 At)> Rocks(Simulation sim)
        {
            var list = new List<(int, Vec2)>();
            for (int id = 1; id < sim.World.NextId; id++)   // a new game has no wrecks: what can be picked up is a rock
                if (sim.World.Alive(id) && sim.World.Pickups.Has(id) && sim.World.Pickups.Get(id).Taken == 0 && !sim.World.Ships.Has(id)) list.Add((id, sim.World.Bodies.Get(id).Pos));
            return list;
        }

        /// <summary>The crew homes with fewer than <see cref="Wanted"/> rocks in reach, as "home: n".</summary>
        static List<string> Lacking(Simulation sim)
        {
            var rocks = Rocks(sim);
            return CrewHomes().Select(h => (h.Id, n: rocks.Count(r => h.Holds(r.At)))).Where(x => x.n < Wanted).Select(x => $"{x.Id}: {x.n}").ToList();
        }

        [Test]
        public void EveryCrewHomeHasRocksInReachInANewGame()
        {
            for (ulong seed = 1; seed <= 20; seed++) Assert.That(Lacking(Game(out _, seed)), Is.Empty, $"seed {seed}");
        }

        [Test]
        public void EveryCrewHomeHasRocksAgainAfterRocksComeBackAndTheCountStays()
        {
            var sim = Game(out _);
            var count = Rocks(sim).Count;
            for (int round = 0; round < 6; round++)
            {
                foreach (var (id, _) in Rocks(sim)) sim.World.Pickups.Get(id).Taken = sim.Tick;
                sim.Step(25 * Simulation.TickRate);
                Assert.That(Rocks(sim).Count, Is.EqualTo(count), $"round {round}");
                Assert.That(Lacking(sim), Is.Empty, $"round {round}");
            }
        }

        [Test]
        public void AHomeWithNoRocksIsReported()
        {
            var sim = Game(out _);
            var north = CrewHomes().Single(h => h.Id == "outer-north");
            foreach (var (id, at) in Rocks(sim))
                if (north.Holds(at)) sim.World.Pickups.Get(id).Taken = sim.Tick;
            Assert.That(Lacking(sim), Is.EqualTo(new[] { "outer-north: 0" }));
        }

        [Test]
        public void EveryCrewMinesWithinTenMinutesWhenThePlayerIsNear()
        {
            var visits = new List<string>();
            var idle = new List<string>();
            var homes = Sol().Homes;
            foreach (var home in CrewHomes())
            {
                var sim = Game(out var player);
                sim.World.Bodies.Get(player) = Body.At(home.At);
                var tuning = Data().Get(PilotTuning.Topic()).Single(e => e.Id == PilotTuning.Default);
                var pilots = sim.World.Find<Pilot>();
                var index = Array.IndexOf(homes.Select(h => h.Id).ToArray(), home.Id);
                var rest = new Dictionary<int, int>();
                var count = new Dictionary<int, int>();
                for (int id = 1; id < sim.World.NextId; id++)
                    if (pilots.Has(id) && pilots.Get(id).Kind == CastKind.Crew && pilots.Get(id).Home == index) { rest[id] = pilots.Get(id).Wait; count[id] = 0; }
                var rocks = Rocks(sim).Where(r => home.Holds(r.At)).ToList();
                for (int tick = 0; tick < TenMinutes; tick++)
                {
                    sim.Step();
                    foreach (var id in count.Keys.ToArray())
                    {
                        var wait = pilots.Get(id).Wait;
                        if (rest[id] == 0 && wait > 0)
                        {
                            var at = sim.World.Bodies.Get(id).Pos;
                            if (rocks.Any(r => (r.At - at).Length <= sim.World.Pickups.Get(r.Id).Radius + tuning.MineGap + 3f)) count[id]++;
                        }
                        rest[id] = wait;
                    }
                }
                var line = $"{home.Id}: {Rocks(sim).Count(r => home.Holds(r.At))} rocks in reach, mined {string.Join(" and ", count.Values)} times";
                visits.Add(line);
                if (count.Count == 0 || count.Values.Any(n => n == 0)) idle.Add(line);
            }
            TestContext.Progress.WriteLine(string.Join("\n", visits));
            Assert.That(idle, Is.Empty, string.Join("\n", visits));
        }
    }
}
