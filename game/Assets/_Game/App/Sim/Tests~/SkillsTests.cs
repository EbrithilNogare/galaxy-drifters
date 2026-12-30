using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lab.Sim;
using GD.Features.Skills.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The skill honeycomb (data/skills.json): which cells open, what they cost, what they change in the whole game, and the save.</summary>
    public class SkillsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly SkillPlan Plan = new SkillPlan(Data);

        static Simulation Game(out int player, int level = 1, SaveData save = null)
        {
            var sim = save == null ? NewGame.Create(1, Data, out player) : NewGame.Create(1, Data, out player, save, 0);
            sim.Step(2);
            if (level > 1) { sim.Send(new Command("levels.grant", player, new Vec2(GD.Features.Levels.Sim.LevelsFeature.TotalAt(level, GD.Features.Levels.Sim.LevelTuning.Of(Data).PerLevel), 0))); sim.Step(2); }
            return sim;
        }

        static SkillTree Tree(Simulation sim, int player) => SkillsFeature.Of(sim.World, player).Value;

        static string Learn(Simulation sim, int player, string id)
        {
            sim.Send(new Command(SkillsFeature.LearnOf(id), player));
            sim.Step(1);
            return Tree(sim, player).Message;
        }

        static int Free(Simulation sim, int player) => SkillsFeature.Free(Plan.Tuning, Tree(sim, player), Rank.LevelOf(sim.World, player));

        [Test]
        public void TheHoneycombHasSixBranchesOfTenAndOneAndEverySkillCanBeReached()
        {
            Assert.That(Plan.Skills, Has.Count.EqualTo(66));
            foreach (var b in Data.Get(SkillBranch.Topic()))
                Assert.That((Plan.Skills.Count(s => s.Branch == b.Id && !s.IsBig), Plan.Skills.Count(s => s.Branch == b.Id && s.IsBig)), Is.EqualTo((10, 1)), b.Id);
            var tree = new SkillTree { Known = new bool[66], Givers = new List<string>() };
            for (var more = true; more;)
            {
                more = false;
                for (int i = 0; i < 66; i++) if (!tree.Has(i) && Plan.Open(tree, i)) more = tree.Known[i] = true;
            }
            Assert.That(tree.Known, Is.All.True);
            Assert.That(Data.Get(SkillStat.Topic()).Select(s => s.Id), Is.EquivalentTo(Perks.Ids()), "every perk has a name");
            Assert.That(Plan.Skills.Where(s => s.Stat != null).Select(s => s.Stat).Distinct(), Is.EquivalentTo(Perks.Ids()), "and a skill");
        }

        [Test]
        public void ASkillNeedsAPointAndANeighbourOfItsOwnColour()
        {
            var sim = Game(out var player);
            Assert.That(Learn(sim, player, "mining-1"), Is.EqualTo("No free point."));
            sim = Game(out player, 4);
            Assert.That(Free(sim, player), Is.EqualTo(3));
            Assert.That(Learn(sim, player, "mining-2"), Is.EqualTo("Needs its colour beside it."));
            Assert.That(Learn(sim, player, "mining-1"), Is.Null);
            Assert.That(Learn(sim, player, "mining-1"), Is.EqualTo("You know this already."));
            foreach (var s in Plan.Skills.Where(s => s.Branch != "mining" && !Plan.First[Plan.IndexOf(s.Id)]))
                Assert.That(Plan.Open(Tree(sim, player), Plan.IndexOf(s.Id)), Is.False, s.Id + ": another colour opens nothing");
            Assert.That(Learn(sim, player, "mining-2"), Is.Null);
            Assert.That(Learn(sim, player, "ghost"), Is.EqualTo("There is no such skill."));
            Assert.That((Tree(sim, player).Count, Free(sim, player)), Is.EqualTo((2, 1)));
        }

        [Test]
        public void ABigSkillNeedsSevenOfItsColourAndItsItems()
        {
            var sim = Game(out var player, 12);
            foreach (var n in new[] { 1, 2, 3, 4, 5, 6 }) Assert.That(Learn(sim, player, "build-" + n), Is.Null);
            Assert.That(Learn(sim, player, "long-shift"), Is.EqualTo("Needs 7 of its colour."));
            Assert.That(Learn(sim, player, "build-10"), Is.Null);
            Assert.That(Learn(sim, player, "long-shift"), Is.EqualTo("Needs its colour beside it."), "the corner cell is not learned");
            Assert.That(Learn(sim, player, "build-7"), Is.Null);
            Assert.That(Learn(sim, player, "long-shift"), Is.EqualTo("Needs 60 Circuit Boards."));
            var items = sim.World.Find<Salvage>().Get(player).Items;
            items.Add("boards", 60); items.Add("lens", 25);
            var hours = LabFeature.RoomOf(sim.World, player).OfflineHours;
            Assert.That(Learn(sim, player, "long-shift"), Is.Null);
            Assert.That((items.Of("boards"), items.Of("lens"), LabFeature.RoomOf(sim.World, player).OfflineHours), Is.EqualTo((0, 5, hours * 2)));
            foreach (var n in new[] { 1, 2, 4 }) Learn(sim, player, "science-" + n);
            Assert.That(Learn(sim, player, "plain-speech"), Is.EqualTo("Needs 7 of its colour."));
            Assert.That(Data.Get(Skill.Topic()).All(s => s.Built), Is.True, "the whole tree is in the game");
        }

        [Test]
        public void TheSkillsChangeTheShipTheLabAndThePrices()
        {
            var sim = Game(out var player, 46);
            var world = sim.World;
            var before = world.Stats.Get(player);
            var room = LabFeature.RoomOf(world, player);
            var (gain, tank, craft) = (room.Gain(0), room.Capacity(0), room.CraftTicks(0));
            foreach (var b in new[] { "combat", "flight", "build", "trade" }) for (int n = 1; n <= 10; n++) Assert.That(Learn(sim, player, b + "-" + n), Is.Null, b + n);
            sim.Step(1);
            var after = world.Stats.Get(player);
            Assert.That(after.Speed / before.Speed, Is.EqualTo(1.09f).Within(1e-4f));
            Assert.That(after.Dps / before.Dps, Is.EqualTo(1.09f).Within(1e-4f));
            Assert.That((world.Find<Fighter>().Get(player).HpMax, world.Find<Fighter>().Get(player).Hp), Is.EqualTo((108f, 108f)), "a Nano: 100 + 8 %");
            Assert.That((room.Gain(0) / (double)gain, room.Capacity(0) / (double)tank, room.CraftTicks(0) / (double)craft), Is.EqualTo((1.5, 1.2, 0.85)));
            Assert.That((Perks.Whole(world, player, Perk.Sell, 1000), Perks.Whole(world, player, Perk.Buy, 1000), Perks.Whole(world, player, Perk.Repair, 1000)), Is.EqualTo((1060, 940, 800)));
        }

        [Test]
        public void AHullSkillTakenBackNeverLeavesMoreThanTheHull()
        {
            var sim = Game(out var player, 12);
            foreach (var n in new[] { 1, 2, 4, 7 }) Assert.That(Learn(sim, player, "combat-" + n), Is.Null);
            sim.Step(1);
            Antimatter.Give(sim.World, player, 50);
            var dock = Enumerable.Range(1, sim.World.NextId - 1).First(i => sim.World.Docks.Has(i) && sim.World.Bodies.Has(i));
            Assert.That(Reset(sim, player, sim.World.Bodies.Get(dock).Pos), Is.Null);
            sim.Step(1);
            var f = sim.World.Find<Fighter>().Get(player);
            Assert.That((f.Hp, f.HpMax), Is.EqualTo((100f, 100f)));
        }

        [Test]
        public void TheOldGatherResearchComesBackAsTheGasSkills()
        {
            var save = new SaveData();
            save.Lab.Done.AddRange(new[] { "faster1", "faster2", "krett" });
            var sim = Game(out var player, 1, save);
            Assert.That((Tree(sim, player).Has(Plan.IndexOf("build-1")), Tree(sim, player).Has(Plan.IndexOf("build-2")), Tree(sim, player).Count), Is.EqualTo((true, true, 2)));
            Assert.That(LabFeature.RoomOf(sim.World, player).SkillGas, Is.EqualTo(30), "the 15 + 15 % the research gave");
        }

        [Test]
        public void PartsOfAPieceAreAChanceAndNoSkillRollsNothing()
        {
            var sim = Game(out var player, 46);
            var rng = new Rng(7);
            var same = new Rng(7);
            Assert.That(Perks.Pieces(sim.World, player, Perk.Ore, 10, rng), Is.EqualTo(10));
            Assert.That(rng.Next(1000), Is.EqualTo(same.Next(1000)), "no roll");
            foreach (var n in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }) Learn(sim, player, "mining-" + n);
            var sum = 0;
            for (int i = 0; i < 4000; i++) sum += Perks.Pieces(sim.World, player, Perk.Ore, 10, rng);
            Assert.That(sum / 40000.0, Is.EqualTo(1.12).Within(0.01));
        }

        [Test]
        public void PointsComeBackOnlyAtAStationAndDearerEachTime()
        {
            var sim = Game(out var player, 5);
            Learn(sim, player, "trade-1"); Learn(sim, player, "trade-2");
            Antimatter.Give(sim.World, player, 120);
            Assert.That(Reset(sim, player, new Vec2(5000, 5000)), Is.EqualTo("Only at a station."));
            var dock = Enumerable.Range(1, sim.World.NextId - 1).First(i => sim.World.Docks.Has(i) && sim.World.Bodies.Has(i));
            var at = sim.World.Bodies.Get(dock).Pos;
            Assert.That(Reset(sim, player, at), Is.Null);
            Assert.That((Tree(sim, player).Count, Free(sim, player), sim.World.Find<Antimatter>().Get(player).Amount, Perks.PercentOf(sim.World, player, Perk.Sell)), Is.EqualTo((0, 4, 70, 0)));
            Learn(sim, player, "trade-1");
            Assert.That(Reset(sim, player, at), Is.EqualTo("Not enough Antimatter."), "the second costs 100");
        }

        static string Reset(Simulation sim, int player, Vec2 at)
        {
            sim.World.Bodies.Set(player, Body.At(at));
            sim.Send(new Command(SkillsFeature.Reset, player));
            sim.Step(1);
            return Tree(sim, player).Message;
        }

        [Test]
        public void TheSaveKeepsSkillsAndAnOldSaveGetsThePointsOfWhatItHasDone()
        {
            var sim = Game(out var player, 6);
            Learn(sim, player, "flight-1"); Learn(sim, player, "flight-3");
            var text = GD.Core.Sim.Save.Write(GameSave.Capture(sim, player, new SaveData(), 0), GameSave.Rules(Data));
            var save = GD.Core.Sim.Save.Read(text, GameSave.Rules(Data));
            save.Skills.Learned.Add("ghost");
            save.Missions.Done.Add("night-shift");
            save.Lairs.Add(new LairDeath("oru", 0));
            sim = Game(out player, 1, save);
            Assert.That((Tree(sim, player).Count, Tree(sim, player).Has(Plan.IndexOf("flight-3")), Perks.PercentOf(sim.World, player, Perk.Speed)), Is.EqualTo((2, true, 3)));
            Assert.That(Free(sim, player), Is.EqualTo(5 + 2 - 2), "five levels, the mission and the boss");
        }

        /// <summary>The user, 2026-12-23: the rocks on the Map are a skill to learn early.</summary>
        [Test]
        public void TheOreScannerCanBeTheVeryFirstSkillAndWhoHadThatCellHasIt()
        {
            var sim = Game(out var player, 2);
            Assert.That(Perks.Has(sim.World, player, BigPerk.Scanner), Is.False);
            Assert.That(Learn(sim, player, "mining-1"), Is.Null, "one point, no items");
            Assert.That(Perks.Has(sim.World, player, BigPerk.Scanner), Is.True);
            var old = GD.Core.Sim.Save.Read(System.IO.File.ReadAllText(System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "tests", "saves", "v16-scanner.json")), GameSave.Rules(Data));
            sim = Game(out player, 1, old);
            Assert.That(Perks.Has(sim.World, player, BigPerk.Scanner), Is.True, "mining-1 was 5 % of pickup time in that save");
        }

        [Test]
        public void AGiverGivesItsPointOnce()
        {
            var shout = new Shout();
            var systems = SkillsFeature.Systems(Data).Append(shout).Concat(SkillsFeature.Points(Data)).ToArray();
            var sim = new Simulation(1, systems);
            var player = NewGame.Start(sim, Data, null, 0, false);
            sim.Step(1);
            for (int i = 0; i < 2; i++) { shout.Say = "lair.beaten:oru"; sim.Step(1); }
            Assert.That(Tree(sim, player).Givers, Is.EqualTo(new[] { "oru" }));
        }

        sealed class Shout : ISystem
        {
            public string Say;
            public void Tick(Simulation sim) { if (Say != null) { sim.Emit(new Event(Say, 1)); Say = null; } }
        }
    }
}
