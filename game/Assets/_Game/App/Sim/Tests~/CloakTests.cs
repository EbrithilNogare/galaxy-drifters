using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Cloak.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Lab.Sim;
using GD.Features.Skills.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The cloak in the whole game: the skill brings the module, it burns the lab's xenon, enemies lose the ship and find it again after, the ship's own beam ends it.</summary>
    public class CloakTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        const int Seconds = 30, Rate = Simulation.TickRate;

        /// <summary>A pilot with the skill, the module fitted in place of the first inner one, and that much xenon.</summary>
        static Simulation Game(out int p, int xenon, bool fit = true)
        {
            var save = new SaveData { System = "sieve" };
            save.Skills.Learned.Add("cloak");
            var sim = NewGame.Create(1, Data, out p, save, 0);
            sim.Step(2);
            Locker.Of(sim.World, p).Items.Add("cloak", 1, 1);
            if (fit) { sim.Send(new Command(FitFeature.PlaceOf("cloak", 1), p, new Vec2(2, 0))); sim.Step(1); }
            var room = LabFeature.RoomOf(sim.World, p);
            var tank = room.Plan.PartOf(Xenon.Gas);
            room.Level[tank] = 1; room.Gas[tank] = xenon * (long)LabPlan.Unit;
            sim.Step(1);
            return sim;
        }

        static int XenonOf(Simulation sim, int p) { var room = LabFeature.RoomOf(sim.World, p); return room.Units(room.Plan.PartOf(Xenon.Gas)); }

        static void Press(Simulation sim, int p) { sim.Send(new Command(CloakFeature.Switch, p)); sim.Step(1); }

        /// <summary>An enemy beside the player, far from everything.</summary>
        static int Foe(Simulation sim, int p)
        {
            var foe = Enumerable.Range(1, sim.World.NextId - 1).First(i => sim.World.Npcs.Has(i) && sim.World.Find<Fighter>().Has(i) && sim.World.Find<Fighter>().Get(i).Dps > 0 && !sim.World.Npcs.Get(i).Silent);
            sim.World.Bodies.Set(foe, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(3f, 0f)));
            return foe;
        }

        [Test]
        public void ItBurnsTwentyXenonAndHidesTheShipForItsSeconds()
        {
            var sim = Game(out var p, 45);
            Assert.That((CloakFeature.Has(sim.World, p), sim.World.Stats.Get(p).Cloak), Is.EqualTo((true, (float)Seconds)));
            Press(sim, p);
            Assert.That((Cloaked.Is(sim.World, p), XenonOf(sim, p)), Is.EqualTo((true, 25)));
            sim.Step(Seconds * Rate - 1);
            Assert.That(Cloaked.Is(sim.World, p), Is.True);
            sim.Step(1);
            Assert.That(Cloaked.Is(sim.World, p), Is.False);
            Press(sim, p); Press(sim, p);
            Assert.That((Cloaked.Is(sim.World, p), XenonOf(sim, p)), Is.EqualTo((false, 5)), "a second press ends it, the xenon is gone");
            Press(sim, p);
            Assert.That((Cloaked.Is(sim.World, p), XenonOf(sim, p)), Is.EqualTo((false, 5)), "too little xenon");
        }

        [Test]
        public void WithoutTheModuleOrTheSkillItDoesNothing()
        {
            var sim = Game(out var p, 45, false);
            Press(sim, p);
            Assert.That((Cloaked.Is(sim.World, p), XenonOf(sim, p)), Is.EqualTo((false, 45)));
            sim = Game(out p, 45);
            Press(sim, p);
            sim.World.Perks.Set(p, new Perks { Percent = new int[Perks.Ids().Length] });
            sim.Step(1);
            Assert.That(Cloaked.Is(sim.World, p), Is.False, "the skill was taken back");
        }

        [Test]
        public void AnEnemyLosesTheShipAtOnceAndFindsItAgainAfter()
        {
            var sim = Game(out var p, 45);
            var foe = Foe(sim, p);
            Fighter Now() => sim.World.Find<Fighter>().Get(foe);
            for (int i = 0; i < 10 * Rate && !Now().Angry; i++) { sim.World.Bodies.Set(foe, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(3f, 0f))); sim.Step(1); }
            Assert.That(Now().Angry, Is.True, "it sees the ship in a system that is hostile");
            Press(sim, p); sim.Step(1);
            Assert.That((Now().Angry, Now().Firing), Is.EqualTo((false, false)));
            for (int i = 0; i < 5 * Rate; i++) { sim.World.Bodies.Set(foe, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(3f, 0f))); sim.Step(1); Assert.That(Now().Angry, Is.False); }
            Press(sim, p);
            for (int i = 0; i < 10 * Rate && !Now().Angry; i++) { sim.World.Bodies.Set(foe, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(3f, 0f))); sim.Step(1); }
            Assert.That(Now().Angry, Is.True);
        }

        [Test]
        public void TheGunsStopWhenItStartsAndTheirNextBeamEndsIt()
        {
            var sim = Game(out var p, 45);
            var foe = Foe(sim, p);
            sim.Send(new Command(Combat.Fire, foe)); sim.Step(1);
            Press(sim, p);
            Assert.That((Cloaked.Is(sim.World, p), sim.World.Find<Fighter>().Get(p).Firing), Is.EqualTo((true, false)));
            sim.Send(new Command(Combat.Fire, foe));
            for (int i = 0; i < 5 * Rate && Cloaked.Is(sim.World, p); i++) { sim.World.Bodies.Set(foe, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(3f, 0f))); sim.Step(1); }
            Assert.That((Cloaked.Is(sim.World, p), sim.World.Find<Fighter>().Get(p).Shots), Is.EqualTo((false, 1)).Or.EqualTo((false, 2)));
        }

        [Test]
        public void LearningTheSkillBringsOneModuleAndNoSecondOne()
        {
            var plan = new SkillPlan(Data);
            var skill = plan.Skills[plan.IndexOf("cloak")];
            Assert.That((skill.Gives, skill.Built), Is.EqualTo(("cloak", true)));
            var save = new SaveData();
            save.Skills.Learned.AddRange(Enumerable.Range(1, 10).Select(i => "combat-" + i));
            var sim = NewGame.Create(1, Data, out var p, save, 0);
            sim.Step(2);
            sim.Send(new Command("levels.grant", p, new Vec2(200000, 0))); sim.Step(2);
            foreach (var (id, amount) in skill.Needs) sim.World.Find<Salvage>().Get(p).Items.Add(id, amount);
            sim.Send(new Command(SkillsFeature.LearnOf("cloak"), p)); sim.Step(1);
            Assert.That(SkillsFeature.Of(sim.World, p).Value.Message, Is.Null);
            Assert.That(Locker.Of(sim.World, p).Items.Count("cloak", 1), Is.EqualTo(1));
        }
    }
}
