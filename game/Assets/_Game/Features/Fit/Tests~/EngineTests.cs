using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>Speed comes only from engines (decisions 2026-12-19, docs/design/01-ship.md): thrust of the fitted engines ÷ the class's mass, thrust growing by its own factors 1 / 1.2 / 1.4 / 1.7 per mark.</summary>
    public class EngineTests
    {
        static FitRules Rules() => new FitRules(AppSimTests.RepoData());

        static List<Placed> Engines(FitRules rules, string ship, int mark, int count = -1)
        {
            var s = rules.Ship(ship).Shape;
            var all = new List<Placed>();
            for (int e = 0; e < (count < 0 ? s.Engines : count); e++) all.Add(new Placed("thruster", mark, s.Inner + e));
            return all;
        }

        [Test]
        public void AnEmptyShipHasNoSpeedAndOneEngineOfSeveralSlotsGivesItsShare()
        {
            var rules = Rules();
            foreach (var s in AppSimTests.RepoData().Get(Ships.Topic())) Assert.That(rules.Report(s.Id, new List<Placed>()).Stats.Speed, Is.EqualTo(0f), s.Id);
            Assert.That(rules.Report("mids", Engines(rules, "mids", 1, 1)).Stats.Speed, Is.EqualTo(640f / 12f).Within(1e-3), "one of the Mid Speed's four slots: a quarter of its 213");
            Assert.That(rules.Report("mids", Engines(rules, "mids", 1, 2)).Stats.Speed, Is.EqualTo(2 * 640f / 12f).Within(1e-3));
        }

        [Test]
        public void ThrustGrowsByItsOwnFactorsPerMarkAndNoOtherModuleChanges()
        {
            var rules = Rules();
            var thruster = rules.Module("thruster");
            Assert.That(thruster.Factors, Is.EqualTo(new[] { 1f, 1.2f, 1.4f, 1.7f }));
            for (int m = 1; m <= 4; m++) Assert.That(rules.MarkOf(m).FactorFor(thruster), Is.EqualTo(thruster.Factors[m - 1]));
            Assert.That(new[] { 1, 2, 3, 4 }.Select(m => rules.Report("nano", Engines(rules, "nano", m)).Stats.Speed), Is.EqualTo(new[] { 160f, 192f, 224f, 272f }).Within(1e-3));
            foreach (var other in rules.Modules)
                if (!new[] { "thruster", "laser", "prism", "spinner", "silkcargo", "lightless", "budding", "vault", "ledger", "echo", "drift", "muffler", "bell" }.Contains(other.Id)) Assert.That(other.Factors, Is.Null, other.Id + " keeps the general factor of its mark (data/marks.json)");
            Assert.That(rules.MarkOf(4).FactorFor(rules.Module("shard")), Is.EqualTo(3.2f), "a Shard Laser still grows x3.2 at M4");
        }

        // The same table as tools/ship-rules.test.js (the JS rules and these agree): speed at M1 and M4 with an engine in every slot.
        static readonly (string id, float m1, float m4)[] Table =
        {
            ("nano", 160f, 272f), ("micro", 170.21f, 289.36f), ("mili", 179.78f, 305.62f), ("mids", 213.33f, 362.67f), ("midt", 129.95f, 220.91f), ("bigs", 240f, 408f),
            ("bigt", 113.78f, 193.42f), ("max", 189.63f, 322.37f), ("maxs", 281.32f, 478.24f), ("maxf", 220.69f, 375.17f), ("maxt", 100f, 170f),
        };

        [Test]
        public void TheElevenClassesRunAtTheSpeedsOfTheJsRulesAndTheMostTheFullBarMeans()
        {
            var rules = Rules();
            foreach (var (id, m1, m4) in Table)
            {
                Assert.That(rules.Report(id, Engines(rules, id, 1)).Stats.Speed, Is.EqualTo(m1).Within(0.1f), id + " M1");
                Assert.That(rules.Report(id, Engines(rules, id, 4)).Stats.Speed, Is.EqualTo(m4).Within(0.1f), id + " M4");
                Assert.That(FitLimits.Most(rules, id).Stats.Speed, Is.EqualTo(m4).Within(0.1f), id + ": the full bar is every engine slot at M4");
            }
        }

        [Test]
        public void WhatAnNpcFliesAtIsANumberOfItsOwnSoThePlayersSpeedsMoveNobodyElse()
        {
            var speeds = new ShipSpeeds(AppSimTests.RepoData());
            foreach (var (id, pixels) in new[] { ("nano", 160f), ("micro", 139.13f), ("mili", 123.08f), ("mids", 213.33f), ("midt", 104.92f), ("bigs", 240f), ("bigt", 94.81f), ("max", 108.94f), ("maxs", 281.32f), ("maxf", 144.63f), ("maxt", 80f) })
                Assert.That(speeds.Pixels(id), Is.EqualTo(pixels).Within(0.1f), id);
        }

        [Test]
        public void FactorsAreRangeCheckedOneNumberPerMarkFirstOneNeverFalling()
        {
            const string good = "\"factors\":[1,1.2,1.4,1.7]";
            var files = AppSimTests.RepoFiles();
            Assert.That(files["modules"], Does.Contain(good));
            foreach (var (bad, says) in new[] { ("\"factors\":[1.1,1.2,1.4,1.7]", "must be 1"), ("\"factors\":[1,1.4,1.2,1.7]", "at least the mark before"), ("\"factors\":[1,1.2,1.4,101]", "at most 100"), ("\"factors\":[]", "one for each mark") })
            {
                files["modules"] = AppSimTests.RepoFiles()["modules"].Replace(good, bad);
                Assert.That(DataSet.Check(files, GD.App.Sim.FeatureList.Topics()), Has.Some.Contains("modules.json").And.Some.Contains(says), bad);
            }
            files["modules"] = AppSimTests.RepoFiles()["modules"].Replace(good, "\"factors\":[1,1.2,1.4]");   // three numbers for four marks
            Assert.That(() => new FitRules(DataSet.Load(files, GD.App.Sim.FeatureList.Topics())), Throws.TypeOf<DataException>().With.Message.Contains("3 factors, but there are 4 marks"));
        }

        [Test]
        public void ARunOfTheBatteryFloorStillLeavesTheNanoSpeed()
        {
            var rules = Rules();
            Assert.That(rules.Tuning.MinPower * rules.Report("nano", Engines(rules, "nano", 1)).Stats.Speed, Is.EqualTo(40f).Within(1e-3), "the lowest the data's floor can make a Nano at M1: 40, never 0");
        }
    }
}
