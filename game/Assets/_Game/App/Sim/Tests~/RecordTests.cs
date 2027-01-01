using System.Linq;
using GD.Core.Sim;
using GD.Features.Achievements.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The player's record in the whole game (card #491): what the features say about themselves (<see cref="ITallies"/>) reaches the achievements, and a whole kind gives its paint.</summary>
    public class RecordTests
    {
        static int Count(Simulation sim, int player, string counter) => sim.World.Find<Achieved>().Get(player).Counts[System.Array.IndexOf(sim.World.Find<Achieved>().Get(player).Ids, counter)];

        static bool Got(Simulation sim, int player, string id) => sim.World.Find<Achieved>().Get(player).Got[AppSimTests.RepoData().Get(Achievement.Topic()).ToList().FindIndex(a => a.Id == id)];

        [Test]
        public void EveryBossOfTheDataIsInTheSetAndTheGoalsFitTheGame()
        {
            var data = AppSimTests.RepoData();
            var bosses = data.Get(GD.Features.Combat.Sim.Foe.Topic()).Where(f => f.Boss).Select(f => GD.Features.Combat.Sim.Combat.KilledOf(f.Id)).ToArray();
            Assert.That(data.Get(Counter.Topic()).First(c => c.Id == "bossnames").Events, Is.EquivalentTo(bosses));
            int Goal(string id) => data.Get(Achievement.Topic()).First(a => a.Id == id).Goal;
            var chart = data.Get(GD.Features.Map.Sim.StarNode.Topic());
            Assert.That(Goal("boss8"), Is.EqualTo(bosses.Length));
            Assert.That(Goal("milky9"), Is.EqualTo(chart.Count(n => n.Galaxy == "milky")));
            Assert.That(Goal("ember9"), Is.EqualTo(chart.Count(n => n.Galaxy == "ember")));
            Assert.That(Goal("shroud7"), Is.EqualTo(chart.Count(n => n.Galaxy == "shroud")));
            Assert.That(Goal("stars"), Is.EqualTo(chart.Count));
            Assert.That(chart.Count(n => n.Galaxy == "milky"), Is.LessThanOrEqualTo(Counter.MostOfSet));
            Assert.That(Goal("ship11"), Is.EqualTo(data.Get(Ships.Topic()).Count));
            Assert.That(Goal("ores"), Is.EqualTo(data.Get(Resource.Topic()).Count(r => r.Src == Resource.Asteroid)));
        }

        /// <summary>What the game owns is read from its systems, so what an old save holds counts at once.</summary>
        [Test]
        public void ShipsModulesMineralsSystemsAndHistoryCountFromWhatTheSaveHolds()
        {
            var data = AppSimTests.RepoData();
            NewGame.Create(1, data, out var player);
            var save = AppSimTests.WithCargo(new SaveData());
            save.Ships.Add(new OwnedShip { Id = "micro" }); save.Ships.Add(new OwnedShip { Id = "mili" });
            save.Stock.Add(new Stocked("shield", 4, 1));
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 3);
            sim.World.Find<Hold>().Get(player).Items.Add("copper", 3);
            sim.Step(2 * Simulation.TickRate);
            foreach (var (counter, n) in new[] { ("ships", 3), ("m4", 1), ("minerals", 2), ("milkystars", 1), ("stars", 1), ("galaxies", 1) }) Assert.That(Count(sim, player, counter), Is.EqualTo(n), counter);
            Assert.That(Got(sim, player, "ship3") && Got(sim, player, "m4"), Is.True);
            Assert.That(Got(sim, player, "full"), Is.False, "the start kit's ship comes full");
            Assert.That(Got(sim, player, "hold"), Is.False);
            ref var hold = ref sim.World.Find<Hold>().Get(player);
            hold.Items.Add("iron", hold.Capacity + 50 - hold.Items.Total);
            sim.Step(Simulation.TickRate);
            Assert.That(Got(sim, player, "hold"), Is.False, "more than fits is what a vault saved of a lost ship");
            hold = ref sim.World.Find<Hold>().Get(player);
            hold.Items.Add("iron", -50);
            sim.Step(Simulation.TickRate);
            Assert.That(Got(sim, player, "hold"), Is.True, "full to the last piece");
        }

        [Test]
        public void ABoughtShipFilledTheMilkyWaysChapterAndALanguageCountToo()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData { Flying = "micro" };
            save.Ships.Add(new OwnedShip { Id = "micro" });
            var rules = new GD.Features.Fit.Sim.FitRules(data);
            var shape = rules.Ship("micro").Shape;
            var stock = new ModuleStock();
            var fitting = new System.Collections.Generic.List<Placed>();
            foreach (var m in data.Get(ModuleKind.Topic())) if (m.Price > 0) stock.Add(m.Id, 1, 12);
            for (int cell = 0; cell < shape.Inner + shape.Engines + shape.Outer; cell++)
                foreach (var m in data.Get(ModuleKind.Topic()))
                    if (rules.At(shape, fitting, cell) < 0 && m.Price > 0) rules.Put(shape, stock, fitting, new Placed(m.Id, 1, cell));
            for (int i = 0; i < stock.Entries; i++) save.Stock.Add(stock.At(i));
            save.Setups.Add(new ShipSetup { Ship = "micro", Fitting = fitting });
            var chapter = data.Get(GD.Features.Missions.Sim.MainMission.Topic()).Where(m => m.Chapter == "Milky Way").Select(m => m.Id).ToList();
            save.Missions.Done.AddRange(chapter);
            save.Lab.Done.Add("krett");
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(2 * Simulation.TickRate);
            Assert.That(Count(sim, player, "fullship"), Is.EqualTo(1), "every place of the Micro has a module");
            Assert.That(Count(sim, player, "learned"), Is.GreaterThanOrEqualTo(chapter.Count));
            Assert.That(Count(sim, player, "chapters"), Is.EqualTo(1));
            Assert.That(Count(sim, player, "languages"), Is.EqualTo(1));
            foreach (var id in new[] { "full", "chapter1", "learn5", "word1" }) Assert.That(Got(sim, player, id), Is.True, id);
        }

        [Test]
        public void AKindWhoseEveryAchievementIsEarnedSaysSoOnceAndStaysFull()
        {
            var data = AppSimTests.RepoData();
            var save = new SaveData();
            save.Achievements.Got.AddRange(data.Get(Achievement.Topic()).Where(a => a.Kind == "mining").Select(a => a.Id));
            var sim = NewGame.Create(1, data, out var player, save, 0);
            var said = 0;
            for (int i = 0; i < 5; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == "achievement:all-mining") said++; }
            Assert.That(said, Is.EqualTo(1));
            Assert.That(sim.World.Find<GD.Features.Paints.Sim.Wardrobe>().Get(player).Owned, Does.Contain("ember"), "its paint");
            var back = GameSave.Capture(sim, player, save, 0);
            Assert.That(back.Achievements.Got, Does.Contain("all-mining"));
            sim = NewGame.Create(1, data, out player, back, 0);
            for (int i = 0; i < 5; i++) { sim.Step(); foreach (var e in sim.Events.Items) Assert.That(e.Type, Is.Not.EqualTo("achievement:all-mining")); }
        }
    }
}
