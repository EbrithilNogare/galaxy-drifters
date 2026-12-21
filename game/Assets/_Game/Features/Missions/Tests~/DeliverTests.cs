using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The second main mission, "Past Mars" (data/missions.json, kind deliver): load the parts at the station with the hand-in command, fly to the place, and being inside it in the right system finishes the mission by itself.
    /// The parts are Orders.Progress 1: no cargo space, no resource, nothing sells them. What the mission gives is said as an event (the gift's own tests are App/Sim/Tests~/PastMarsTests).</summary>
    public class DeliverTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "past-mars");

        static Simulation Game(out int player, SaveData save = null, string system = null)
        {
            var data = Data;
            var sim = new Simulation(1, FeatureList.Systems(data, true, system ?? GD.Core.Sim.StartKit.Of(data).SystemId));
            player = NewGame.Start(sim, data, save, 0);
            sim.Step(2);
            return sim;
        }

        /// <summary>A game whose first mission is done by the book: skipped teaching, 115 Iron handed in at the dock. The ship stays at the station.</summary>
        static Simulation OnPastMars(out int player)
        {
            var sim = Game(out player);
            Do(sim, player, MissionsFeature.Skip);
            Dock(sim, player);
            Hold(sim, player).Add("iron", 115);
            Do(sim, player, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(MissionsFeature.Current(Data, Orders(sim, player)).Id, Is.EqualTo("past-mars"));
            return sim;
        }

        static void Do(Simulation sim, int player, string type)
        {
            sim.Send(new Command(type, player));
            sim.Step(2);
        }

        static void Dock(Simulation sim, int player) => sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(2).Pos);
        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);
        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static Stock Hold(Simulation sim, int player) => sim.World.Find<Hold>().Get(player).Items;
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Lode;
        static Vec2 Place => Mission.Goal.At;
        static bool Said(List<Event> seen, string type) => seen.Exists(e => e.Type == type);

        /// <summary>Steps <paramref name="ticks"/> one at a time and collects every event.</summary>
        static List<Event> Run(Simulation sim, int ticks)
        {
            var seen = new List<Event>();
            for (int i = 0; i < ticks; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) seen.Add(e);
            }
            return seen;
        }

        [Test]
        public void PastMarsIsTheSecondMissionAFetchAtTheStationToAPlaceAndItsWordsComeFromTheData()
        {
            var all = Data.Get(MainMission.Topic());
            Assert.That(all.Select(m => m.Id).Take(2), Is.EqualTo(new[] { "night-shift", "past-mars" }));
            Assert.That(all[0].Kind, Is.EqualTo(MainMission.Collect), "no kind: a collect mission, as before");
            Assert.That((all[0].Goal, all[0].Gives), Is.EqualTo(((Destination)null, (string)null)));
            Assert.That((Mission.Kind, Mission.Name, Mission.Station, Mission.Gives, Mission.GivesName), Is.EqualTo(("deliver", "Past Mars", "Earth Station", "jump-drive", "Jump drive")));
            Assert.That((Mission.Goal.SystemId, Mission.Goal.Who, Mission.Cargo), Is.EqualTo(("sol", "the miners", "the parts")));
            Assert.That(Mission.Lode, Is.EqualTo(0), "the jump drive is the whole pay (decision 2026-12-19)");
            Assert.That(Mission.Ask, Does.Contain("miners"));
        }

        [Test]
        public void LoadingAtTheStationPutsThePartsAboardWithoutCargoSpaceOrACostAndASecondPressIsRefused()
        {
            var sim = OnPastMars(out var p);
            var lode = Lode(sim, p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            var o = Orders(sim, p);
            Assert.That((o.Progress, o.Message, o.MainDone.Count), Is.EqualTo((1, (string)null, 1)), "aboard, the mission goes on");
            Assert.That((Hold(sim, p).Total, Lode(sim, p)), Is.EqualTo((0, lode)), "no cargo space, nothing paid yet");
            var version = o.Version;
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).Message), Is.EqualTo((1, "Already aboard.")));
            Assert.That(Orders(sim, p).Version, Is.EqualTo(version), "a refused press changes nothing");
        }

        [Test]
        public void PartsCannotBeLoadedAwayFromTheStation()
        {
            var sim = OnPastMars(out var p);
            Put(sim, p, new Vec2(0, 300));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).Message), Is.EqualTo((0, "Load the parts at Earth Station.")));
        }

        [Test]
        public void FlyingToThePlaceWithTheCargoPaysGivesTheXpAndTheHistoryAndSaysWhatItGave()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            var lode = Lode(sim, p);
            var xp = GameSave.Capture(sim, p, null, 0).Xp;
            Put(sim, p, Place + new Vec2(Mission.Goal.Radius + 1f, 0));
            Run(sim, 3);
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).MainDone.Count), Is.EqualTo((1, 1)), "just outside the place: not yet");
            Put(sim, p, Place + new Vec2(Mission.Goal.Radius - 1f, 0));
            var seen = Run(sim, 2);
            var o = Orders(sim, p);
            Assert.That(o.MainDone, Is.EqualTo(new[] { "night-shift", "past-mars" }));
            Assert.That((o.Progress, o.Step), Is.EqualTo((0, 0)));
            Assert.That(Lode(sim, p), Is.EqualTo(lode + Mission.Lode));
            Assert.That(GameSave.Capture(sim, p, null, 0).Xp, Is.GreaterThan(xp), "data/xp.json mission: the event is the same as Night shift's");
            Assert.That(seen.Exists(e => e.Type == MissionsFeature.MissionDone && e.Entity == p && e.Other == Mission.Lode), Is.True);
            Assert.That(Said(seen, "mission.gave:jump-drive"), Is.True, "the event type is built from what the mission gives");
            Assert.That(MissionsFeature.Current(Data, o).Id, Is.EqualTo("copper"), "Copper from the Narrows comes next");
        }

        [Test]
        public void TheDeliveryNeedsNeitherTheCrewNorAnyoneAlive()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            for (int id = 1; id < sim.World.NextId; id++)
                if (id != p && sim.World.Alive(id) && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - Place).Length < 150f) sim.World.Destroy(id);
            Put(sim, p, Place);
            Run(sim, 2);
            Assert.That(Orders(sim, p).MainDone, Does.Contain("past-mars"));
        }

        [Test]
        public void FlyingToThePlaceBeforeLoadingDoesNothingAndLoadingThereIsRefused()
        {
            var sim = OnPastMars(out var p);
            Put(sim, p, Place);
            Run(sim, 5);
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).MainDone.Count), Is.EqualTo((0, 1)));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).Message), Is.EqualTo((0, "Load the parts at Earth Station.")), "the place is not the station");
        }

        [Test]
        public void InAnotherSystemNothingIsHandedOverEvenAtTheSamePoint()
        {
            var sim = Game(out var p, null, "narrows");
            ref var o = ref Orders(sim, p);
            o.MainDone.Add("night-shift");
            o.Progress = 1;
            Put(sim, p, Place);
            Run(sim, 5);
            Assert.That((Orders(sim, p).Progress, Orders(sim, p).MainDone.Count), Is.EqualTo((1, 1)), "the miners are in Sol");
        }

        [Test]
        public void TheCargoIsNotLostWithTheShipOrAYardSale()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Hold(sim, p).Add("iron", 100);
            Do(sim, p, "trade.sell:iron");
            Assert.That(Orders(sim, p).Progress, Is.EqualTo(1), "selling the hold sells nothing of the parts");
            sim.World.Find<Hold>().Get(p).Items.Add("iron", -Hold(sim, p).Total);
            Assert.That(Orders(sim, p).Progress, Is.EqualTo(1), "an empty hold keeps them aboard");
        }

        [Test]
        public void TheSaveKeepsThePartsAboardWithoutANewVersionAndALoadClampsWhatDoesNotFit()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            var save = GameSave.Capture(sim, p, null, 0);
            Assert.That((save.Missions.Done.Single(), save.Missions.Progress), Is.EqualTo(("night-shift", 1)));
            var text = Save.Write(save, GameSave.Rules(Data));
            var back = Save.Read(text, GameSave.Rules(Data));
            var loaded = Game(out var p2, back);
            Assert.That((Orders(loaded, p2).Progress, MissionsFeature.Current(Data, Orders(loaded, p2)).Id), Is.EqualTo((1, "past-mars")), "aboard after a load");

            back.Missions.Progress = 9;
            var clamped = Game(out var p3, back);
            Assert.That(Orders(clamped, p3).Progress, Is.EqualTo(1), "a value that does not fit is clamped as for any mission");

            back.Missions.Done.Clear();
            var first = Game(out var p4, back);
            Assert.That((MissionsFeature.Current(Data, Orders(first, p4)).Id, Orders(first, p4).Progress), Is.EqualTo(("night-shift", 9)), "the same value on Night shift is its progress");

            back.Missions.Done.AddRange(new[] { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" });
            back.Missions.Progress = 1;
            var done = Game(out var p5, back);
            Assert.That((MissionsFeature.Current(Data, Orders(done, p5)), Orders(done, p5).Progress), Is.EqualTo(((MainMission)null, 0)), "all done: nothing aboard");
        }

        [Test]
        public void AnOldSaveWithNightShiftDoneLoadsOnPastMarsWithNothingAboard()
        {
            var root = Root();
            var old = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "tests", "saves", "v6-lode-antimatter.json")).Trim();
            var save = Save.Read(old, GameSave.Rules(Data));
            Assert.That(save.Missions.Done, Does.Contain("night-shift"), "the sample is a game past Night shift");
            var sim = Game(out var p, save);
            Assert.That((MissionsFeature.Current(Data, Orders(sim, p)).Id, Orders(sim, p).Progress), Is.EqualTo(("past-mars", 0)));
        }

        [Test]
        public void ContractsInHandKeepGoingWhileThePartsAreLoadedAndDelivered()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.AcceptOf(0));
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Contract(0)));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Hold(sim, p).Add("iron", 40);
            Put(sim, p, Place);
            Run(sim, 2);
            var o = Orders(sim, p);
            Assert.That((o.MainDone.Count, o.Active.Count, o.Track), Is.EqualTo((2, 1, "c0")), "the contract is still taken and still the one on the HUD");
            Assert.That(Hold(sim, p).Of("iron"), Is.EqualTo(40), "the hold is untouched");
        }

        [Test]
        public void WhenNightShiftEndsPastMarsIsTheTrackedOrderIfNightShiftWasAndNothingChangesOtherwise()
        {
            var sim = Game(out var p);
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Main));
            Dock(sim, p);
            Do(sim, p, MissionsFeature.Skip);
            Hold(sim, p).Add("iron", 300);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Orders(sim, p).Track, MissionsFeature.Current(Data, Orders(sim, p)).Id), Is.EqualTo(("m", "past-mars")));

            var contract = Game(out var q);
            Do(contract, q, MissionsFeature.AcceptOf(0));   // the first contract taken is tracked while nothing is
            Do(contract, q, MissionsFeature.Skip);
            Dock(contract, q);
            Hold(contract, q).Add("iron", 300);
            Do(contract, q, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Orders(contract, q).Track, Is.EqualTo("c0"), "a tracked contract stays the tracked order");
        }

        [Test]
        public void WhenAllMissionsAreDoneTheMissionPressesSayThereIsNothingToDo()
        {
            var sim = OnPastMars(out var p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Put(sim, p, Place);
            Run(sim, 2);
            Dock(sim, p);
            Hold(sim, p).Add("copper", 200);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(MissionsFeature.Current(Data, Orders(sim, p)).Id, Is.EqualTo("impossible-star"), "the chapter goes on with a find");
            var all = Game(out var q, new SaveData { Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" } } });
            Do(all, q, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Orders(all, q).Message, Is.EqualTo("No mission to hand in."));
            Do(all, q, MissionsFeature.TrackOf(MissionsFeature.Main));
            Assert.That(Orders(all, q).Message, Is.EqualTo("Nothing to track."));
        }

        [Test]
        public void TheDeliveryDataIsCheckedLikeTheOtherFields()
        {
            void Bad(string from, string to)
            {
                var files = new Dictionary<string, string>(AppSimTests.RepoFiles());
                Assert.That(files["missions"], Does.Contain(from), from);
                files["missions"] = files["missions"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
            Bad("\"kind\": \"deliver\"", "\"kind\": \"swim\"");
            Bad("\"cargo\": \"the parts\",", "");
            Bad("\"cargo\": \"the parts\",", "\"cargo\": \"\",");
            Bad("\"radius\": 30", "\"radius\": 2");
            Bad("\"who\": \"the miners\"", "\"who\": \"\"");
            Bad("\"givesName\": \"Jump drive\",", "");
            Bad("\"gives\": \"jump-drive\"", "\"gives\": \"jump:drive\"");
            Bad("\"to\": { \"system\": \"sol\",", "\"resource\": \"iron\", \"to\": { \"system\": \"sol\",");   // a deliver mission has no resource: an unknown key
        }

        static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            var dir = new System.IO.DirectoryInfo(System.IO.Path.GetDirectoryName(here));
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root not found");
            return dir.FullName;
        }
    }
}
