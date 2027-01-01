using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.EditorTools;
using GD.RemoteConfig.Sim;
using NUnit.Framework;

namespace GD.RemoteConfig.Tests
{
    /// <summary>The remote balance config (task remote-config) on the real data/ with fake answers: no network. The rules themselves are in RemoteConfig/Sim/Tests~.</summary>
    public class RemoteConfigTests
    {
        const string Topic = "pickup";

        static Dictionary<string, string> Bundled() => DataBake.Files();

        static string Changed(Dictionary<string, string> bundled, string to = "1.5") => bundled[Topic].Replace("\"breakSeconds\": 1.4", $"\"breakSeconds\": {to}");

        static string Answer(string release, string pickup) =>
            RemoteData.Write(new ServerConfig("0123456789abcdef", release, new Dictionary<string, string> { [Topic] = pickup }));

        [TearDown]
        public void Reset() => DataOverlay.Overlay = null;

        [Test]
        public void TheEditorAndTheTestsNeverFetch()
        {
            Assert.IsFalse(RemoteStart.Enabled);
            Assert.IsNull(DataOverlay.Overlay, "no plugin hook is set in the editor");
            Assert.AreEqual("data: bundled", DataOverlay.Line);
        }

        [Test]
        public void AKeptCopyIsRunAndTheSimStartsWithIt()
        {
            var bundled = Bundled();
            var changed = Changed(bundled);
            Assert.AreNotEqual(bundled[Topic], changed, "data/pickup.json changed: update this test");
            var kept = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.210", changed), null);
            Assert.IsEmpty(kept.Notes);
            Assert.AreEqual(new[] { Topic }, RemoteData.Parse(kept.Keep).Files.Keys.ToArray(), "only the topic that differs is kept on the device");
            var run = RemoteStart.AtStart(bundled, "0.1.200", kept.Keep, null);
            Assert.AreEqual(changed, run.Files[Topic]);
            Assert.AreEqual("0.1.210", run.Applied.Release);
            NewGame.Create(1UL, DataSet.Load(run.Files, GD.App.Sim.FeatureList.Topics()), out _, null, 0);
        }

        [Test]
        public void AnAddedIdOrAnOlderReleaseIsNotKept()
        {
            var bundled = Bundled();
            var added = bundled[Topic].TrimEnd().TrimEnd(']') + ", { \"id\": \"extra\", \"reachShips\": 1.0, \"breakSeconds\": 1.4, \"queue\": 8 } ]";
            var refused = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.210", added), null);
            Assert.IsNull(refused.Keep);
            Assert.That(refused.Notes, Has.Some.Contain("adds ids (extra)"));
            var older = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.100", Changed(bundled)), null);
            Assert.IsNull(older.Keep);
            Assert.That(older.Notes, Has.Some.Contain("older than this build"));
        }

        [Test]
        public void AKeptCopyOfAnOlderReleaseThanTheBuildIsDroppedAtStart()
        {
            var bundled = Bundled();
            var kept = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.210", Changed(bundled)), null).Keep;
            var run = RemoteStart.AtStart(bundled, "0.1.300", kept, null);
            Assert.IsNull(run.Applied);
            Assert.IsTrue(run.DropStored);
            Assert.AreSame(bundled, run.Files);
        }

        [Test]
        public void AConfigThatChangesNoNumberTriesNothingAndKeepsNothing()
        {
            var bundled = Bundled();
            var tried = 0;
            var same = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.210", bundled[Topic]), null);
            Assert.IsNull(same.Keep);
            Assert.IsNull(same.Applied);
            var run = RemoteStart.AtStart(bundled, "0.1.200", Answer("0.1.210", bundled[Topic]), null, (files, save) => { tried++; return true; });
            Assert.IsNull(run.Applied);
            Assert.AreEqual(0, tried, "no number differs: no trial start");
        }

        [Test]
        public void ASaveThatStartsOnlyWithTheBundledNumbersMakesTheGameRunTheBundledData()
        {
            var bundled = Bundled();
            var kept = RemoteStart.OnAnswer(bundled, "0.1.200", Answer("0.1.210", Changed(bundled)), null).Keep;
            var save = SaveOf(bundled);
            var fake = RemoteStart.AtStart(bundled, "0.1.200", kept, save, (files, text) => text == null || files[Topic] == bundled[Topic]);
            Assert.IsNull(fake.Applied);
            Assert.IsTrue(fake.DropStored);
            Assert.AreSame(bundled, fake.Files, "the save is never touched: the game starts on the bundled numbers and reads it as before");
            var real = RemoteStart.AtStart(bundled, "0.1.200", kept, save);
            Assert.IsNotNull(real.Applied, "the real trial: this save starts with a changed pickup value too");
        }

        [TestCase("B", "A", Description = "the shield's and the generator's swapped")]
        [TestCase("B", "B", Description = "both the same")]
        public void ACopyThatChangesAModulesSaveLetterIsNeverRun(string shield, string generator)
        {
            var bundled = Bundled();
            var changed = bundled["modules"].Replace("\"id\":\"shield\",\"letter\":\"A\"", $"\"id\":\"shield\",\"letter\":\"{shield}\"").Replace("\"id\":\"generator\",\"letter\":\"B\"", $"\"id\":\"generator\",\"letter\":\"{generator}\"");
            Assert.AreNotEqual(bundled["modules"], changed, "data/modules.json is written in another way: update this test");
            var answer = RemoteData.Write(new ServerConfig("0123456789abcdef", "0.1.210", new Dictionary<string, string> { ["modules"] = changed }));
            foreach (var save in new[] { null, SaveOf(bundled) })
            {
                var run = RemoteStart.AtStart(bundled, "0.1.200", answer, save, (files, text) => true);
                Assert.IsNull(run.Applied);
                Assert.IsTrue(run.DropStored);
                Assert.AreSame(bundled, run.Files);
            }
        }

        [Test]
        public void GameDataLoadsWhatTheOverlayHandsOver()
        {
            var changed = Changed(Bundled());
            DataOverlay.Overlay = files => files.ToDictionary(p => p.Key, p => p.Key == Topic ? changed : p.Value);
            GameData.Load(out var text, false);
            Assert.That(Bundle.Read(text)[Topic], Is.EqualTo(changed));
            DataOverlay.Overlay = files => new Dictionary<string, string>(files) { [Topic] = "[{\"id\":\"x\"}]" };
            Assert.Throws<DataException>(() => GameData.Load(out _, false), "what the overlay hands over is checked like the bake");
        }

        /// <summary>A save of a started game, in the text form the device keeps.</summary>
        static string SaveOf(Dictionary<string, string> files)
        {
            var data = DataSet.Load(files, GD.App.Sim.FeatureList.Topics());
            var sim = NewGame.Create(1UL, data, out var player, null, 0);
            for (int i = 0; i < 30; i++) sim.Step();
            return Save.Write(GameSave.Capture(sim, player, null, 0), GameSave.Rules(data));
        }
    }
}
