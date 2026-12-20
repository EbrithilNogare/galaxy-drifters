using System;
using System.IO;
using GD.Core.Sim;
using GD.DevTools.Scenarios.Runner;
using NUnit.Framework;

namespace GD.DevTools.Bot.Tests
{
    /// <summary>The playthrough's bot (docs/testing.md → The playthrough): it plays a few game minutes of a new game, the first things happen in the order a player meets them, and the same seed gives the same times.</summary>
    public class AiPlayerTests
    {
        static string Root()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CLAUDE.md"))) dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("the repo root (the folder with CLAUDE.md) was not found above " + AppContext.BaseDirectory);
        }

        static AiPlayer Play(float skill, ulong seed, int minutes)
        {
            var host = Host.Load(Root());
            var data = BotData.Read(host.Files);
            var bot = new AiPlayer(host.NewGame(seed), data, BotPlan.Basic(data), skill, seed);
            bot.Run(minutes * 60 * Simulation.TickRate);
            return bot;
        }

        [Test]
        public void TheFirstThingsHappenInTheOrderAPlayerMeetsThem()
        {
            var bot = Play(0.8f, 1, 45);
            var ore = bot.Ms.TickOf("ore:first");
            var sold = bot.Ms.TickOf("sold:iron");
            var module = bot.Ms.TickOf("module:any");
            var mission = bot.Ms.TickOf("mission:night-shift");
            Assert.That(ore, Is.GreaterThan(0), "no ore was ever taken");
            Assert.That(sold, Is.GreaterThan(ore), "the first sale must come after the first ore");
            Assert.That(module, Is.GreaterThanOrEqualTo(sold), "the tutorial's module comes after the first sale");
            Assert.That(mission, Is.GreaterThan(sold), "the Night shift is handed in after the first sale");
            Assert.That(bot.Stuck, Is.False);
        }

        [Test]
        public void TheBotTakesEarthsOrderFirstSoTheNightShiftChainStartsWithItsFirstStepDone()
        {
            var bot = Play(0.8f, 1, 1);
            var me = BotView.Read(GD.DevTools.Scenarios.StateJson.Of(bot.Sim));
            Assert.That(me.Track, Is.EqualTo("m"));
            var step = (int)GD.DevTools.Scenarios.StateJson.Of(bot.Sim)["entities"].Items[0]["missions"]["step"].AsFloat();
            Assert.That(step, Is.GreaterThanOrEqualTo(1), "the chain's first step ('take') is finished");
        }

        [Test]
        public void TheBotFitsAStrongerLaserAndShieldsBeforeItFightsTheMiningCrewAndPutsItsMiningFitBackAfterIt()
        {
            var bot = Play(0.8f, 1, 125);
            var fit = bot.Ms.TickOf("kit:fit:midt");
            var fight = bot.Ms.TickOf("fight:midt");
            Assert.That(bot.Ms.TickOf("kill:mili"), Is.InRange(1, fight), "the lone Wakeful is its first fight, won before the crew");
            Assert.That(bot.Ms.TickOf("module:heavy:1"), Is.GreaterThan(0), "the Micro's one laser slot needs the Heavy Laser to win");
            Assert.That(fit, Is.GreaterThanOrEqualTo(bot.Ms.TickOf("module:heavy:1")), "the kit is fitted after the laser is bought");
            Assert.That(fight, Is.GreaterThan(fit), "the fight starts only once the ship is fitted for it");
            Assert.That(bot.Ms.TickOf("kill:midt"), Is.GreaterThan(fight), "an honest win test: the fight it starts is won");
            var fitted = BotView.Read(GD.DevTools.Scenarios.StateJson.Of(bot.Sim)).Fitted.Values;
            Assert.That(fitted, Does.Not.Contain("heavy:1"), "after the fight the mining fit is back");
            Assert.That(fitted, Does.Contain("laser:1"));
        }

        [Test]
        public void TheBotBuysTheTutorialsShieldAfterTheFirstSaleAndBeatsTheLoneWakefulBeforeTheNightShiftIsDone()
        {
            var bot = Play(0.8f, 1, 45);
            var sold = bot.Ms.TickOf("sold:iron");
            var module = bot.Ms.TickOf("module:shield:1");
            var kill = bot.Ms.TickOf("kill:mili");
            Assert.That(module, Is.GreaterThanOrEqualTo(sold), "the Shield is bought after the first sale");
            Assert.That(bot.Ms.TickOf("kit:fit:mili"), Is.InRange(module, kill), "it is fitted for the fight");
            Assert.That(bot.Ms.TickOf("fight:mili"), Is.InRange(module, kill));
            Assert.That(kill, Is.GreaterThan(0), "the Nano with the Shield wins");
            Assert.That(kill, Is.LessThan(bot.Ms.TickOf("mission:night-shift")), "the fight comes before the Night shift is handed in");
            Assert.That(bot.Summary()["shipsLost"].AsFloat(), Is.Zero);
        }

        [Test]
        public void TheSameSeedGivesTheSameMilestoneTimes()
        {
            var a = Play(0.8f, 3, 5);
            var b = Play(0.8f, 3, 5);
            Assert.That(a.Ms.ToJson().ToString(), Is.EqualTo(b.Ms.ToJson().ToString()));
            Assert.That(a.Sim.Hash(), Is.EqualTo(b.Sim.Hash()));
        }

        [Test]
        public void ASlowerPlayerIsLater()
        {
            var fast = Play(1f, 1, 45);
            var slow = Play(0.5f, 1, 90);
            Assert.That(slow.Ms.TickOf("mission:night-shift"), Is.GreaterThan(fast.Ms.TickOf("mission:night-shift")), "a player half as good takes longer to finish the same step");
        }

        [Test]
        public void ABotWithNothingToDoSaysItIsStuckAfterThirtyGameMinutes()
        {
            var host = Host.Load(Root());   // a bare world: no rocks, no station
            var data = BotData.Read(host.Files);
            var bot = new AiPlayer(GD.App.Sim.NewGame.Bare(1, host.Data, out _), data, BotPlan.Basic(data), 0.8f, 1);
            bot.Run(2 * 3600 * Simulation.TickRate);
            Assert.That(bot.Stuck, Is.True);
            Assert.That(bot.Ticks, Is.InRange(AiPlayer.StuckTicks, AiPlayer.StuckTicks + 120));
            Assert.That(bot.StuckNote, Does.Contain("30 game minutes"));
        }

        [Test]
        public void SkillMustBeAboveZeroAndAtMostOne()
        {
            var host = Host.Load(Root());
            var data = BotData.Read(host.Files);
            Assert.Throws<ArgumentException>(() => new AiPlayer(host.NewGame(1), data, BotPlan.Basic(data), 0f, 1));
            Assert.Throws<ArgumentException>(() => new AiPlayer(host.NewGame(1), data, BotPlan.Basic(data), 1.5f, 1));
        }
    }
}
