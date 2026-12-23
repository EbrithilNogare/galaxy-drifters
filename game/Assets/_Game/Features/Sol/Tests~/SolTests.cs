using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>Sol: its data (data/systems.json, data/pilotflight.json), the station and the Earth pilots in a new game.</summary>
    public class SolTests
    {
        static StarSystem Sol(DataSet data) => SolFeature.Home(data);

        /// <summary>A new game one tick in: Sol's station and pilots are made in the first tick.</summary>
        static Simulation Game(ulong seed = 1)
        {
            var sim = NewGame.Create(seed, AppSimTests.RepoData(), out _);
            sim.Step();
            return sim;
        }

        static List<int> Pilots(Simulation sim)
        {
            var store = sim.World.Find<Pilot>();
            var ids = new List<int>();
            for (int id = 1; id < sim.World.NextId; id++) if (store.Has(id)) ids.Add(id);
            return ids;
        }

        // --- the data

        [Test]
        public void SolIsEarthStationAtTrueSizeEarthAndTheSunBehindAndAFewPilots()
        {
            var sol = Sol(AppSimTests.RepoData());
            Assert.That(sol.Stations, Has.Length.EqualTo(1));
            Assert.That((sol.Stations[0].Model, sol.Stations[0].Cells, sol.Stations[0].Body), Is.EqualTo(("station_hoop", 105f, "Earth")), "data/systems.json: Earth Station is 105 cells across (user, 2026-12-12; it was 150)");
            Assert.That(sol.Bodies.Length, Is.EqualTo(7));
            Assert.That(Array.Find(sol.Bodies, b => b.Name == "Earth").Station, Is.EqualTo("disc"), "the design's list: Earth has the disc station");
            Assert.That(Array.Find(sol.Backdrop, b => b.Id == "earth").Model, Is.EqualTo("planet_terran"));
            Assert.That(Array.Find(sol.Backdrop, b => b.Id == "sun").Sun, Is.EqualTo("white-hot"), "the sun is drawn by its look, not a model");
            Assert.That(sol.Cast.Length, Is.InRange(13, CastMember.Most));
            Assert.That(Array.ConvertAll(sol.Cast, c => c.Class), Is.All.AnyOf("micro", "mili", "maxf", "midt"), "the Nano is the player's: pilots fly the other human ships; midt is the Mining Operation's crew (data/foes.json)");
            Assert.That(Array.FindAll(sol.Cast, c => c.Kind == CastKind.Crew), Is.All.Matches<CastMember>(c => c.Class == (c.HomeId == "mars-belt" ? "mili" : "midt")), "a crew is an enemy of data/foes.json: the Mining crew, and one lone Wakeful near Mars");
        }

        [Test]
        public void TheStationIsBesideTheStart()
        {
            var sol = Sol(AppSimTests.RepoData());
            var edge = (sol.Stations[0].At - sol.Start).Length - sol.Stations[0].Cells / 2;
            Assert.That(edge, Is.InRange(-sol.Stations[0].Cells / 2, 40f), "the player starts over or just beside the station, not a screen away");
        }

        [TestCase("\"depth\": 160", "\"depth\": 4", "depth")]
        [TestCase("\"depth\": 160", "\"depth\": 5000", "depth")]
        [TestCase("\"size\": 16", "\"size\": 0", "size")]
        [TestCase("\"cells\": 105", "\"cells\": 3", "cells")]
        [TestCase("\"y\": 5,    \"radius\": 55", "\"y\": 5,    \"radius\": 2", "radius")]
        [TestCase("\"y\": 5,    \"radius\": 55", "\"y\": 5,    \"radius\": 9000", "radius")]
        [TestCase("\"class\": \"maxf\",  \"kind\": \"pilot\"", "\"class\": \"cruiser\",  \"kind\": \"pilot\"", "cruiser")]
        [TestCase("\"kind\": \"pilot\",   \"home\": \"inner\"", "\"kind\": \"boss\",   \"home\": \"inner\"", "kind")]
        [TestCase("\"kind\": \"pilot\",   \"home\": \"inner\"", "\"kind\": \"pilot\",   \"home\": \"nowhere\"", "nowhere")]
        [TestCase("\"kind\": \"traffic\", \"home\": \"Earth Station\"", "\"kind\": \"traffic\", \"home\": \"inner\"", "station")]
        [TestCase("{ \"id\": \"belt-east\"", "{ \"id\": \"inner\"", "twice")]
        [TestCase("\"layer\": \"planets\"", "\"layer\": \"fog\"", "fog")]
        [TestCase("\"body\": \"Earth\", \"model\": \"station_hoop\"", "\"body\": \"Pluto\", \"model\": \"station_hoop\"", "Pluto")]
        [TestCase("\"x\": 89, \"y\": 6", "\"x\": 0, \"y\": 1e9", "y")]
        public void TheSystemsDataRefusesWhatIsOutOfRangeOrPointsNowhere(string from, string to, string saysSo)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["systems"], Does.Contain(from), "the test's text is in data/systems.json");
            files["systems"] = files["systems"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(saysSo));
        }

        [Test]
        public void ANewGameNeedsTheStartSystem()
        {
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Replace("\"id\": \"sol\"", "\"id\": \"terra\"");
            var data = DataSet.Load(files, FeatureList.Topics());
            Assert.That(() => NewGame.Create(1, data, out _), Throws.TypeOf<DataException>().With.Message.Contains("sol"));
        }

        [Test]
        public void ASecondStationOfTheSameNameOrOnTopOfTheFirstIsRefused()
        {
            var files = AppSimTests.RepoFiles();
            var one = "{ \"name\": \"Earth Station\", \"body\": \"Earth\", \"model\": \"station_hoop\", \"x\": 89, \"y\": 6, \"cells\": 105 }";
            Assert.That(files["systems"], Does.Contain(one));
            var same = new System.Collections.Generic.Dictionary<string, string>(files) { ["systems"] = files["systems"].Replace(one, one + ", " + one.Replace("\"x\": 89", "\"x\": 489")) };
            Assert.That(DataSet.Check(same, FeatureList.Topics()), Has.Some.Contains("twice"));
            var near = new System.Collections.Generic.Dictionary<string, string>(files) { ["systems"] = files["systems"].Replace(one, one + ", " + one.Replace("Earth Station", "Moon Dock").Replace("\"x\": 89", "\"x\": 100")) };
            Assert.That(DataSet.Check(near, FeatureList.Topics()), Has.Some.Contains("overlap"));
            var apart = new System.Collections.Generic.Dictionary<string, string>(files) { ["systems"] = files["systems"].Replace(one, one + ", " + one.Replace("Earth Station", "Moon Dock").Replace("\"x\": 89", "\"x\": 489")) };
            Assert.That(DataSet.Check(apart, FeatureList.Topics()), Has.None.Contains("stations"), "two stations apart are allowed");
        }

        [TestCase("\"pace\": 0.45", "\"pace\": 0", "pace")]
        [TestCase("\"pace\": 0.45", "\"pace\": 1.5", "pace")]
        [TestCase("\"steer\": 1.4", "\"steer\": 40", "steer")]
        [TestCase("\"waitMin\": 2", "\"waitMin\": 20", "waitMax")]
        [TestCase("\"legMax\": 60", "\"legMax\": 0", "legMax")]
        [TestCase("\"arrive\": 8", "\"arrive\": 0", "arrive")]
        public void ThePilotFlightDataRefusesWhatIsOutOfRange(string from, string to, string saysSo)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["pilotflight"], Does.Contain(from));
            files["pilotflight"] = files["pilotflight"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(saysSo));
        }

        // --- a new game

        [Test]
        public void ANewGameHasThePlayerFirstThenTheStationThenThePilots()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player);
            var sol = Sol(AppSimTests.RepoData());
            Assert.That(player, Is.EqualTo(1), "scenarios send the player's commands to entity 1");
            Assert.That(sim.World.NextId, Is.EqualTo(2), "before the first tick only the player exists");
            sim.Step();
            Assert.That(sim.World.Bodies.Get(1).Pos, Is.EqualTo(sol.Start));
            var station = sim.World.Find<Station>();
            Assert.That(station.Has(2) && !station.Has(1), Is.True);
            Assert.That(station.Get(2).Model, Is.EqualTo("station_hoop"));
            Assert.That(sim.World.Bodies.Get(2).Pos, Is.EqualTo(sol.Stations[0].At));
            var first = Array.FindAll(sol.Cast, c => c.Kind != CastKind.Traffic && sol.HomeNamed(c.HomeId).Holds(sol.Start));
            Assert.That(Pilots(sim), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }), "the members whose home holds the start come in the first tick");
            Assert.That(Pilots(sim).ConvertAll(id => sim.World.Find<Pilot>().Get(id).Class), Is.EqualTo(Array.ConvertAll(first, c => c.Class)));
            Assert.That(sim.World.Ships.Has(3), Is.False, "pilots are not Flight's ships: Flight would drag them");
        }

        [Test]
        public void ABareGameHasOnlyThePlayerEvenAfterTicks()
        {
            var sim = NewGame.Bare(1, AppSimTests.RepoData(), out _);
            sim.Step(60);
            Assert.That(sim.World.NextId, Is.EqualTo(2));
        }

        [Test]
        public void WhatIsMadeBeforeTheFirstTickKeepsItsNumber()
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out _);
            var first = sim.World.Create();   // what a scenario starts with
            var second = sim.World.Create();
            sim.World.Bodies.Set(first, Body.At(Vec2.Zero)); sim.World.Bodies.Set(second, Body.At(Vec2.Zero));
            sim.Step();
            Assert.That((first, second), Is.EqualTo((2, 3)), "removing Sol must not renumber anything");
            Assert.That(sim.World.Find<Station>().Has(4), Is.True, "the station comes after them");
        }

        [Test]
        public void ANewGameTellsCoreWhichZoneThePlayerIsIn()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            Assert.That(sim.World.Find<Place>().Get(player).Zone, Is.EqualTo(Sol(data).Zone), "the zone of the system the player starts in");
            Assert.That(NewGame.Bare(1, data, out var bare).World.Find<Place>().Has(bare), Is.False, "a bare world has none: whoever reads it takes the safe zone");
        }

        [Test]
        public void TheCoreRunsWithoutSol()
        {
            var sim = new Simulation(1, new Motion());
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(Vec2.Zero, new Vec2(1, 0)));
            sim.Step(30);
            Assert.That(sim.World.Bodies.Get(id).Pos.X, Is.EqualTo(1f).Within(0.01f));
            Assert.That(sim.World.Find<Pilot>(), Is.Null);
        }

        // --- the pilots fly

        [Test]
        public void TheSameSeedGivesTheSamePilotsAndAnotherSeedGivesOthers()
        {
            ulong Run(ulong seed) { var sim = Game(seed); sim.Step(30 * 90); return sim.Hash(); }
            Assert.That(Run(4), Is.EqualTo(Run(4)));
            Assert.That(Run(4), Is.Not.EqualTo(Run(5)));
        }

        [Test]
        public void PilotsStayInTheAreaAndNeverStop()
        {
            var data = AppSimTests.RepoData();
            var sol = Sol(data);
            var sim = NewGame.Create(2, data, out _);
            sim.Step();
            var ids = Pilots(sim);
            var store = sim.World.Find<Pilot>();
            var home = sol.Homes[store.Get(ids[0]).Home];   // the first tick's members share the home round the start
            var centre = home.At;
            var tuning = data.Get(PilotTuning.Topic())[0];
            int longest = (int)((tuning.WaitMax + tuning.LegMax) * Simulation.TickRate) + 60;   // rest, then one flight at the most, before a new point
            var still = new int[ids.Count];
            var visited = new List<HashSet<Vec2>>();
            foreach (var _ in ids) visited.Add(new HashSet<Vec2>());
            var travelled = new float[ids.Count];
            float worst = 0;
            for (int t = 0; t < 30 * 600; t++)   // ten minutes
            {
                sim.Step();
                for (int i = 0; i < ids.Count; i++)
                {
                    ref var b = ref sim.World.Bodies.Get(ids[i]);
                    worst = Math.Max(worst, (b.Pos - centre).Length);
                    travelled[i] += (b.Pos - b.Prev).Length;
                    visited[i].Add(store.Get(ids[i]).Target);
                    still[i] = b.Vel.Length < 0.05f ? still[i] + 1 : 0;
                    Assert.That(still[i], Is.LessThan(longest), $"pilot {ids[i]} stood still for {still[i] / 30f} s");
                }
            }
            Assert.That(worst, Is.LessThan(home.Radius + 12), "pilots stay round their home (a little overshoot at most; a crew mines a rock at its edge)");
            for (int i = 0; i < ids.Count; i++)
            {
                Assert.That(visited[i].Count, Is.GreaterThan(10), $"pilot {ids[i]} kept finding new points");
                Assert.That(travelled[i], Is.GreaterThan(300f), $"pilot {ids[i]} flew {travelled[i]} cells in 10 minutes");
            }
        }

        [Test]
        public void EveryPilotFliesAtMostItsClassesPace()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(3, data, out _);
            sim.Step(2);
            var pace = data.Get(PilotTuning.Topic())[0].Pace;
            var store = sim.World.Find<Pilot>();
            var top = new Dictionary<int, float>();
            var speeds = new ShipSpeeds(data);
            foreach (var id in Pilots(sim)) if (store.Get(id).Kind != CastKind.Traffic && store.Get(id).Kind != CastKind.Traveller) top[id] = speeds.Cells(store.Get(id).Class) * pace;   // near and far, the whole cast but the traffic and the travellers (they fly at tripPace)
            for (int t = 0; t < 30 * 120; t++)
            {
                sim.Step();
                foreach (var pair in top) Assert.That(sim.World.Bodies.Get(pair.Key).Vel.Length, Is.LessThanOrEqualTo(pair.Value * 1.001f), $"pilot {pair.Key}");
            }
        }

        [Test]
        public void ThePlayersFlightIsNotDisturbedByTheScenery()
        {
            var sim = Game();
            sim.Send(new Command(Commands.MoveTo, 1, new Vec2(10, 0)));
            sim.Step(240);
            Assert.That((sim.World.Bodies.Get(1).Pos - new Vec2(10, 0)).Length, Is.LessThan(0.5f));
            Assert.That(sim.World.Bodies.Get(2).Pos, Is.EqualTo(Sol(AppSimTests.RepoData()).Stations[0].At), "the station stays where it is");
        }

        [NonParallelizable] [Test]
        public void AFlyingGameIsStillATickThatAllocatesNothing()
        {
            var sim = Game();
            sim.Step(60);
            var before = GC.GetAllocatedBytesForCurrentThread();
            sim.Step(300);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(2048), "bytes allocated by 300 ticks");
        }
    }
}
