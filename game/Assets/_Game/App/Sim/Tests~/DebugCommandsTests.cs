using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Lab.Sim;
using GD.Features.Levels.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The commands of the Debug menu's buttons, in the whole game: each is a Sim command (the menu knows no feature, it sends the strings), so these are the tests of what the buttons do.</summary>
    public class DebugCommandsTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step(3);
            return sim;
        }

        static int Almost(int need) => need - System.Math.Max(1, need / 100);

        [Test]
        public void XpPlusPutsTheXpAtNinetyNineShareOfTheNextLevelAndLevelsUpWhenItIsThereAlready()
        {
            var per = LevelTuning.Of(AppSimTests.RepoData()).PerLevel;   // data/levels.json
            var sim = Game(out var player);
            sim.Send(new Command(LevelsFeature.Nearly, player));
            sim.Step(2);
            var x = sim.World.Find<Experience>().Get(player);
            Assert.That((x.Level, x.Have, x.Need), Is.EqualTo((1, Almost(per), per)), "the level less its hundredth (at least one point): 278 of 280 today");
            sim.Send(new Command(LevelsFeature.Nearly, player));
            sim.Step(2);
            x = sim.World.Find<Experience>().Get(player);
            Assert.That((x.Level, x.Have, x.Need), Is.EqualTo((2, Almost(per * 2), per * 2)), "already there: level 2, and the same share of it");
            sim.Send(new Command(LevelsFeature.Nearly, player));
            sim.Step(2);
            Assert.That(sim.World.Find<Experience>().Get(player).Level, Is.EqualTo(3), "every press climbs");
        }

        [Test]
        public void LodePlusAddsLodeAnywhereNotOnlyAtTheStation()
        {
            var sim = Game(out var player);
            var before = sim.World.Find<Purse>().Get(player).Lode;
            Assert.That(Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out _), Is.False, "not docked: the start is beside the station");
            sim.Send(new Command(TradeFeature.Grant, player, new Vec2(100000, 0)));
            sim.Step(3);
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.EqualTo(before + 100000));
            Assert.That(sim.World.Find<Wallet>().Get(player).Lode, Is.EqualTo(before + 100000), "the lab sees it too");
        }

        [Test]
        public void JumpDriveGivesThePilotTheDriveAndTheSaveKeepsIt()
        {
            var sim = Game(out var player);
            Assert.That(GD.Features.Jump.Sim.JumpFeature.StateOf(sim.World, player), Is.Null, "a new pilot has no drive (Past Mars gives it, once the mission is done)");
            sim.Send(new Command(GD.Features.Jump.Sim.JumpFeature.DebugGrant, player));
            sim.Step(2);
            Assert.That(GD.Features.Jump.Sim.JumpFeature.StateOf(sim.World, player).Value.Owned, Is.True);
            Assert.That(GameSave.Capture(sim, player, null, 0).JumpDrive, Is.True);
        }

        [Test]
        public void AntimatterPlusAddsAndTheSaveKeepsIt()
        {
            var sim = Game(out var player);
            Assert.That(sim.World.Find<Antimatter>().Has(player), Is.False, "none until something gives some: a game that never has any is unchanged");
            sim.Send(new Command(Treasury.Grant, player, new Vec2(5, 0)));
            sim.Send(new Command(Treasury.Grant, player, new Vec2(-3, 0)));   // a negative grant does nothing
            sim.Step(2);
            sim.Send(new Command(Treasury.Grant, player, new Vec2(2, 0)));
            sim.Step(2);
            Assert.That(sim.World.Find<Antimatter>().Get(player).Amount, Is.EqualTo(7));
            var saved = GameSave.Capture(sim, player, null, 0);
            Assert.That(saved.Antimatter, Is.EqualTo(7));
            var again = NewGame.Create(1, AppSimTests.RepoData(), out var p2, saved, 0);
            again.Step(2);
            Assert.That(again.World.Find<Antimatter>().Get(p2).Amount, Is.EqualTo(7), "loaded back");
        }

        [Test]
        public void FillCargoFillsTheHoldWithTheSystemsOre()
        {
            var sim = Game(out var player);
            sim.Send(new Command(Mining.Fill, player));
            sim.Step(2);
            var hold = sim.World.Find<Hold>().Get(player);
            Assert.That(hold.Items.Total, Is.EqualTo(hold.Capacity));
            Assert.That(hold.Items.Of("iron"), Is.EqualTo(hold.Capacity), "Sol's rocks hold iron (data/rocks.json)");
        }

        [Test]
        public void HealGivesFullHpAndShield()
        {
            var sim = Game(out var player);
            ref var f = ref sim.World.Find<Fighter>().Get(player);
            f.Hp = 1; f.Shield = 0;
            sim.Send(new Command(Combat.Heal, player));
            sim.Step(2);
            f = ref sim.World.Find<Fighter>().Get(player);
            Assert.That((f.Hp, f.Shield), Is.EqualTo((f.HpMax, f.ShieldMax)));
        }

        [Test]
        public void LabGasFillFillsEveryTank()
        {
            var sim = Game(out var player);
            sim.Send(new Command(LabFeature.Fill + ":gas", player));
            sim.Step(2);
            var room = LabFeature.RoomOf(sim.World, player);
            for (int g = 0; g < room.Plan.Gases; g++) Assert.That(room.Gas[g], Is.EqualTo(room.Capacity(g)), $"tank {g}");
        }
    }
}
