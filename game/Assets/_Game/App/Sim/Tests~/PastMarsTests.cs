using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>"Past Mars" gives the jump drive (docs/design/09-world.md): Missions says an event built from the mission's data, data/jump.json names the events that give the drive, and Jump's gift system runs after Missions
    /// (events live one tick, Jump runs before Missions). Neither feature names the other; this is where they meet, with Sol's new home for the miners.</summary>
    public class PastMarsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "past-mars");

        static Simulation Game(out int player, SaveData save = null, DataSet data = null, params string[] without)
        {
            data = data ?? Data;
            var systems = FeatureList.Systems(data).Where(s => !without.Contains(s.GetType().Name)).ToArray();
            var sim = new Simulation(1, systems);
            player = NewGame.Start(sim, data, save, 0);
            sim.Step(2);
            return sim;
        }

        static SaveData Aboard()
        {
            var save = new SaveData();
            save.Missions.Done.Add("night-shift");
            save.Missions.Progress = 1;
            return save;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static bool Owns(Simulation sim, int player) => JumpFeature.StateOf(sim.World, player)?.Owned == true;
        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        [Test]
        public void TheDriveIsOwnedInTheSameTickTheMissionEndsSoASaveMadeRightThenHoldsIt()
        {
            var sim = Game(out var p, Aboard());
            Assert.That(Owns(sim, p), Is.False, "a new pilot has no drive");
            Put(sim, p, Mission.Goal.At);
            bool done = false, gave = false;
            for (int i = 0; i < 5 && !done; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) { done |= e.Type == MissionsFeature.MissionDone; gave |= e.Type == "mission.gave:jump-drive"; }
                if (done) Assert.That(Owns(sim, p), Is.True, "the same tick: Jump's gift system runs after Missions");
            }
            Assert.That((done, gave), Is.EqualTo((true, true)));
            Assert.That(GameSave.Capture(sim, p, null, 0).JumpDrive, Is.True, "saved in that very tick");
            var again = Game(out var q, GameSave.Capture(sim, p, null, 0));
            Assert.That(Owns(again, q), Is.True, "and loaded again");
        }

        [Test]
        public void ALoadedGameWherePastMarsIsDoneButTheDriveIsMissingGetsItInItsFirstTick()
        {
            var save = new SaveData();
            save.Missions.Done.AddRange(new[] { "night-shift", "past-mars" });
            Assert.That(save.JumpDrive, Is.False);
            var sim = Game(out var p, save);
            Assert.That(Owns(sim, p), Is.True);
            Assert.That(GameSave.Capture(sim, p, null, 0).JumpDrive, Is.True);
            var again = Game(out var q, GameSave.Capture(sim, p, null, 0));
            Assert.That(Owns(again, q), Is.True, "and a game that owns it already keeps it");
            var early = Game(out var e, new SaveData());
            Assert.That(Owns(early, e), Is.False, "a pilot who has not finished the mission gets nothing");
        }

        [Test]
        public void MissionsWorkWithoutJumpAndJumpWithoutMissions()
        {
            var sim = Game(out var p, Aboard(), null, "JumpSystem", "JumpGiftSystem");
            Put(sim, p, Mission.Goal.At);
            sim.Step(3);
            Assert.That(Orders(sim, p).MainDone, Does.Contain("past-mars"), "the mission ends with no drive to give");
            Assert.That(sim.World.Find<JumpDrive>(), Is.Null);

            var other = Game(out var q, new SaveData(), null, "MissionsSystem");
            other.Send(new Command(JumpFeature.DebugGrant, q));
            other.Step(2);
            Assert.That(Owns(other, q), Is.True, "the Debug menu's grant still works");
            var none = Game(out var r, null, null, "MissionsSystem");
            Assert.That(Owns(none, r), Is.False, "no mission, no gift, no error");
        }

        [Test]
        public void WhatGivesTheDriveIsDataOnBothSides()
        {
            Dictionary<string, string> Files(string from, string to, string file)
            {
                var files = AppSimTests.RepoFiles();
                Assert.That(files[file], Does.Contain(from), from);
                files[file] = files[file].Replace(from, to);
                return files;
            }
            bool Owned(Dictionary<string, string> files)
            {
                var sim = Game(out var p, Aboard(), DataSet.Load(files, FeatureList.Topics()));
                Put(sim, p, Mission.Goal.At);
                sim.Step(3);
                return Owns(sim, p);
            }
            Assert.That(Owned(AppSimTests.RepoFiles()), Is.True);
            Assert.That(Owned(Files("\"giveEvents\": [\"mission.gave:jump-drive\"]", "\"giveEvents\": []", "jump")), Is.False, "Jump names no event: nothing gives it");
            Assert.That(Owned(Files("\"gives\": \"jump-drive\"", "\"gives\": \"crossing\"", "missions")), Is.False, "the mission gives something else");
            Assert.That(Owned(Files("\"giveEvents\": [\"mission.gave:jump-drive\"]", "\"giveEvents\": [\"mission.gave:copper-map\", \"mission.gave:jump-drive\"]", "jump")), Is.True, "a list");
        }

        [Test]
        public void ThePartsSurviveALostShipAndAJumpAwayAndBack()
        {
            var sim = Game(out var p, Aboard());
            var c = sim.World.Find<Place>().Get(p);
            Put(sim, p, c.Middle + new Vec2(c.Radius * 1.3f, 0));   // far outside the rim: the asteroids sink the ship in a minute
            var lost = false;
            for (int i = 0; i < 60 * 30 && !lost; i++) { sim.Step(); foreach (var e in sim.Events.Items) lost |= e.Type == ShipEvents.Lost && e.Entity == p; }
            Assert.That(lost, Is.True, "the ship was lost");
            Assert.That(Orders(sim, p).Progress, Is.EqualTo(1), "the parts are not the ship's");

            var away = GameSave.Capture(sim, p, null, 0);
            away.System = "narrows"; away.X = Mission.Goal.At.X; away.Y = Mission.Goal.At.Y;
            var narrows = Game(out var n, away);
            narrows.Step(5);
            Assert.That(Orders(narrows, n).Progress, Is.EqualTo(1), "away: still aboard, nothing handed over");
            var back = GameSave.Capture(narrows, n, away, 0);
            back.System = "sol"; back.X = Mission.Goal.At.X; back.Y = Mission.Goal.At.Y;
            var sol = Game(out var s, back);
            sol.Step(3);
            Assert.That(Orders(sol, s).MainDone, Does.Contain("past-mars"), "back in Sol at the place: delivered");
        }

        [Test]
        public void SolHasAHomeForTheMinersPastMarsAndTheMissionsPlaceIsItsMiddle()
        {
            var sol = StarSystem.Find(Data, "sol");
            var home = sol.HomeNamed("past-mars");
            Assert.That(home, Is.Not.Null);
            Assert.That(Mission.Goal.SystemId, Is.EqualTo(sol.Id));
            Assert.That((Mission.Goal.At.X, Mission.Goal.At.Y), Is.EqualTo((home.At.X, home.At.Y)), "the place is the home's middle");
            Assert.That(Mission.Goal.Radius, Is.LessThanOrEqualTo(home.Radius), "the place lies inside the home");
            Assert.That((home.At - sol.Stations[0].At).Length, Is.InRange(300f, 500f), "about 400 cells from Earth Station");
            var rim = Chart.Radius(Data, sol);
            Assert.That((home.At - sol.Middle).Length + home.Radius, Is.LessThan(rim), "inside the rim");
            var mars = sol.HomeNamed("mars-belt");
            Assert.That(mars, Is.Not.Null);
            Assert.That((home.At - mars.At).Length, Is.GreaterThan(150f), "the far side of the home at Mars");
            foreach (var other in sol.Homes)
                if (other.Id != home.Id) Assert.That((home.At - other.At).Length, Is.GreaterThan(home.Radius + other.Radius), other.Id + " does not touch it");
            var settled = sol.Cast.Where(c => c.Kind != CastKind.Traveller).ToArray();
            var tail = settled.Skip(settled.Length - 2).ToArray();
            Assert.That(tail.Select(c => (c.Class, c.Kind, c.HomeId)), Is.All.EqualTo(("midt", CastKind.Crew, "past-mars")), "two Mining crew ships at the end of the cast, before the travellers");
            Assert.That(sol.Cast.Count(c => c.HomeId == "past-mars"), Is.EqualTo(2));
        }
    }
}
