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
        public void TheDataHasTheDesignsSixKindsAndTwentyAchievementsEachWithACounter()
        {
            var data = AppSimTests.RepoData();
            Assert.That(data.Get(AchievementKind.Topic()).Select(k => k.Id), Is.EqualTo(new[] { "mining", "fight", "fleet", "travel", "missions", "history" }));
            var list = data.Get(Achievement.Topic());
            Assert.That(list.Count, Is.EqualTo(20));
            var counters = data.Get(Counter.Topic()).Select(c => c.Id).ToList();
            foreach (var a in list) Assert.That(counters, Does.Contain(a.Counter), a.Id);
            foreach (var k in data.Get(AchievementKind.Topic())) Assert.That(list.Count(a => a.Kind == k.Id), Is.LessThanOrEqualTo(6), $"{k.Name}: its side of the honeycomb holds six");
        }

        [Test]
        public void TheSaveHasRoomForEveryAchievementAndCounterOfTheData()
        {
            var data = AppSimTests.RepoData();
            Assert.That(data.Get(Achievement.Topic()).Count, Is.LessThanOrEqualTo(AchievementsSave.MaxGot), "raise AchievementsSave.MaxGot (and look at SaveSizeTests) before adding more achievements");
            Assert.That(data.Get(Counter.Topic()).Count, Is.LessThanOrEqualTo(AchievementsSave.MaxCounts), "raise AchievementsSave.MaxCounts before adding more counters");
        }

        [Test]
        public void AnEventTheDataNamesCountsAndTheGoalEarnsTheAchievementOnce()
        {
            var sim = Game(out var maker, out var player);
            var unlocked = 0;
            for (int i = 0; i < 3; i++)
            {
                maker.Next = new Event("ore.taken", player, 6, value: 105);
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == AchievementsFeature.Unlocked) unlocked++;
            }
            Assert.That(Count(sim, player, "rocks"), Is.EqualTo(3), "one per rock, not per piece");
            Assert.That(Got(sim, player, "rock1"), Is.True);
            Assert.That(unlocked, Is.EqualTo(1), "announced once");
            Assert.That(sim.World.Find<Achieved>().Get(player).Total, Is.EqualTo(1));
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
            Assert.That(Got(sim, player, "death1"), Is.True, "Good morning");
            maker.Next = new Event("ship.destroyed", player, 0);   // the player's own end is not a kill
            sim.Step();
            Assert.That(Count(sim, player, "kills"), Is.Zero);
            maker.Next = new Event("ship.destroyed", 99, 14);   // a pilot (not a ship of the player) destroyed
            sim.Step();
            Assert.That(Count(sim, player, "kills"), Is.EqualTo(1));
            Assert.That(Got(sim, player, "kill1"), Is.True);
        }

        [Test]
        public void CoinsEarnedAddUpFromSalesAndContractsAndMissions()
        {
            var sim = Game(out var maker, out var player);
            foreach (var (type, coins) in new[] { ("cargo.sold", 400), ("contract.done", 600), ("mission.done", 1000) })
            {
                maker.Next = new Event(type, player, coins, value: 7);
                sim.Step();
            }
            Assert.That(Count(sim, player, "earned"), Is.EqualTo(2000));
            Assert.That(Count(sim, player, "contracts"), Is.EqualTo(1));
            maker.Next = new Event("cargo.sold", player, 998_000);
            sim.Step();
            Assert.That(Got(sim, player, "coins1m"), Is.True, "Paid in full");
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
        public void TheSaveKeepsWhatWasEarnedAndCountedAndDropsWhatTheDataDoesNotKnow()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out var player);
            var save = new SaveData();
            save.Achievements.Got.AddRange(new[] { "rock1", "gone-since" });
            save.Achievements.Counts.AddRange(new[] { new SavedCount("rocks", 40), new SavedCount("gone-too", 5) });
            sim = NewGame.Create(1, data, out player, save, 0);
            Assert.That(Count(sim, player, "rocks"), Is.EqualTo(40));
            Assert.That(Got(sim, player, "rock1"), Is.True);
            var back = GameSave.Capture(sim, player, save, 0).Achievements;
            Assert.That(back.Got, Is.EqualTo(new[] { "rock1" }), "an id the data has dropped is gone");
            Assert.That(back.Counts.Select(c => (c.Id, c.N)), Is.EqualTo(new[] { ("rocks", 40) }));
        }
    }
}
