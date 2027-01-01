using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Achievements.Sim;
using GD.Features.Guide.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The pages of the cheat sheet (data/guide.json) over the whole of the data: short, without a typed number, every quote of something that exists; and what the pilot has met (<see cref="Met"/>).</summary>
    public class GuideTests
    {
        const int MostWords = 40;

        static IEnumerable<GuidePage> Pages() => AppSimTests.RepoData().Get(GuidePage.Topic());
        static List<GuideSheet> Sheets() => GuideFeature.Sheets(AppSimTests.RepoData());

        static List<string> Problems(string was, string now)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["guide"], Does.Contain(was));
            files["guide"] = files["guide"].Replace(was, now);
            return DataSet.Check(files, FeatureList.Topics());
        }

        [Test]
        public void NoTextHasATypedNumber()
        {
            var fields = new Regex("\"(name|text|word)\"\\s*:\\s*\"([^\"]*)\"");
            var texts = fields.Matches(AppSimTests.RepoFiles()["guide"]).Select(m => m.Groups[2].Value).ToList();
            Assert.That(texts, Has.Count.GreaterThan(100));
            foreach (var text in texts)
            {
                var own = text;
                while (Regex.IsMatch(own, @"\{[^{}]*\}")) own = Regex.Replace(own, @"\{[^{}]*\}", "");
                Assert.That(own.Any(char.IsDigit), Is.False, $"\"{text}\": quote the number from the data");
            }
        }

        [Test]
        public void EveryPageIsShortAndInAGroup()
        {
            var groups = GuideFeature.Groups(AppSimTests.RepoData()).Select(g => g.Id).ToList();
            foreach (var sheet in Sheets())
            {
                var words = string.Join(" ", new[] { sheet.Name, sheet.Text }.Concat(sheet.Marks.SelectMany(m => new[] { m.Word, m.Text }))).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                Assert.That(words, Is.LessThanOrEqualTo(MostWords), sheet.Id);
                Assert.That(groups, Does.Contain(sheet.Group), sheet.Id);
            }
            Assert.That(Sheets().Select(s => s.Id), Is.Unique);
            Assert.That(groups, Is.All.Matches<string>(g => Sheets().Any(s => s.Group == g)), "a group with no page");
        }

        [Test]
        public void AQuoteOfSomethingThatDoesNotExistIsAProblemOfTheData()
        {
            Assert.That(Problems("combat.default.shieldPause", "combat.default.shieldNap"), Has.Some.Contains("there is no \"shieldNap\" in combat.default"));
            Assert.That(Problems("{missions.past-mars.name}", "{missions.past-venus.name}"), Has.Some.Contains("past-venus"));
            Assert.That(Problems("\"group\": \"fight\"", "\"group\": \"peace\""), Has.Some.Contains("peace"));
            Assert.That(Problems("\"draw\": \"bars\"", "\"draw\": \"pubs\""), Has.Some.Contains("pubs"));
        }

        [Test]
        public void EveryEntryMakesItsPages()
        {
            foreach (var page in Pages().Where(p => p.Group != null)) Assert.That(page.Sheets, Is.Not.Empty, page.Id + ": it quotes a topic or a field that is not there");
            var data = AppSimTests.RepoData();
            foreach (var mark in Sheets().SelectMany(s => s.Marks).Where(m => m.Met != null))
            {
                var at = mark.Met.Split('/');
                Assert.That(data.Ids(at[0]), Does.Contain(at[1]), mark.Met);
            }
        }

        [Test]
        public void AFeatureCanGoWithoutBreakingTheSheet()
        {
            var files = AppSimTests.RepoFiles();
            files.Remove("zones");
            Assert.That(DataSet.Check(files, FeatureList.Topics()).Where(p => p.StartsWith("guide.json")), Is.Empty, "its pages are only left out");
        }

        [Test]
        public void TextsAreFilledFromTheData()
        {
            var files = AppSimTests.RepoFiles();
            files["combat"] = files["combat"].Replace("\"shieldPause\": 5", "\"shieldPause\": 7");
            var bars = GuideFeature.Sheets(DataSet.Load(files, FeatureList.Topics())).Single(s => s.Id == "bars");
            Assert.That(bars.Text, Does.Contain("7 seconds"));
            Assert.That(Sheets().Single(s => s.Id == "shots").Marks.Select(m => m.Text), Has.Some.EqualTo("120 % damage"));
            Assert.That((Quotes.Number(1000f), Quotes.Number(0.5f), Quotes.Number(50f)), Is.EqualTo(("1 000", "0.5", "50")));
        }

        [Test]
        public void EveryOreModuleZoneAndRuleHasItsPage()
        {
            var data = AppSimTests.RepoData();
            var ids = Sheets().Select(s => s.Id).ToList();
            foreach (var ore in data.Get(Resource.Topic()).Where(r => r.Src == Resource.Asteroid)) Assert.That(ids, Does.Contain("ores." + ore.Id));
            foreach (var module in data.Get(ModuleKind.Topic()))
            {
                Assert.That(ids, Does.Contain("modules." + module.Id));
                Assert.That(module.Out.Keys.Any(k => GuideFeature.Words(data, "gives-" + k) != null), Is.True, module.Id + ": no words for what it gives (guide.json gives-...)");
            }
            foreach (var zone in data.Ids("zones")) Assert.That(ids, Does.Contain("zones." + zone));
            foreach (var rule in data.Ids("systemrules")) Assert.That(ids, Does.Contain("rules." + rule));
        }

        [Test]
        public void ANewPilotHasMetOnlyWhatIsAtHome()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(2);
            var met = new Met(data, "sol");
            bool Knows(string topic, string id) => met.Knows(sim, player, topic, id);
            Assert.That((Knows("resources", "iron"), Knows("resources", "cobalt"), Knows("resources", "nexium")), Is.EqualTo((true, false, false)));
            Assert.That((Knows("modules", "shield"), Knows("modules", "pickup"), Knows("modules", "prism"), Knows("modules", "cloak")), Is.EqualTo((true, true, false, false)), "what it owns and what Earth sells");
            Assert.That((Knows("zones", "frontier"), Knows("zones", "void"), Knows("systemrules", "dark")), Is.EqualTo((true, false, false)));
            Assert.That((Knows("keys", "boost1"), Knows("keys", "boost2")), Is.EqualTo((true, false)));
            Assert.That(met.Systems(sim, player, "resources", "iron").Select(s => s.Name), Is.EqualTo(new[] { "Sol" }));
        }

        [Test]
        public void WhatASaveSawIsMet()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            sim.Step(2);
            ref var seen = ref sim.World.Find<Achieved>().Get(player);
            seen.Sets[Array.IndexOf(seen.Ids, "emberstars")] |= 1 << Charted.PlaceOf(data, "kilns", out var counter);
            seen.Sets[Array.IndexOf(seen.Ids, "minerals")] |= 1 << 9;
            Assert.That(counter, Is.EqualTo("emberstars"));
            var save = GameSave.Capture(sim, player, new SaveData(), 0);
            var again = NewGame.Create(1, data, out player, save, 0);
            var met = new Met(data, "sol");
            Assert.That(met.Knows(again, player, "systemrules", "heat"), Is.True, "the Kilns are hot");
            Assert.That(met.Knows(again, player, "keys", "boost2"), Is.True, "sold there");
            Assert.That(met.Knows(again, player, "resources", "aurelite"), Is.True, "it lies there");
            Assert.That(met.Knows(again, player, "resources", "nexium"), Is.True, "it was aboard once");
            Assert.That(met.Knows(again, player, "resources", "pyrax"), Is.False);
            Locker.Of(again.World, player).Items.Add("shield", 3, 1);
            Assert.That(met.MarkOf(again, player, "shield"), Is.EqualTo(3), "the best one owned");
        }
    }
}
