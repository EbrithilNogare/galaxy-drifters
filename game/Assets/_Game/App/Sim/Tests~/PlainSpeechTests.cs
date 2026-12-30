using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The big skill Plain speech (docs/design/08-progress.md → Skills): an alien whose language the pilot knows warns three times as long before it attacks, and says so. Without the skill, without the language, or against a ship nobody can read, nothing changes.</summary>
    public class PlainSpeechTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static Foe Kind(string id) => Data.Get(Foe.Topic()).Single(f => f.Id == id);
        static CombatTuning Tuning => CombatTuning.Of(Data);

        /// <summary>The seconds from the first moment a foe of that kind is alert until it attacks a ship that stands before it.</summary>
        static float Beat(string system, string foe, bool skill, params string[] languages)
        {
            var save = new SaveData { System = system, Lab = new LabSave() };
            save.Lab.Done.AddRange(languages);
            if (skill) save.Skills.Learned.Add("plain-speech");
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(3);
            var fighters = sim.World.Find<Fighter>();
            var one = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == foe && !sim.World.Npcs.Get(id).Friendly && fighters.Has(id));
            int from = -1;
            for (int i = 0; i < 20 * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(one).Pos + new Vec2(8f, 0f));
                fighters.Get(player).Hp = 1e6f;
                sim.Step();
                if (from < 0 && fighters.Get(one).Alert > 0) from = i;
                if (fighters.Get(one).Angry) return from < 0 ? 0f : (i - from) / (float)Simulation.TickRate;
            }
            throw new AssertionException($"{foe} never attacked");
        }

        [TestCase("trikk", "krett_warship", "krett")]
        [TestCase("lohun", "oolm_warship", "oolm")]
        public void WhoIsUnderstoodWarnsThreeTimesAsLong(string system, string foe, string race)
        {
            var usual = Beat(system, foe, false, race);
            Assert.That(usual, Is.EqualTo(Tuning.AlertSeconds).Within(.1f));
            Assert.That(Beat(system, foe, true, race), Is.EqualTo(usual * 3f).Within(.1f));
            Assert.That(Beat(system, foe, true), Is.EqualTo(usual).Within(.1f), "the skill without the language");
        }

        [Test]
        public void NobodyReadsTheWakeful() => Assert.That(Beat("sieve", "mili", true, "krett", "wenna", "oolm", "tesk"), Is.EqualTo(Tuning.AlertSeconds).Within(.1f));

        [Test]
        public void EveryAlienWithALanguageHasItsPeopleAndTheWarriorsHaveWords()
        {
            var races = Data.Get(BookRace.Topic()).Select(b => b.Id).ToArray();
            foreach (var f in Data.Get(Foe.Topic()))
            {
                var of = races.FirstOrDefault(r => f.Id.StartsWith(r + "_", StringComparison.Ordinal));
                if (of != null) Assert.That(f.Race, Is.EqualTo(of), f.Id);
                if (f.Race != null) Assert.That(races, Does.Contain(f.Race), f.Id);
                if (f.Race != null && (f.Id.EndsWith("_scout", StringComparison.Ordinal) || f.Id.EndsWith("_warship", StringComparison.Ordinal) || f.Boss)) Assert.That(f.Warns, Is.Not.Null.And.Not.Contain("!"), f.Id);
            }
            Assert.That((Kind("umbra_scout").Race, Kind("hush_scout").Race, Kind("mili").Race), Is.EqualTo(((string)null, (string)null, (string)null)));
            Assert.That(Data.Get(GD.Features.Skills.Sim.Skill.Topic()).Single(s => s.Id == "plain-speech").Says, Does.Contain($"{Tuning.WarnTimes:0} times"), "the words say the number of data/combat.json");
        }
    }
}
