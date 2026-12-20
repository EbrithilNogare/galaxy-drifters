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
    /// <summary>The fifth main mission, "The Sieve" (data/missions.json, kind hunt): the ships lost in its system count, the fifth finishes it by itself; no station, no hand-in. The kills are made by hand (Combat's event).</summary>
    public class HuntTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission Mission = Data.Get(MainMission.Topic()).Single(m => m.Id == "sieve");

        /// <summary>Runs first in the tick and says that many ships were lost: a wreck each (Other above 0), or the player's own end (Other 0).</summary>
        sealed class Kills : ISystem
        {
            public int Wrecks, Own;
            public void Tick(Simulation sim)
            {
                for (; Wrecks > 0; Wrecks--) sim.Emit(new Event(MissionsFeature.ShipDestroyed, 99, 14));
                for (; Own > 0; Own--) sim.Emit(new Event(MissionsFeature.ShipDestroyed, 1, 0));
            }
        }

        static SaveData After(string system) => new SaveData { System = system, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star" } } };

        static Simulation Game(string system, out int player, out Kills kills, SaveData save = null)
        {
            kills = new Kills();
            var sim = new Simulation(1, new ISystem[] { kills }.Concat(FeatureList.Systems(Data, true, system)).ToArray());
            player = NewGame.Start(sim, Data, save ?? After(system), 0);
            sim.Step(2);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Lode;

        [Test]
        public void TheSieveIsTheFifthMissionAHuntOfFiveWithItsPlaceInTheSieveAndNoStationOrCargo()
        {
            Assert.That(Data.Get(MainMission.Topic()).Select(m => m.Id).Take(5), Is.EqualTo(new[] { "night-shift", "past-mars", "copper", "impossible-star", "sieve" }));
            Assert.That((Mission.Kind, Mission.Hunts, Mission.Delivers, Mission.Loads, Mission.N, Mission.Lode), Is.EqualTo(("hunt", true, false, false, 5, 4000)));
            Assert.That((Mission.Station, Mission.Resource, Mission.Cargo, Mission.Goal), Is.EqualTo(("", (string)null, (string)null, (Destination)null)));
            Assert.That((Mission.PlaceSystem, Mission.PlaceWhere, Mission.Where, Mission.Objective()), Is.EqualTo(("sieve", "The Sieve", "The Sieve", "destroy 5 Wakeful")));
        }

        [Test]
        public void KillsInTheSieveCountAndThePlayersOwnEndDoesNot()
        {
            var sim = Game("sieve", out var p, out var kills);
            Assert.That(MissionsFeature.Current(Data, Orders(sim, p)).Id, Is.EqualTo("sieve"));
            kills.Wrecks = 2;
            sim.Step();
            Assert.That(Orders(sim, p).Progress, Is.EqualTo(2));
            kills.Own = 3;
            sim.Step(2);
            Assert.That(Orders(sim, p).Progress, Is.EqualTo(2), "a ship lost with no wreck is the player's own end");
        }

        [Test]
        public void KillsInAnotherSystemDoNotCount()
        {
            var sim = Game("narrows", out var p, out var kills);
            kills.Wrecks = 3;
            sim.Step(2);
            Assert.That((Orders(sim, p).Progress, MissionsFeature.Current(Data, Orders(sim, p)).Id), Is.EqualTo((0, "sieve")));
        }

        [Test]
        public void TheFifthKillPaysLodeAndSaysSoWithNoHandInAndTheChainEndsHere()
        {
            var sim = Game("sieve", out var p, out var kills);
            var lode = Lode(sim, p);
            kills.Wrecks = 4;
            sim.Step();
            Assert.That((Orders(sim, p).Progress, Lode(sim, p)), Is.EqualTo((4, lode)));
            kills.Wrecks = 1;
            var seen = new List<Event>();
            for (int i = 0; i < 2; i++) { sim.Step(); seen.AddRange(sim.Events.Items.ToArray()); }
            Assert.That(seen.Exists(e => e.Type == MissionsFeature.MissionDone && e.Entity == p && e.Other == 4000), Is.True);
            Assert.That(Lode(sim, p), Is.EqualTo(lode + 4000));
            Assert.That((Orders(sim, p).MainDone.Last(), Orders(sim, p).Progress, MissionsFeature.Current(Data, Orders(sim, p))), Is.EqualTo(("sieve", 0, (MainMission)null)));
        }

        [Test]
        public void KillsInOneTickPastTheNumberFinishItOnceAndTheHandInKeyHasNothingToDo()
        {
            var sim = Game("sieve", out var p, out var kills);
            sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), p));
            sim.Step(2);
            Assert.That(Orders(sim, p).Message, Is.EqualTo("Nothing to hand in: destroy Wakeful in The Sieve."));
            var lode = Lode(sim, p);
            kills.Wrecks = 9;
            sim.Step(2);
            Assert.That((Orders(sim, p).MainDone.Count(id => id == "sieve"), Lode(sim, p)), Is.EqualTo((1, lode + 4000)));
        }

        [Test]
        public void TheProgressIsSavedAndLoadedAndAValueThatDoesNotFitIsClamped()
        {
            var sim = Game("sieve", out var p, out var kills);
            kills.Wrecks = 3;
            sim.Step();
            var save = GameSave.Capture(sim, p, null, 0);
            Assert.That((save.Missions.Done.Count, save.Missions.Progress), Is.EqualTo((4, 3)));
            var back = Save.Read(Save.Write(save, GameSave.Rules(Data)), GameSave.Rules(Data));
            var loaded = Game("sieve", out var p2, out _, back);
            Assert.That((Orders(loaded, p2).Progress, MissionsFeature.Current(Data, Orders(loaded, p2)).Id), Is.EqualTo((3, "sieve")));
            back.Missions.Progress = 50;
            var clamped = Game("sieve", out var p3, out _, back);
            Assert.That(Orders(clamped, p3).Progress, Is.EqualTo(4), "one short of done, as for a collect");
        }

        [Test]
        public void AHuntWithoutAPlaceOrWithoutAnAmountIsRefusedByName()
        {
            var files = AppSimTests.RepoFiles();
            var place = "\"place\": { \"system\": \"sieve\", \"where\": \"The Sieve\" },";
            Assert.That(files["missions"], Does.Contain(place));
            files["missions"] = files["missions"].Replace(place, "");
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.TypeOf<DataException>().With.Message.Contains("place"));
            files = AppSimTests.RepoFiles();
            files["missions"] = files["missions"].Replace("\"kind\": \"hunt\", \"n\": 5", "\"kind\": \"hunt\", \"n\": 0");
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.TypeOf<DataException>().With.Message.Contains("must be 1 to 100000"));
        }
    }
}
