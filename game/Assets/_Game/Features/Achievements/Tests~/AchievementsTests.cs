using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Achievements.Sim;
using NUnit.Framework;

namespace GD.Features.Achievements.Tests
{
    /// <summary>Achievements: numbers counted from the events data/achcounts.json names, goals from data/achievements.json, the save. Built on its own (no other feature): the events are made by hand.</summary>
    public class AchievementsTests
    {
        sealed class Maker : ISystem
        {
            public Event? Next;
            public void Tick(Simulation sim) { if (Next.HasValue) { sim.Emit(Next.Value); Next = null; } }
        }

        static Simulation Game(out Maker maker, out int player)
        {
            maker = new Maker();
            var sim = new Simulation(1, maker, new AchievementsSystem(AppSimTests.RepoData()));
            player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            return sim;
        }

        static int Count(Simulation sim, int player, string counter) => sim.World.Find<Achieved>().Get(player).Counts[System.Array.IndexOf(sim.World.Find<Achieved>().Get(player).Ids, counter)];

        static bool Got(Simulation sim, int player, string id)
        {
            var list = AppSimTests.RepoData().Get(Achievement.Topic());
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return sim.World.Find<Achieved>().Get(player).Got[i];
            throw new System.ArgumentException(id);
        }

        [Test]
        public void TheDataHasTheDesignsSixKindsAndTwentySixAchievementsEachWithACounter()
        {
            var data = AppSimTests.RepoData();
            Assert.That(data.Get(AchievementKind.Topic()).Select(k => k.Id), Is.EqualTo(new[] { "mining", "fight", "fleet", "travel", "missions", "history" }));
            var list = data.Get(Achievement.Topic());
            Assert.That(list.Count, Is.EqualTo(26));
            var counters = data.Get(Counter.Topic()).Select(c => c.Id).ToList();
            foreach (var a in list) Assert.That(counters, Does.Contain(a.Counter), a.Id);
            foreach (var k in data.Get(AchievementKind.Topic())) Assert.That(list.Count(a => a.Kind == k.Id), Is.GreaterThan(0), $"{k.Name}: a dial with nothing under it");
        }

        [Test]
        public void TheSaveHasRoomForEveryAchievementAndCounterOfTheData()
        {
            var data = AppSimTests.RepoData();
            Assert.That(data.Get(Achievement.Topic()).Count + data.Get(AchievementKind.Topic()).Count, Is.LessThanOrEqualTo(AchievementsSave.MaxGot), "raise AchievementsSave.MaxGot (look at SaveSizeTests, and raise the save's version with it: an older game refuses a longer list) before adding more achievements");
            Assert.That(data.Get(Counter.Topic()).Count, Is.LessThanOrEqualTo(AchievementsSave.MaxCounts), "raise AchievementsSave.MaxCounts before adding more counters");
        }

        [Test]
        public void AnEventTheDataNamesCountsAndTheGoalEarnsTheAchievementOnce()
        {
            var sim = Game(out var maker, out var player);
            var unlocked = 0;
            for (int i = 0; i < 3; i++)
            {
                maker.Next = new Event("jump.done", player, 6, value: 105);
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == AchievementsFeature.Unlocked) unlocked++;
            }
            Assert.That(Count(sim, player, "jumps"), Is.EqualTo(3), "one an event, not its value");
            Assert.That(Got(sim, player, "jump1"), Is.True);
            Assert.That(unlocked, Is.EqualTo(1), "announced once");
            Assert.That(sim.World.Find<Achieved>().Get(player).Total, Is.EqualTo(1));
        }

        [Test]
        public void TheCounterAddedToLastIsRememberedForTheScreenToOpenOnItsKind()
        {
            var sim = Game(out var maker, out var player);
            sim.Step(2);
            var a = sim.World.Find<Achieved>().Get(player);
            Assert.That(a.Touched, Is.EqualTo(-1), "nothing counted yet");
            maker.Next = new Event("ore.taken", player, 6, value: 105);
            sim.Step();
            a = sim.World.Find<Achieved>().Get(player);
            Assert.That(a.Ids[a.Touched], Is.EqualTo("rocks"));
        }

        [Test]
        public void AnEventTheDataDoesNotNameCountsNothing()
        {
            var sim = Game(out var maker, out var player);
            maker.Next = new Event("something.else", player);
            sim.Step(2);
            Assert.That(sim.World.Find<Achieved>().Get(player).Counts.Sum(), Is.Zero);
        }

        [Test]
        public void ADeathIsCountedForTheShipAndAKillForThePlayerWhenSomethingElseDies()
        {
            var sim = Game(out var maker, out var player);
            maker.Next = new Event("ship.lost", player);
            sim.Step();
            Assert.That((Count(sim, player, "deaths"), Count(sim, player, "kills")), Is.EqualTo((1, 0)));
            maker.Next = new Event("ship.destroyed", player, 0);   // the player's own end is not a kill
            sim.Step();
            Assert.That(Count(sim, player, "kills"), Is.Zero);
            maker.Next = new Event("ship.destroyed", 99, 14);   // a pilot (not a ship of the player) destroyed
            sim.Step();
            Assert.That(Count(sim, player, "kills"), Is.EqualTo(1));
        }

        [Test]
        public void LodeEarnedAddUpFromSalesAndContractsAndMissions()
        {
            var sim = Game(out var maker, out var player);
            foreach (var (type, lode) in new[] { ("cargo.sold", 400), ("contract.done", 600), ("mission.done", 1000) })
            {
                maker.Next = new Event(type, player, lode, value: 7);
                sim.Step();
            }
            Assert.That(Count(sim, player, "earned"), Is.EqualTo(2000));
            Assert.That(Count(sim, player, "contracts"), Is.EqualTo(1));
        }

