using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Lone enemies and foes with their own id (decisions 2026-12-19: foes have their own id apart from the ship class; the Narrows has three seeded raiders): a system's encounters put enemies alone at spots the game's seed picks,
    /// the kiter holds its distance and stays catchable, and Badlands works with them (the made-up system is added in memory, never to data/). Cross-feature (Sol places them, Combat fights them), so here.</summary>
    public partial class LoneEnemiesTests
    {
        const string Narrows = "narrows";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Game(DataSet data, ulong seed, out int player, int ticks = 5)
        {
            var sim = NewGame.Create(seed, data, out player, new SaveData { System = Narrows, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static Pilots PilotsOf(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is Pilots p) return p;
            return null;
        }

        static List<int> Enemies(Simulation sim, string foe) =>
            Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == foe && !sim.World.Npcs.Get(id).Friendly).ToList();

        static Fighter F(Simulation sim, int id) => sim.World.Find<Fighter>().Get(id);

        [Test]
        public void TheSpotsLieInsideTheCircleAwayFromTheStartTheStationsCalmAndEachOtherAndDifferBetweenSeeds()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Narrows);
            var t = data.Get(PilotTuning.Topic()).Single();
            var radius = Chart.Radius(data, system);
            var sets = new List<Vec2[]>();
            foreach (ulong seed in new ulong[] { 1, 2, 7 })
            {
                var spots = PilotsOf(Game(data, seed, out _)).LoneSpots();
                sets.Add(spots);
                Assert.That(spots.Select(s => (Vec2?)s), Is.EqualTo(PilotsOf(Game(data, seed, out _)).LoneSpotsFor(seed, out _)), "the game stands where the picker says");
                TestContext.Out.WriteLine($"SPOTS seed {seed}: " + string.Join("  ", spots.Select((s, k) => $"({s.X:0.0}, {s.Y:0.0})")));
                Assert.That(spots, Has.Length.EqualTo(3));
                for (int i = 0; i < spots.Length; i++)
                {
                    Assert.That((spots[i] - system.Middle).Length, Is.LessThanOrEqualTo(radius - t.LoneHome), "the home lies inside the circle");
                    Assert.That((spots[i] - system.Start).Length, Is.GreaterThanOrEqualTo(t.LoneStart), "away from the start");
                    foreach (var st in system.Stations) Assert.That((spots[i] - st.At).Length, Is.GreaterThanOrEqualTo(st.Cells / 2f + t.LoneStation), "away from the station's calm and sensors");
                    for (int j = 0; j < i; j++) Assert.That((spots[i] - spots[j]).Length, Is.GreaterThanOrEqualTo(t.LoneApart), "alone");
                }
            }
            Assert.That(sets[0], Is.Not.EqualTo(sets[1]), "another game, other spots");
            Assert.That(sets[1], Is.Not.EqualTo(sets[2]));
            Assert.That(PilotsOf(Game(data, 1, out _, 400)).LoneSpots(), Is.EqualTo(sets[0]), "the same game, the same spots, all game long");
        }

        [Test]
        public void EachLoneEnemyIsAFoeOfItsOwnAtItsSpotAndTheDenHoldsAKiterToo()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Narrows);
            var t = data.Get(PilotTuning.Topic()).Single();
            var sim = Game(data, 3, out var player);
            Away(sim, data, player);
            var spots = PilotsOf(sim).LoneSpots();
            var roster = sim.World.Find<Roster>();
            var ships = roster.Get(Enumerable.Range(1, sim.World.NextId - 1).Single(roster.Has)).Ship;
            Assert.That(ships, Has.Length.EqualTo(system.Cast.Length + 3));
            var lone = ships.Skip(system.Cast.Length).ToArray();
            Assert.That(lone.Select(id => sim.World.Npcs.Get(id).FoeId), Is.EqualTo(new[] { "kiter", "kiter", "bigs" }));
            Assert.That(lone.Select(id => sim.World.Npcs.Get(id).Class), Is.EqualTo(new[] { "mili", "mili", "bigs" }), "a kiter flies a Mili");
            for (int k = 0; k < 3; k++) Assert.That((sim.World.Bodies.Get(lone[k]).Pos - spots[k]).Length, Is.LessThanOrEqualTo(t.LoneHome + 25f), "a small home round its spot (it may have flown a little in it)");
            var den = ships[System.Array.FindIndex(system.Cast, c => c.HomeId == "raider-den")];
            Assert.That(sim.World.Npcs.Get(den).Class, Is.EqualTo("mili"));
            var fighters = sim.World.Find<Fighter>();
            Assert.That(lone.Select(id => fighters.Get(id).HpMax), Is.EqualTo(new[] { 300f, 300f, 800f }), "the hull is its class's");
            Assert.That(lone.Select(id => fighters.Get(id).ShieldMax), Is.EqualTo(new[] { 20f, 20f, 200f }), "the shield is its foe's");
            Assert.That(fighters.Get(den).Keep, Is.GreaterThan(fighters.Get(lone[2]).Keep), "a kiter keeps more of its reach than the hunter");
            foreach (var id in lone) Assert.That(sim.World.Npcs.Get(id).Friendly, Is.False);
        }

        [Test]
        public void TheSpotsNeverTouchTheSimsRandomSoTheNarrowsWithoutEncountersDrawsTheSameNumbers()
        {
            var with = Game(Repo(), 5, out _, 600);
            var files = AppSimTests.RepoFiles();
            var text = files["systems"];
            var from = text.IndexOf("\"encounters\"");
            Assert.That(from, Is.GreaterThan(0));
            files["systems"] = text.Substring(0, from) + text.Substring(text.IndexOf("],", from) + 2);
            var without = Game(DataSet.Load(files, FeatureList.Topics()), 5, out _, 600);
            Assert.That(PilotsOf(without).LoneSpots(), Is.Empty);
            Assert.That(with.Rng.State, Is.EqualTo(without.Rng.State), "no draw from the Sim's random");
        }

        [Test]
        public void TooManyToPlaceAndAnUnknownFoeAreRefusedWithAClearMessage()
        {
            var files = AppSimTests.RepoFiles();
            files["pilotflight"] = files["pilotflight"].Replace("\"loneApart\": 150", "\"loneApart\": 1500");
            var crowded = DataSet.Load(files, FeatureList.Topics());
            var tooMany = Assert.Throws<DataException>(() => NewGame.Create(1, crowded, out _, new SaveData { System = Narrows }, 0));
            Assert.That(tooMany.Message, Does.Contain("too many to place"));

            files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Replace("{ \"class\": \"bigs\", \"count\": 1 }", "{ \"class\": \"bigs\", \"foe\": \"ghost\", \"count\": 1 }");
            var unknown = Assert.Throws<DataException>(() => NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _));
            Assert.That(unknown.Message, Does.Contain("\"ghost\", which is not in foes.json"));

            files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Replace("{ \"class\": \"bigs\", \"count\": 1 }", "{ \"class\": \"mili\", \"foe\": \"bigs\", \"count\": 1 }");
            var wrong = Assert.Throws<DataException>(() => NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _));
            Assert.That(wrong.Message, Does.Contain("flies the class \"bigs\", but its entry says the class \"mili\""));
        }

        [Test]
        public void TheRepoDataPassesTheChecksOfTwoFeaturesAndTheWakefulWearRedOnTheirOwnClassModels()
        {
            var data = Repo();
            Assert.That(CastChecks.Problems(data), Is.Empty);
            Assert.That(Crew.Of(data, "mili", CastKind.Crew).Color, Is.EqualTo("#5c2f2a"), "the Wakeful wear their red, not a player's paint");
            Assert.That(Crew.ModelOf(data, "mili", CastKind.Crew), Is.EqualTo("mili"));
            Assert.That(Crew.ModelOf(data, "bigs", CastKind.Crew), Is.EqualTo("bigs"));
            Assert.That(Crew.ModelOf(data, "maxf", CastKind.Crew), Is.EqualTo("maxf"));
            Assert.That(Crew.ModelOf(data, "mili", CastKind.Pilot), Is.EqualTo("crew_hauler"), "a friendly pilot flies as before");
            Assert.That(Crew.ModelOf(data, "maxf", CastKind.Traffic), Is.EqualTo("crew_patrol"));
            Assert.That(Crew.Of(data, "midt", CastKind.Crew).Model, Is.EqualTo("crew_miner"), "the Mining crew keeps its look");
            Assert.That(Crew.ModelOf(data, "midt", CastKind.Crew), Is.EqualTo("crew_miner"));
        }

        /// <summary>A save has no fitting: the Nano gets its thruster, so that it flies.</summary>
        static void Engine(Simulation sim, DataSet data, int player)
        {
            var shape = data.Get(Ships.Topic()).First(c => c.Id == "nano").Shape;
            Locker.Of(sim.World, player).Items.Add("thruster", 1, shape.Engines);
            for (var e = 0; e < shape.Engines; e++) sim.Send(new Command("fit.place:thruster:1", player, new Vec2(shape.Inner + e, 0)));
            sim.Step(2);
        }

        /// <summary>Flies the player toward the kiter (the pointer held on it) for that many ticks, keeping the ship alive; returns the distances once a second.</summary>
        static List<float> Charge(Simulation sim, int player, int kiter, int seconds, out float widest)
        {
            var seen = new List<float>();
            widest = 0f;
            var middle = StarSystem.Find(Repo(), Narrows).Middle;
            for (int i = 0; i < seconds * Simulation.TickRate && sim.World.Alive(kiter); i++)
            {
                if (i % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(kiter).Pos));
                if (i % 30 == 0) sim.Send(new Command(Combat.Heal, player));
                sim.Step();
                if (sim.World.Alive(kiter)) widest = System.Math.Max(widest, (sim.World.Bodies.Get(kiter).Pos - middle).Length);
                if (i % 30 == 29 && sim.World.Alive(kiter)) seen.Add((sim.World.Bodies.Get(player).Pos - sim.World.Bodies.Get(kiter).Pos).Length);
            }
            return seen;
        }

        [Test]
        public void AKiterHoldsAboutNineteenTwentiethsOfItsReachBacksOffWhenYouComeCloserStillFiresAndYouCanCatchIt()
        {
            var data = Repo();
            var reach = CombatTuning.Of(data).LaserRange / Ships.PixelsPerCell;
            var sim = Game(data, 1, out var player, 60);
            Engine(sim, data, player);
            var kiter = Enemies(sim, "kiter").First();
            var keep = F(sim, kiter).Keep;
            Assert.That(keep, Is.EqualTo(0.95f * reach).Within(1e-3), "it holds 0.95 of its reach (foes.json keep)");
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(kiter).Pos + new Vec2(21f, 0f));
            sim.Send(new Command(Combat.Focus, kiter));
            sim.Send(new Command(Combat.Fire, kiter));
            for (int i = 0; i < 6 * Simulation.TickRate; i++) { sim.Step(); if (i % 30 == 0) sim.Send(new Command(Combat.Heal, player)); }
            Assert.That(F(sim, kiter).Angry, Is.True, "shot at: it fights back (Frontier)");
            var apart = (sim.World.Bodies.Get(player).Pos - sim.World.Bodies.Get(kiter).Pos).Length;
            Assert.That(apart, Is.InRange(keep * 0.9f, keep * 1.05f), $"it backed off from 21 cells to about {keep:0.0} ({apart:0.0})");
            Assert.That(F(sim, player).Hits, Is.GreaterThan(0), "and it fires from there");

            var distances = Charge(sim, player, kiter, 12, out _);
            Assert.That(distances.Count, Is.GreaterThan(2), "it survives a few seconds of the charge");
            Assert.That(distances[distances.Count - 1], Is.LessThan(distances[0] - 3f), $"flying straight at it closes in ({string.Join(", ", distances.Select(d => d.ToString("0.0")))})");
            Assert.That(distances[distances.Count - 1], Is.LessThan(keep * 0.75f), "up close");
        }

        [Test]
        public void ACorneredKiterAtTheRimStaysInsideTheSystemsCircleAndIsCaught()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Narrows);
            var radius = Chart.Radius(data, system);
            var sim = Game(data, 1, out var player, 60);
            Engine(sim, data, player);
            var kiter = Enemies(sim, "kiter").First();
            var inward = new Vec2(0f, 1f);
            var rim = system.Middle + new Vec2(0f, -1f) * (radius - 4f);   // the south rim, the player north of it: backing off means leaving the circle
            sim.World.Bodies.Get(kiter) = Body.At(rim);
            sim.World.Bodies.Get(player) = Body.At(rim + inward * 12f);
            sim.Step(2);
            sim.Send(new Command(Combat.Focus, kiter));
            sim.Send(new Command(Combat.Fire, kiter));
            var distances = Charge(sim, player, kiter, 10, out var widest);
            Assert.That(widest, Is.LessThanOrEqualTo(radius + 0.5f), "it never leaves the circle (a tick's motion past the rim at most)");
            Assert.That(widest, Is.GreaterThan(radius - 10f), "it was at the rim");
            Assert.That(distances.Count == 0 || distances.Last() < 12f, "caught at the rim, or already dead");
        }

        [Test]
        public void TheSpeedTableOfWhoOutRunsAKiterBackingOff()
        {
            var data = Repo();
            var t = data.Get(PilotTuning.Topic()).Single();
            var speeds = new ShipSpeeds(data);
            var backing = speeds.Cells("mili") * t.Chase * t.BackOff;   // Pilots.Chase: the kiter backs off at backOff of its chase speed (chase of its top)
            var slower = new List<string>();
            foreach (var c in data.Get(Ships.Topic()))
            {
                TestContext.Out.WriteLine($"SPEED {c.Id,-5} {speeds.Cells(c.Id),5:0.0} cells/s  kiter backs at {backing:0.0}  {(speeds.Cells(c.Id) > backing ? "catches it" : "CANNOT")}");
                if (speeds.Cells(c.Id) <= backing) slower.Add(c.Id);
            }
            Assert.That(slower, Is.Empty, "every class of data/ships.json with a standard engine in every slot out-runs the kiter's backing speed");
        }

        // ---- Badlands

        const string Entry = @"{
            ""id"": ""badtest"", ""name"": ""Badtest"", ""star"": ""red"", ""zone"": ""badlands"",
            ""bodies"": [ { ""name"": ""Ash b"", ""type"": ""rocky"", ""au"": 1.0, ""station"": ""disc"" } ],
            ""startX"": 0, ""startY"": 0, ""starX"": 0, ""starY"": 0, ""crossSeconds"": 600, ""orbitsTo"": 0.9,
            ""stations"": [ { ""name"": ""Ash Dock"", ""body"": ""Ash b"", ""model"": ""station_disc"", ""x"": -300, ""y"": 0, ""cells"": 30 } ],
            ""backdrop"": [ { ""id"": ""ash-b"", ""body"": ""Ash b"", ""model"": ""planet_rocky"", ""layer"": ""planets"", ""x"": 20, ""y"": 60, ""depth"": 150, ""size"": 8, ""tint"": ""#b0602c"", ""mute"": 0.3 } ],
            ""homes"": [ { ""id"": ""pit"", ""x"": 200, ""y"": 0, ""radius"": 40 } ],
            ""cast"": [ ],
            ""encounters"": [ { ""class"": ""mili"", ""foe"": ""kiter"", ""count"": 2 }, { ""class"": ""bigs"", ""count"": 1 } ],
            ""trafficFrom"": 400
        }";

        const string Field = @"{ ""id"": ""badtest"", ""system"": ""badtest"", ""size"": 1, ""rimGap"": 30, ""count"": 20, ""beltRadius"": 300, ""beltShare"": 0.8, ""ores"": [""copper""], ""weights"": [1], ""richMin"": 1.0, ""richMax"": 1.5, ""respawnSeconds"": 20, ""clearStation"": 8, ""clearShip"": 14, ""rockGap"": 9 }";

        static DataSet Badlands()
        {
            var files = AppSimTests.RepoFiles();
            files["systems"] = Append(files["systems"], Entry);
            files["orefield"] = Append(files["orefield"], Field);
            return DataSet.Load(files, FeatureList.Topics());
        }

        static string Append(string array, string entry)
        {
            var end = array.LastIndexOf(']');
            return array.Substring(0, end).TrimEnd() + ",\n" + entry + "\n]";
        }

        [Test]
        public void InBadlandsALoneKiterSeesYouGoesAlertAttacksOnSightHoldsItsDistanceAndLeavesYouAloneInAStationsCalm()
        {
            var data = Badlands();
            var t = CombatTuning.Of(data);
            var reach = t.LaserRange / Ships.PixelsPerCell;
            var sim = NewGame.Create(2, data, out var player, new SaveData { System = "badtest" }, 0);
            sim.Step(60);
            var kiter = Enemies(sim, "kiter").First();
            Assert.That(sim.World.Find<Place>().Get(player).Hostile, Is.True);
            var sight = t.SensorRange / Ships.PixelsPerCell;
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(kiter).Pos + new Vec2(sight + 6f, 0f));
            sim.Step(30);
            Assert.That((F(sim, kiter).Alert, F(sim, kiter).Angry), Is.EqualTo((0, false)), "Patrol: out of its sight");
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(kiter).Pos + new Vec2(sight - 3f, 0f));
            sim.Step(1);
            Assert.That(F(sim, kiter).Alert, Is.EqualTo(1), "Alert");
            var ticks = Simulation.Ticks(t.AlertSeconds);
            sim.Step(ticks);
            Assert.That((F(sim, kiter).Angry, sim.World.Npcs.Get(kiter).Follow), Is.EqualTo((true, player)), "Attack on sight, nobody shot");
            var health = F(sim, player).Hp + F(sim, player).Shield;
            for (int i = 0; i < 10 * Simulation.TickRate; i++) { sim.Step(); sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(player).Pos); }
            Assert.That(F(sim, player).Hp + F(sim, player).Shield, Is.LessThan(health), "it fires");
            var apart = (sim.World.Bodies.Get(player).Pos - sim.World.Bodies.Get(kiter).Pos).Length;
            Assert.That(apart, Is.InRange(0.8f * reach, reach), $"and keeps its distance ({apart:0.0} of {reach:0.0})");

            var dock = new Vec2(-300f, 0f);   // the calm at a station: the player inside the safe zone, a lone enemy just outside it
            var calm = StarSystem.Find(data, "badtest").Stations[0].Cells / 2f + t.SafeMargin / Ships.PixelsPerCell;
            var other = Enemies(sim, "kiter").Last();
            sim.World.Bodies.Get(other) = Body.At(dock + new Vec2(calm + 5f, 0f));
            sim.World.Bodies.Get(kiter) = Body.At(dock + new Vec2(0f, 400f));
            sim.World.Bodies.Get(player) = Body.At(dock + new Vec2(calm - 3f, 0f));
            sim.Step(2 * Simulation.TickRate);
            Assert.That((F(sim, other).Alert, F(sim, other).Angry), Is.EqualTo((0, false)), "nobody attacks you there");
        }
    }
}
