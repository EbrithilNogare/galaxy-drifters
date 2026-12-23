using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sound.Sim;
using NUnit.Framework;

namespace GD.Features.Sound.Tests
{
    /// <summary>data/sounds.json against the game: every event it names exists, and a sound that comes again and again keeps its distance and gets quieter.</summary>
    public class SoundTests
    {
        static DataSet Data => AppSimTests.RepoData();

        [Test]
        public void EveryEventASoundWaitsForIsAnEventOfTheGame()
        {
            FeatureList.Systems(Data);   // loads the features' assemblies
            var known = new HashSet<string>();
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("GD.", StringComparison.Ordinal)))
                foreach (var t in a.GetTypes())
                    foreach (var c in t.GetFields(BindingFlags.Public | BindingFlags.Static))
                        if (c.IsLiteral && c.FieldType == typeof(string)) known.Add((string)c.GetRawConstantValue());
            foreach (var s in Data.Get(Cue.Topic())) foreach (var on in s.On.Concat(s.Off)) Assert.IsTrue(known.Contains(on), s.Id + ": no event \"" + on + "\"");
        }

        [Test]
        public void ASoundNeverComesTwiceWithinItsGapAndGetsQuieterUntilItRests()
        {
            var tuning = SoundTuning.Of(Data);
            var sound = Data.Get(Cue.Topic()).First(s => s.Id == "fit");
            var rest = new SoundRest(sound, tuning);
            var first = rest.Ask(0f);
            Assert.AreEqual(sound.Volume, first, 1e-5f);
            Assert.AreEqual(0f, rest.Ask(sound.Gap * .5f), "too soon");
            float t = 0f, last = first;
            for (var i = 0; i < 500; i++) { t += sound.Gap * 1.1f; var v = rest.Ask(t); Assert.LessOrEqual(v, last + 1e-4f); last = v; }
            Assert.AreEqual(sound.Volume * (1f - tuning.TireMost), last, .03f, "tired out: quieter, never silent");
            Assert.AreEqual(first, rest.Ask(t + tuning.TireSeconds * 8f), .01f, "rested");
        }

        [Test]
        public void FarAwayIsQuietAndBeyondHearingIsSilent()
        {
            var t = SoundTuning.Of(Data);
            Assert.AreEqual(1f, t.Nearness(0f));
            Assert.Greater(t.Nearness(t.Hear * .3f), t.Nearness(t.Hear * .6f));
            Assert.AreEqual(0f, t.Nearness(t.Hear * 2f));
        }

        [Test]
        public void TheVolumesGoIntoTheSaveAndComeBack()
        {
            var sim = NewGame.Create(1, Data, out var player);
            sim.Step(1);
            Assert.AreEqual("", GameSave.Capture(sim, player, null, 0).Sound, "nothing chosen, nothing saved");
            foreach (var order in new[] { "sound.set:master:0", "sound.set:engines:35", "sound.set:master:101", "sound.set:nothing:1", "sound.set:effects:-1" }) sim.Send(new Command(order, player));
            sim.Step(1);
            var save = GameSave.Capture(sim, player, null, 0);
            Assert.AreEqual("0 60 35 60", save.Sound, "master off, engines low, the bad orders ignored");
            var again = NewGame.Create(2, Data, out var other, Save.Read(Save.Write(save, GameSave.Rules(Data)), GameSave.Rules(Data)), 0);
            Assert.AreEqual(0f, SoundFeature.Volume(SoundTuning.Of(Data), again.World, other, "background"), "the master is off");
            again.Send(new Command(SoundFeature.SetTo(0, 50), other)); again.Step(1);
            Assert.AreEqual(.5f * .35f, SoundFeature.Volume(SoundTuning.Of(Data), again.World, other, "engines"), 1e-5f, "the rest was kept, and the master turns everything down");
        }

        [TestCase("1213")] [TestCase("1 2 3")] [TestCase("1 2 3 101")] [TestCase("1 2 3 -4")] [TestCase("1 2 3 04")] [TestCase("1 2  3")] [TestCase("1 2 x 3")]
        public void ABadSoundTextIsRefused(string text) => Assert.Throws<FormatException>(() => Save.Write(new SaveData { Sound = text }, GameSave.Rules(Data)));

        /// <summary>Version 15 kept one digit a group; its steps were 0, 30, 60 and 100 of 100, and the master was off or on: nobody's volume moves.</summary>
        [TestCase("1213", "100 60 30 100")] [TestCase("0000", "0 0 0 0")] [TestCase("0321", "0 100 60 30")]
        public void TheOldStepsBecomeTheSameVolumes(string old, string now)
        {
            var save = System.IO.File.ReadAllText(System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "tests", "saves", "v15-books.json")).Replace("\"snd\":\"1213\"", "\"snd\":\"" + old + "\"");
            Assert.AreEqual(now, Save.Read(save, GameSave.Rules(Data)).Sound);
        }

        /// <summary>The user's rule (2026-12-22): a sound for something that lasts is exactly as long. The explosion is one recording, so its file must follow data/combat.json.</summary>
        [Test]
        public void TheExplosionSoundsAsLongAsItIsSeen()
        {
            var root = TestContext.CurrentContext.TestDirectory;
            while (!System.IO.File.Exists(System.IO.Path.Combine(root, "data", "combat.json"))) root = System.IO.Path.GetDirectoryName(root);
            var seen = Json.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(root, "data", "combat.json"))).Items[0]["explosionSeconds"].AsFloat();
            var wav = System.IO.File.ReadAllBytes(System.IO.Path.Combine(root, "game", "Assets", "_Game", "Features", "Sound", "View", "Resources", "Sounds", "blast.wav"));
            Assert.AreEqual(seen, (wav.Length - 44) / (float)BitConverter.ToInt32(wav, 28), .05f, "node art/sound/sounds.js blast");
        }

        [TestCase(1.4f, 5)] [TestCase(.5f, 2)] [TestCase(.2f, 1)] [TestCase(10f, 5)]
        public void AQuickCollectingGetsFewerTapsNeverABlur(float seconds, int taps)
        {
            Assert.AreEqual(taps, TapTimes.Count(5, seconds, .35f));
            Assert.AreEqual(4, TapTimes.File(taps - 1, taps, 5), "always ends on the last one");
            Assert.AreEqual(Math.Max(0f, seconds - .35f) * (taps > 1 ? 1 : 0), TapTimes.At(taps - 1, taps, seconds, .35f), 1e-4f);
        }
    }
}
