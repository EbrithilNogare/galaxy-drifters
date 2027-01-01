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

        /// <summary>The music follows what goes on: noticed, shot at, many at once, and after the last shot it takes a moment to calm down.</summary>
        [Test]
        public void TheMoodFollowsTheFightAndCalmsDownAMomentLater()
        {
            var tuning = SoundTuning.Of(Data);
            var sim = NewGame.Create(1, Data, out var player);
            sim.Step(3);
            var world = sim.World;
            var reader = new MoodReader(tuning);
            var far = new Vec2(0f, 420f);
            void At(Vec2 at) => world.Bodies.Get(player) = Body.At(at);
            At(far);
            Assert.That(reader.Read(world, player, 0), Is.EqualTo(Mood.Calm));
            var hunters = Enumerable.Range(0, tuning.HardFrom).Select(_ => { var id = world.Create(); world.Bodies.Set(id, Body.At(far + new Vec2(20f, 0f))); world.Npcs.Set(id, new Npc { Class = "mili" }); return id; }).ToArray();
            world.Npcs.Get(hunters[0]).Follow = player;
            Assert.That(reader.Read(world, player, 10), Is.EqualTo(Mood.Seen));
            world.Ships.Get(player).CombatUntil = 100;
            Assert.That(reader.Read(world, player, 20), Is.EqualTo(Mood.Fight));
            foreach (var h in hunters) world.Npcs.Get(h).Follow = player;
            Assert.That(reader.Read(world, player, 30), Is.EqualTo(Mood.Hard));
            foreach (var h in hunters) world.Npcs.Remove(h);
            var hold = Simulation.Ticks(tuning.FightHolds);
            Assert.That(reader.Read(world, player, 30 + hold - 1), Is.EqualTo(Mood.Hard), "not at once");
            Assert.That(reader.Read(world, player, 30 + hold), Is.EqualTo(Mood.Calm), "nobody is left, though the ship still counts as in a fight");
            world.Ships.Get(player).CombatUntil = 0;
            var dock = Enumerable.Range(1, world.NextId - 1).First(id => world.Docks.Has(id) && world.Bodies.Has(id));
            At(world.Bodies.Get(dock).Pos);
            Assert.That(reader.Read(world, player, 400), Is.EqualTo(Mood.Station));
            At(far);
            world.Conditions.Set(player, new Conditions { View = 500f });
            Assert.That(reader.Read(world, player, 410), Is.EqualTo(Mood.Dark));
            Assert.That(reader.Read(world, player, 1), Is.EqualTo(Mood.Dark), "another game, its clock began again");
        }

        [TestCase("dark"), TestCase("dusk 0.5"), TestCase("dark 2"), TestCase("dark -1")]
        public void AWrongMoodIsRefused(string mood)
        {
            var files = AppSimTests.RepoFiles();
            files["sounds"] = files["sounds"].Replace("\"dark 0.35\"", "\"" + mood + "\"");
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.Exception.Message.Contains("moods"));
        }

        /// <summary>The music's layers fit together: a round is in its file with a second to spare, one that keeps step has a partner whose round it fits into, and that partner sounds whenever it does.</summary>
        [Test]
        public void TheLayersOfTheMusicFitTogether()
        {
            var all = Data.Get(Cue.Topic());
            foreach (var s in all.Where(s => s.Round > 0f))
            {
                Assert.That(Seconds(s.Files[0]), Is.GreaterThan(s.Round + 1f), s.Id);
                if (s.With == "") continue;
                var with = all.Single(o => o.Id == s.With);
                Assert.That(with.Round % s.Round, Is.EqualTo(0f), s.Id);
                for (var m = 0; m < s.Moods.Length; m++) if (s.Moods[m] > 0f) Assert.That(with.Moods[m], Is.GreaterThan(0f), s.Id + " without " + s.With);
            }
            for (var m = 0; m < 6; m++) Assert.That(all.Count(s => s.Moods != null && s.Moods[m] > 0f), Is.GreaterThan(1), (Mood)m + " is more than one layer");
        }

        [Test]
        public void TheNextToneIsAnotherOneAndNeverFarAway()
        {
            var tones = Data.Get(Cue.Topic()).Single(s => s.Loop == Cue.Tones);
            var chance = new Random(3);
            var last = tones.Key;
            var heard = new HashSet<int>();
            for (var i = 0; i < 500; i++)
            {
                var n = tones.NextNote(last, i % 50 == 0 ? 1f : (float)chance.NextDouble());
                Assert.That(n, Is.Not.EqualTo(last));
                Assert.That(Math.Abs(n - last), Is.LessThanOrEqualTo(7));
                heard.Add(last = n);
            }
            Assert.That(heard, Is.EquivalentTo(tones.Notes));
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

        /// <summary>The user's rule (2026-12-22): a sound for something that lasts is exactly as long. The explosion and the Bell are one recording each, so their files must follow the data.</summary>
        [TestCase("blast", "combat", "explosionSeconds")] [TestCase("bell", "bell", "seconds")]
        public void ARecordingIsAsLongAsWhatItBelongsTo(string sound, string topic, string field)
        {
            var seen = Json.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "data", topic + ".json"))).Items[0][field].AsFloat();
            Assert.AreEqual(seen, Seconds(sound), .05f, "node art/sound/sounds.js " + sound);
        }

        /// <summary>How long a recording is.</summary>
        static float Seconds(string file)
        {
            var wav = System.IO.File.ReadAllBytes(System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "game", "Assets", "_Game", "Features", "Sound", "View", "Resources", "Sounds", file + ".wav"));
            return (wav.Length - 44) / (float)BitConverter.ToInt32(wav, 28);
        }
    }
}