        [Test]
        public void AnAchievementEarnedInAVersionFiveSaveStaysEarnedThoughItAsksMoreNowAndPopsUpNothingNew()
        {
            // Prospector asked for 1 000 rocks then and 10 000 now: who had it keeps it; the ones the list dropped (2026-12-30) stay in the save, unseen
            var dir = new System.IO.DirectoryInfo(NUnit.Framework.TestContext.CurrentContext.TestDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "tests", "saves", "v5-achievements.json"));
            Assert.That(text, Does.Contain("\"got\":\"rock1 kill1\""));
            text = text.Replace("\"got\":\"rock1 kill1\",\"n\":\"deaths 2,kills 1,rocks 12\"", "\"got\":\"rock1 kill1 rock1k\",\"n\":\"deaths 2,kills 1,rocks 1012\"");
            var save = Save.Read(text, GameSave.Rules(AppSimTests.RepoData()));
            Assert.That(save.Achievements.Got, Does.Contain("rock1k"), "the upgrade left the id as it was");
            var sim = new Simulation(1, new AchievementsSystem(AppSimTests.RepoData()));
            var player = sim.World.Create();
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            GameSave.Apply(sim, player, save, 0);
            var paid = AppSimTests.RepoData().Get(Achievement.Topic()).ToList().FindIndex(x => x.Id == "rock1k");
            var unlocked = 0;
            for (int i = 0; i < 5; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == AchievementsFeature.Unlocked && e.Other == paid) unlocked++; }
            Assert.That(Got(sim, player, "rock1k"), Is.True, "still earned");
            Assert.That(unlocked, Is.EqualTo(0), "no popup for it: it was earned already");
            Assert.That(GameSave.Capture(sim, player, save, 0).Achievements.Got, Does.Contain("rock1k").And.Contain("rock1"), "and it is saved again; what the game does not know is carried on");
        }

        [Test]
        public void ACounterNothingFeedsYetStaysAtZero()
        {
            var sim = Game(out _, out var player);
            sim.Step(30);
            Assert.That(Count(sim, player, "jumps"), Is.Zero);
            Assert.That(Got(sim, player, "jump1"), Is.False);
        }

        [Test]
        public void TheSaveKeepsWhatWasEarnedAndCountedAndCarriesOnWhatTheDataDoesNotKnow()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            var save = new SaveData();
            save.Achievements.Got.AddRange(new[] { "rock1k", "gone-since" });
            save.Achievements.Counts.AddRange(new[] { new SavedCount("rocks", 40), new SavedCount("gone-too", 5) });
            sim = NewGame.Create(1, data, out player, save, 0);
            Assert.That(Count(sim, player, "rocks"), Is.EqualTo(40));
            Assert.That(Got(sim, player, "rock1k"), Is.True);
            var back = GameSave.Capture(sim, player, save, 0).Achievements;
            Assert.That(back.Got, Is.EqualTo(new[] { "rock1k", "gone-since" }), "an id from another version is not lost");
            Assert.That(back.Counts.Select(c => (c.Id, c.N)), Is.EqualTo(new[] { ("rocks", 40), ("gone-too", 5) }));
        }

        [Test]
        public void ASaveFullOfUnknownAchievementsStillWritesAndNeverPushesOutAKnownOne()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData();
            for (var i = 0; i < AchievementsSave.MaxGot; i++) save.Achievements.Got.Add("new-" + i);
            for (var i = 0; i < AchievementsSave.MaxCounts - 1; i++) save.Achievements.Counts.Add(new SavedCount("n-" + i, 1));
            save.Achievements.Counts.Add(new SavedCount("rocks", 10_000));   // the goal of rock1k: earned in the first tick
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(2);
            var into = GameSave.Capture(sim, player, save, 0);
            Assert.That(into.Achievements.Got.Count, Is.EqualTo(AchievementsSave.MaxGot));
            Assert.That(into.Achievements.Counts.Count, Is.EqualTo(AchievementsSave.MaxCounts));
            Assert.That((into.Achievements.Got[0], into.Achievements.Counts[0].Id), Is.EqualTo(("rock1k", "rocks")), "what the game knows goes first");
            Assert.DoesNotThrow(() => Save.Write(into, GameSave.Rules(data)));
        }

        [Test]
        public void ASetCountsEachOfItsThingsOnceAndTheSaveKnowsWhichOnes()
        {
            var sim = Game(out var maker, out var player);
            foreach (var boss in new[] { "oru", "hive", "oru" }) { maker.Next = new Event("boss.killed:" + boss, player, 9); sim.Step(); }
            Assert.That(Count(sim, player, "bossnames"), Is.EqualTo(2), "the same boss twice is one");
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            var save = GameSave.Capture(sim, player, null, 0);
            var maker2 = new Maker();
            var again = new Simulation(1, maker2, new AchievementsSystem(AppSimTests.RepoData()));
            var ship = again.World.Create();
            again.World.Ships.Set(ship, new Ship { Class = "nano" });
            again.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            GameSave.Apply(again, ship, save, 0);
            Assert.That(Count(again, ship, "bossnames"), Is.EqualTo(2));
            maker2.Next = new Event("boss.killed:hive", ship, 9); again.Step();
            Assert.That(Count(again, ship, "bossnames"), Is.EqualTo(2), "still known after a load");
            maker2.Next = new Event("boss.killed:quiet", ship, 9); again.Step();
            Assert.That(Count(again, ship, "bossnames"), Is.EqualTo(3));
        }
    }
}
