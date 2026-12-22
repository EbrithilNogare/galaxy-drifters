using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GD.App.Sim;
using GD.App.Sim.Tests;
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
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name.StartsWith("GD.")))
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
    }
}
