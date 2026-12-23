using System;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>The living system (docs/design/03-universe-zones.md → A living system): the whole cast of data/systems.json exists from the start at its homes, far ships only drift round home,
    /// near ones decide once a second, a killed one comes back home after its cooldown but never where the player is, and near ships keep apart.</summary>
    public class SolCastTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(2);
            return sim;
        }

        static StarSystem Sol => SolFeature.Home(AppSimTests.RepoData());
        static PilotTuning Tuning => AppSimTests.RepoData().Get(PilotTuning.Topic())[0];

        /// <summary>The ship of that entry of the cast now (0: none).</summary>
        static int ShipOf(Simulation sim, int member)
        {
            var pilots = sim.World.Find<Pilot>();
            for (int id = 1; id < sim.World.NextId; id++) if (pilots.Has(id) && pilots.Get(id).Member == member) return id;
            return 0;
        }

        static int MemberAt(string home, CastKind kind) => Array.FindIndex(Sol.Cast, c => c.HomeId == home && c.Kind == kind);

        static Roster RosterOf(Simulation sim)
        {
            var store = sim.World.Find<Roster>();
            for (int id = 1; id < sim.World.NextId; id++) if (store.Has(id)) return store.Get(id);
            throw new AssertionException("no roster");
        }

        [Test]
        public void TheWholeCastIsThereFromTheSecondTickEachAtItsHomeSpreadOverTheSystem()
        {
            var sim = Game(out _);
            var sol = Sol;
            var pilots = sim.World.Find<Pilot>();
            float farthest = 0;
            for (int i = 0; i < sol.Cast.Length; i++)
            {
                var id = ShipOf(sim, i);
                Assert.That(id, Is.GreaterThan(0), $"cast entry {i} has its ship");
                Assert.That(pilots.Get(id).Kind, Is.EqualTo(sol.Cast[i].Kind));
                Assert.That(sim.World.Npcs.Get(id).Friendly, Is.EqualTo(sol.Cast[i].Friendly));
                if (sol.Cast[i].Kind == CastKind.Traffic || sol.Cast[i].Kind == CastKind.Traveller) continue;   // the travellers start on their way (TravellersTests)
                var home = sol.HomeNamed(sol.Cast[i].HomeId);
                var at = sim.World.Bodies.Get(id).Pos;
                Assert.That((at - home.At).Length, Is.LessThanOrEqualTo(home.Radius + 1f), $"cast entry {i} starts at its home {home.Id}");
                farthest = Math.Max(farthest, (at - sol.Start).Length);
            }
            Assert.That(farthest, Is.GreaterThan(600f), "the cast lives over the whole system, not only round the station");
            Assert.That(RosterOf(sim).Ship, Has.Length.EqualTo(sol.Cast.Length));
        }

        [Test]
        public void FarShipsOnlyDriftRoundTheirHomeAndNearOnesDecideOnceASecond()
        {
            var sim = Game(out _);
            var far = ShipOf(sim, MemberAt("outer-north", CastKind.Crew));
            var near = ShipOf(sim, MemberAt("inner", CastKind.Pilot));
            var pilots = sim.World.Find<Pilot>();
            var home = Sol.HomeNamed("outer-north");
            var think = (int)Math.Round(Tuning.Think * Simulation.TickRate);
            var vel = sim.World.Bodies.Get(far).Vel;
            var target = pilots.Get(near).Target;
            int changes = 0, decisions = 0;
            for (int i = 0; i < 30 * 120; i++)
            {
                sim.Step();
                Assert.That(pilots.Get(far).Far, Is.True, "a crew of the outer field is far from the start");
                Assert.That(pilots.Get(near).Far, Is.False, "a pilot round the start is near");
                var v = sim.World.Bodies.Get(far).Vel;
                if (v != vel) { changes++; Assert.That((sim.Tick + far) % think, Is.Zero, "a far ship's velocity changes only on its think tick"); }
                vel = v;
                var tg = pilots.Get(near).Target;
                if (tg != target) { decisions++; Assert.That((sim.Tick + near) % think, Is.Zero, "a near ship picks its next point only on its think tick"); }
                target = tg;
                if (i > 30 * 60) Assert.That((sim.World.Bodies.Get(far).Pos - home.At).Length, Is.LessThan(home.Radius), "it drifts round its home");
            }
            Assert.That(changes, Is.GreaterThan(60), "it keeps drifting");
            Assert.That(decisions, Is.GreaterThan(3), "the near pilot kept deciding");
        }

        [Test]
        public void AKilledCrewComesBackAtItsHomeAfterItsCooldown()
        {
            var sim = Game(out _);
            var member = MemberAt("outer-north", CastKind.Crew);
            var first = ShipOf(sim, member);
            sim.World.Destroy(first);   // what Combat does to a ship it destroyed
            sim.Step();
            Assert.That(RosterOf(sim).Ship[member], Is.Zero, "it is gone");
            var cooldown = (int)Math.Round(Tuning.RespawnMinutes * 60 * Simulation.TickRate);
            sim.Step(cooldown - 2);
            Assert.That(ShipOf(sim, member), Is.Zero, "still waiting");
            sim.Step(Simulation.TickRate + 2);
            var back = ShipOf(sim, member);
            Assert.That(back, Is.GreaterThan(first), "it came back, a new ship");
            var home = Sol.HomeNamed("outer-north");
            Assert.That((sim.World.Bodies.Get(back).Pos - home.At).Length, Is.LessThanOrEqualTo(home.Radius + 1f), "at its home");
            Assert.That(sim.World.Find<Pilot>().Get(back).Trip, Is.EqualTo(1));
            Assert.That(sim.World.Npcs.Get(back).Friendly, Is.False, "still a crew");
        }

        [Test]
        public void NobodyComesBackWhereThePlayerIsItWaits()
        {
            var sim = Game(out var player);
            var member = MemberAt("inner", CastKind.Crew);
            sim.World.Destroy(ShipOf(sim, member));
            var cooldown = (int)Math.Round(Tuning.RespawnMinutes * 60 * Simulation.TickRate);
            sim.Step(cooldown + 30 * 10);
            Assert.That(ShipOf(sim, member), Is.Zero, "the player stands at the start, inside its home: it waits");
            sim.World.Bodies.Set(player, Body.At(Sol.HomeNamed("outer-west").At));   // the player is far away now
            sim.Step(Simulation.TickRate + 1);
            var back = ShipOf(sim, member);
            Assert.That(back, Is.GreaterThan(0), "it came back once the player left");
            Assert.That((sim.World.Bodies.Get(back).Pos - sim.World.Bodies.Get(player).Pos).Length, Is.GreaterThan(Tuning.Near));
        }

        [Test]
        public void TwoLooksForTheSameClassAndKindAreADataErrorButAnotherKindIsFine()
        {
            Assert.That(Crew.Problems(AppSimTests.RepoData()), Is.Empty, "the repo data has one entry for each class and kind");
            var files = AppSimTests.RepoFiles();
            var crews = files["crews"];
            Assert.That(crews, Does.Contain("\"id\": \"wakeful-mili\""));
            files["crews"] = crews.TrimEnd().TrimEnd(']').TrimEnd() + ",\n  { \"id\": \"again\", \"class\": \"mili\", \"kind\": \"crew\", \"model\": \"mili\" },\n  { \"id\": \"midt-pilot\", \"class\": \"midt\", \"kind\": \"pilot\", \"model\": \"crew_hauler\" }\n]";
            var problems = Crew.Problems(GD.Data.DataSet.Load(files, FeatureList.Topics()));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("wakeful-mili and again").And.Contain("class \"mili\"").And.Contain("kind crew"));
            files["crews"] = files["crews"].Replace("\"kind\": \"pilot\"", "\"kind\": \"crew\"");
            Assert.That(Assert.Throws<GD.Data.DataException>(() => NewGame.Create(1, GD.Data.DataSet.Load(files, FeatureList.Topics()), out _)).Message, Does.Contain("only one entry may be"), "the game refuses to start");
        }

        [Test]
        public void NearShipsOnTheSamePointArePushedApart()
        {
            var data = AppSimTests.RepoData();
            var sim = Game(out _);
            int a = ShipOf(sim, MemberAt("inner", CastKind.Pilot)), b = ShipOf(sim, MemberAt("inner", CastKind.Pilot) + 1);
            var pilots = sim.World.Find<Pilot>();
            var at = new Vec2(20, 20);
            sim.World.Bodies.Set(a, Body.At(at)); sim.World.Bodies.Set(b, Body.At(at + new Vec2(0.1f, 0)));
            pilots.Get(a).Target = at; pilots.Get(b).Target = at;   // both want to sit on the same point
            pilots.Get(a).Wait = 0; pilots.Get(b).Wait = 0;
            var gap = (Ships.Find(data, pilots.Get(a).Class).Length + Ships.Find(data, pilots.Get(b).Class).Length) * 0.5f * Tuning.PushGap;
            sim.Step(20);
            Assert.That((sim.World.Bodies.Get(a).Pos - sim.World.Bodies.Get(b).Pos).Length, Is.GreaterThan(gap * 0.5f), "pushed apart in two thirds of a second");
        }

        /// <summary>The player parked over the station, then on the traffic's edge: in ten minutes no traffic ship appears or vanishes within near of the player, but inside the station (docking).</summary>
        [TestCase(0f)]
        [TestCase(1f)]
        public void TrafficNeverAppearsOrVanishesNearThePlayer(float onTheEdge)
        {
            var sol = Sol;
            var dock = sol.Stations[0].At;
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out var player);
            var parked = dock + new Vec2(sol.TrafficFrom * onTheEdge, 0);
            sim.World.Bodies.Set(player, Body.At(parked));
            sim.Step(2);
            var pilots = sim.World.Find<Pilot>();
            var had = new System.Collections.Generic.Dictionary<int, Vec2>();
            for (int id = 1; id < sim.World.NextId; id++) if (pilots.Has(id) && pilots.Get(id).Kind == CastKind.Traffic && sim.World.Bodies.Has(id)) had[id] = sim.World.Bodies.Get(id).Pos;
            var dockRadius = sol.Stations[0].Cells * Tuning.DockShare;
            int appeared = 0, vanished = 0;
            bool Seen(Vec2 at) => (at - parked).Length <= Tuning.Near && (at - dock).Length > dockRadius + 0.01f;
            for (int i = 0; i < 30 * 600; i++)
            {
                sim.Send(new Command("debug.heal", player));
                sim.Step();
                sim.World.Bodies.Get(player) = Body.At(parked);   // parked: nothing moves it
                for (int id = 1; id < sim.World.NextId; id++)
                {
                    if (!pilots.Has(id) || pilots.Get(id).Kind != CastKind.Traffic) continue;
                    var has = sim.World.Bodies.Has(id);
                    if (has && !had.ContainsKey(id)) { appeared++; Assert.That(Seen(sim.World.Bodies.Get(id).Pos), Is.False, $"traffic {id} appeared near the player at tick {sim.Tick}"); }
                    if (!has && had.ContainsKey(id)) { vanished++; Assert.That(Seen(had[id]), Is.False, $"traffic {id} vanished near the player at tick {sim.Tick}"); }
                    if (has) had[id] = sim.World.Bodies.Get(id).Pos; else had.Remove(id);
                }
            }
            Assert.That(appeared, Is.GreaterThan(3), "ships still came");
            Assert.That(vanished, Is.GreaterThan(3), "and went");
        }

        [Test]
        public void AHomeBeyondTheSystemsCircleOrTrafficInSightIsRefusedAtTheStart()
        {
            var files = AppSimTests.RepoFiles();
            var home = "{ \"id\": \"outer-west\",    \"x\": -880,";
            Assert.That(files["systems"], Does.Contain(home));
            var far = new System.Collections.Generic.Dictionary<string, string>(files) { ["systems"] = files["systems"].Replace(home, "{ \"id\": \"outer-west\",    \"x\": -1180,") };
            Assert.That(() => NewGame.Create(1, GD.Data.DataSet.Load(far, FeatureList.Topics()), out _), Throws.TypeOf<GD.Data.DataException>().With.Message.Contains("outer-west"));
            var near = new System.Collections.Generic.Dictionary<string, string>(files) { ["systems"] = files["systems"].Replace("\"trafficFrom\": 460", "\"trafficFrom\": 300") };
            Assert.That(() => NewGame.Create(1, GD.Data.DataSet.Load(near, FeatureList.Topics()), out _), Throws.TypeOf<GD.Data.DataException>().With.Message.Contains("trafficFrom"));
        }
    }
}
