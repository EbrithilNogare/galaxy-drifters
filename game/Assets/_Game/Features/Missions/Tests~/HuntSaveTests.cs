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
    /// <summary>The Hunt contracts in the save (six words beside the older forms), in the state document and in the data's own checks.</summary>
    public class HuntSaveTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly ContractTuning Tuning = ContractTuning.Of(Data);
        static readonly HuntTuning Hunt = Tuning.Hunt;

        static Simulation Game(string system, out int player, SaveData save = null)
        {
            save = save ?? new SaveData();
            save.System = system; save.Home = system;
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            return sim;
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);

        // ---- the save

        [Test]
        public void AHuntIsSavedAsSixWordsBesideTheOtherFormsWhichStayAsTheyWere()
        {
            var old = new SaveData { Missions = new MissionsSave { Contracts = { new SavedJob("iron", 300, 120, 360, 1), new SavedJob("cobalt", 500, 0, 750, 2, "greyfield", true) } } };
            var text = Save.Write(old, GameSave.Rules(Data));
            Assert.That(text, Does.Contain("\"iron 300 120 360 1,cobalt 500 0 750 2 greyfield 1\""));
            Assert.That(Save.Write(Save.Read(text, GameSave.Rules(Data)), GameSave.Rules(Data)), Is.EqualTo(text), "an old save is written back the same");

            old.Missions.Contracts.Add(SavedJob.Hunt("krett_scout", 8, 8, 1600, 3, "trikk"));
            var with = Save.Write(old, GameSave.Rules(Data));
            Assert.That(with, Does.Contain("greyfield 1,krett_scout 8 8 1600 3 trikk\""));
            var back = Save.Read(with, GameSave.Rules(Data));
            var h = back.Missions.Contracts[2];
            Assert.That((h.Foe, h.N, h.Done, h.Pay, h.Line, h.To, h.Resource), Is.EqualTo(("krett_scout", 8, 8, 1600, 3, "trikk", (string)null)));
            Assert.That(Save.Write(back, GameSave.Rules(Data)), Is.EqualTo(with), "round trip");
            Assert.Throws<System.FormatException>(() => Save.Read(with.Replace("8 8 1600", "8 x 1600"), GameSave.Rules(Data)));
        }

        [Test]
        public void ALoadedHuntKeepsItsCountAndAnEnemyOrSystemThisVersionDoesNotKnowIsDropped()
        {
            var save = new SaveData { Missions = new MissionsSave { Track = "c0", Contracts = {
                SavedJob.Hunt("krett_scout", 5, 5, 1000, 0, "trikk"), SavedJob.Hunt("krett_scout", 5, 9, 1000, 0, "kett"),
                SavedJob.Hunt("newfoe", 5, 1, 1000, 0, "trikk"), SavedJob.Hunt("krett_scout", 5, 1, 1000, 0, "newsystem") } } };
            var sim = Game("sol", out var p, save);
            Assert.That(Orders(sim, p).Active.Select(j => (j.Foe, j.FoeSystem, j.Done)), Is.EqualTo(new[] { ("krett_scout", "trikk", 5), ("krett_scout", "kett", 5) }));
            var back = GameSave.Capture(sim, p, null, 0);
            Assert.That(back.Missions.Contracts.Select(j => (j.Foe, j.Done, j.To)), Is.EqualTo(new[] { ("krett_scout", 5, "trikk"), ("krett_scout", 5, "kett") }));
            Assert.That(back.Missions.Track, Is.EqualTo("c0"));
        }

        [TestCase("c2", "c1", TestName = "the tracked contract moves down with the one before it left out")]
        [TestCase("c0", "c0", TestName = "one before the gap stays")]
        [TestCase("c1", "m", TestName = "a tracked contract that is gone gives way to the main mission")]
        [TestCase("c4", "m", TestName = "one past the slots gives way to the main mission")]
        [TestCase("", "", TestName = "nothing tracked stays nothing")]
        public void TheTrackedOrderIsStillTheSameOneWhenAContractIsLeftOut(string before, string after)
        {
            var save = new SaveData { Missions = new MissionsSave { Track = before, Contracts = { new SavedJob("iron", 150, 0, 180, 0), new SavedJob("newore", 150, 0, 180, 0), new SavedJob("iron", 300, 0, 360, 0), new SavedJob("iron", 450, 0, 540, 0), new SavedJob("iron", 600, 0, 720, 0) } } };
            var sim = Game("sol", out var p, save);
            Assert.That(Orders(sim, p).Active.Select(j => j.N), Is.EqualTo(new[] { 150, 300, 450 }), "three slots");
            Assert.That(GameSave.Capture(sim, p, null, 0).Missions.Track, Is.EqualTo(after));
        }

        [Test]
        public void TheStateCountsTheHuntOffersApart()
        {
            var sim = Game("trikk", out var p);
            var missions = GD.DevTools.Scenarios.StateJson.Of(sim)["entities"].Items.First(e => e.Has("missions"))["missions"];
            Assert.That((missions["offers"].AsInt(), missions["huntOffers"].AsInt()), Is.EqualTo((Tuning.Offers, 1)), "the player of the Sim takes the last collect one");
            Assert.That(Orders(sim, p).Offers[Tuning.Offers - 1].Resource, Is.Not.Null);
        }

        [Test]
        public void TheHuntDataIsCheckedLikeTheOtherFields()
        {
            void Bad(string from, string to)
            {
                var files = new Dictionary<string, string>(AppSimTests.RepoFiles());
                Assert.That(files["contracts"], Does.Contain(from), from);
                files["contracts"] = files["contracts"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
            Bad("\"offers\": 1, \"counts\"", "\"offers\": 0, \"counts\"");
            Bad("\"offers\": 1, \"counts\"", "\"offers\": 2, \"counts\"");   // more than a table shows
            Bad("\"counts\": [3, 5, 8]", "\"counts\": [0]");
            Bad("\"way\": 1700, \"foes\"", "\"way\": -1, \"foes\"");
            Bad("\"jumps\": 1, \"way\"", "\"jumps\": 0, \"way\"");
            Bad("\"Wakeful kiters\", \"pay\": 500", "\"Wakeful kiters\", \"pay\": 0");
            Bad("{ \"system\": \"trikk\", \"jumps\"", "{ \"system\": \"nowhere\", \"jumps\"");
        }
    }
}
