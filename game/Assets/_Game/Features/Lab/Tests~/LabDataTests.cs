using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Lab.Sim;
using NUnit.Framework;

namespace GD.Features.Lab.Tests
{
    /// <summary>The data files of the lab are read strictly: a misspelt field, a number out of range, an id that points nowhere, or files that do not fit each other are an error that says where.</summary>
    public class LabDataTests
    {
        static List<string> Problems(string file, string from, string to)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files[file], Does.Contain(from), "the test's text is not in data/" + file + ".json");
            files[file] = files[file].Replace(from, to);
            return DataSet.Check(files, FeatureList.Topics());
        }

        [Test]
        public void TheFilesLoadAndAreInTheGamesTopics()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That(LabFeature.Topics().Select(t => t.Name), Is.EqualTo(new[] { "labgases", "labmachines", "labrecipes", "labresearch", "labtuning", "labview" }));
            var plan = new LabPlan(AppSimTests.RepoData());
            Assert.That((plan.Gases, plan.Recipes, plan.Topics, plan.CollectorLevels, plan.MachineLevels, plan.MaxSlots), Is.EqualTo((4, 2, 8, 10, 5, 7)));
            Assert.That((plan.CrafterPercent, plan.DeskPercent, plan.QueuePerLevel), Is.EqualTo((85, 80, 1)));
        }

        [TestCase("labgases", "\"symbol\": \"H2\"", "\"symbol\": \"Hydrogen\"", "must be 1 to 3 characters")]
        [TestCase("labgases", "\"symbol\": \"H2\"", "\"simbol\": \"H2\"", "symbol is missing")]
        [TestCase("labview", "\"tilt\": 45", "\"tilt\": 75", "must be 0 to 60 degrees")]
        [TestCase("labview", "\"fov\": 40", "\"fov\": 120", "must be 10 to 90 degrees")]
        [TestCase("labview", "\"top\": 0.01", "\"top\": 0.9", "must be 0 to 0.5")]
        [TestCase("labview", "\"side\": -0.2", "\"side\": -0.9", "must be -0.5 to 0.3")]
        [TestCase("labview", "\"tankLamps\": 1.8", "\"tankLamps\": 18", "must be 0 to 5")]
        [TestCase("labview", "\"cone\": 34", "\"cone\": 0", "must be 1 to 170")]
        [TestCase("labview", "\"up\": 7.5", "\"up\": 25", "must be 1 to 20")]
        [TestCase("labgases", "\"opens\"", "\"opnes\"", "opens is missing")]
        [TestCase("labgases", "\"opens\": 1,", "\"opens\": 1, \"extra\": 5,", "unknown field")]
        [TestCase("labgases", "\"rate\": [60,", "\"rate\": [0,", "must be 1 to 100000")]
        [TestCase("labgases", "\"color\": \"#c8d0dc\"", "\"color\": \"grey\"", "must be #rrggbb")]
        [TestCase("labmachines", "\"timeFactor\": 0.85", "\"timeFactor\": 1.5", "must be above 0 and at most 1")]
        [TestCase("labrecipes", "\"helium\": 10", "\"argon\": 10", "points to labgases \"argon\"")]
        [TestCase("labrecipes", "\"minutes\": 2,", "\"minutes\": 0,", "must be 1 to 100000")]
        [TestCase("labrecipes", "\"hydrogen\": 40", "\"hydrogen\": 4.5", "must be a whole number")]
        [TestCase("labresearch", "\"from\": \"book\"", "\"from\": \"sky\"", "must be lab, book or drop")]
        [TestCase("labtuning", "\"queue\": 3", "\"queue\": 0", "queue")]
        [TestCase("labtuning", "\"collectorLevels\": 10", "\"collectorLevels\": 12", "collectorLevels")]
        [TestCase("labtuning", "\"machineLevels\": 5", "\"machineLevels\": 0", "machineLevels")]
        [TestCase("labtuning", "\"antimatter\": [0,", "\"antimatter\": [-1,", "must be 0 to 1000000")]
        [TestCase("labtuning", "50, 150]", "50]", "same number of entries")]
        [TestCase("labtuning", "\"lode\": [1250,", "\"coin\": [1250,", "lode is missing")]
        [TestCase("labtuning", "\"lode\": [1250,", "\"cost\": 1, \"lode\": [1250,", "unknown field")]
        [TestCase("labtuning", "29, 34]", "29]", "same number of entries")]
        public void AWrongFileIsAnErrorThatSaysWhere(string file, string from, string to, string says)
        {
            Assert.That(Problems(file, from, to), Has.Some.Contains(says).And.Some.Contains(file + ".json"));
        }

        [TestCase("labmachines", "\"id\": \"desk\"", "\"id\": \"table\"", "no machine \"desk\"")]
        [TestCase("labrecipes", "\"id\": \"cell\"", "\"id\": \"battery\"", "not something the lab can make")]
        [TestCase("labtuning", "\"haven\": 1,", "", "no \"haven\"")]
        [TestCase("labtuning", "\"frontier\": 1.2", "\"frontier\": 1.255", "whole number of percent")]
        [TestCase("labmachines", "\"holds\": [4, 10, 25, 50, 100]", "\"holds\": [4, 10, 25, 50]", "holds 4 numbers")]
        [TestCase("labgases", "9600, 13500]", "9600]", "rate")]
        [TestCase("labtuning", "\"queue\": 3", "\"queue\": 15", "grow to 19 jobs")]
        public void FilesThatDoNotFitEachOtherAreRefusedWhenTheLabIsMade(string file, string from, string to, string says)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files[file], Does.Contain(from), "the test's text is not in data/" + file + ".json");
            files[file] = files[file].Replace(from, to);
            var ex = Assert.Throws<DataException>(() => new LabPlan(DataSet.Load(files, FeatureList.Topics())));
            Assert.That(string.Join("\n", ex.Problems), Does.Contain(says));
        }

        /// <summary>Levels 6 to 10 of the collectors: from level 5 the rate grows 1.35 times and the tank 1.4 times a level (rounded to clean numbers), and every price of a step grows with it.</summary>
        [Test]
        public void LevelsSixToTenFollowTheCurveAndThePricesGrow()
        {
            var data = AppSimTests.RepoData();
            foreach (var gas in data.Get(Gas.Topic()))
                for (var i = 5; i < 10; i++)
                {
                    Assert.That(gas.Rate[i], Is.EqualTo(gas.Rate[4] * System.Math.Pow(1.35, i - 4)).Within(3).Percent, gas.Id + " rate of level " + (i + 1));
                    Assert.That(gas.Tank[i], Is.EqualTo(gas.Tank[4] * System.Math.Pow(1.4, i - 4)).Within(3).Percent, gas.Id + " tank of level " + (i + 1));
                }
            var table = LabTuning.Of(data).Upgrade;
            foreach (var list in new[] { table.Lode, table.Gas, table.Minutes, table.Level })
            {
                Assert.That(list, Has.Length.EqualTo(9));
                Assert.That(list, Is.Ordered.Ascending);
                Assert.That(list, Is.Unique);
            }
            Assert.That(table.Level, Is.EqualTo(new[] { 1, 5, 10, 20, 22, 24, 26, 29, 34 }), "the year plan reaches lab level 9 at player level 29 and level 10 at 34");
            Assert.That(table.Antimatter, Is.EqualTo(new[] { 0, 0, 0, 0, 0, 0, 0, 50, 150 }), "levels 9 and 10 cost Antimatter too");
        }

        /// <summary>An upgrade is paid out of a tank, so a step's gas must fit the tank of the level you pay at: otherwise a collector or a machine stops short of its top level for good (found by the first pace check).</summary>
        [Test]
        public void EveryUpgradeStepCanBePaidFromATankOfTheLevelBefore()
        {
            var data = AppSimTests.RepoData();
            var table = LabTuning.Of(data).Upgrade;
            foreach (var gas in data.Get(Gas.Topic()))
                for (var step = 0; step < table.Gas.Length; step++)
                    Assert.That(gas.Tank[step], Is.GreaterThanOrEqualTo(table.Gas[step]), $"{gas.Id}: the step to level {step + 2} costs {table.Gas[step]} but its level {step + 1} tank holds {gas.Tank[step]}");
        }
    }
}
