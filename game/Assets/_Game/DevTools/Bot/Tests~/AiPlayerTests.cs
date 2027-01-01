using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Scenarios.Runner;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.DevTools.Bot.Tests
{
    /// <summary>The playthrough's bot (docs/testing.md → The playthrough): it plays a few game minutes of a new game, the first things happen in the order a player meets them, and the same seed gives the same times.</summary>
    [Parallelizable(ParallelScope.All)]   // no fields: every test plays its own game, and together they are the slowest of all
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
        public void TheBotFitsShieldsBeforeItFightsTheMiningCrewAndPutsItsMiningFitBackAfterIt()
        {
            var bot = Play(1f, 5, 140);   // a quick player has its Micro before it owns the shields for the crew: the one who needs the kit
            var fit = bot.Ms.TickOf("kit:fit:midt");
            var fight = bot.Ms.TickOf("fight:midt");
            Assert.That(bot.Ms.TickOf("kill:mili"), Is.InRange(1, fight), "the lone Wakeful is its first fight, won before the crew");
            Assert.That(fit, Is.GreaterThan(bot.Ms.TickOf("ship:micro")), "the Micro has room for the shields it needs");
            Assert.That(fight, Is.GreaterThan(fit), "the fight starts only once the ship is fitted for it");
            Assert.That(bot.Ms.TickOf("kill:midt"), Is.GreaterThan(fight), "an honest win test: the fight it starts is won");
            var fitted = BotView.Read(GD.DevTools.Scenarios.StateJson.Of(bot.Sim)).Fitted.Values;
            Assert.That(fitted.Count(m => m == "cargo:1"), Is.GreaterThan(1), "after the fight the mining fit is back");
            Assert.That(fitted, Does.Contain("laser:1"));
        }

        /// <summary>The slower player owns the shields by the time it has the Micro, so it needs no other fit, and still wins the crew's fight.</summary>
        [Test]
        public void TheSlowerBotBeatsTheMiningCrewWithTheFitItHas()
        {
            var bot = Play(0.8f, 1, 140);
            Assert.That(bot.Ms.TickOf("kill:mili"), Is.GreaterThan(0), "the lone Wakeful first");
            Assert.That(bot.Ms.TickOf("fight:midt"), Is.GreaterThan(bot.Ms.TickOf("ship:micro")), "the crew with the Micro");
            Assert.That(bot.Ms.TickOf("kill:midt"), Is.GreaterThan(bot.Ms.TickOf("fight:midt")), "and the fight is won");
            Assert.That(bot.Summary()["shipsLost"].AsFloat(), Is.Zero);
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
            var time = bot.Summary()["time"];
            var ticks = 0f;
            foreach (var doing in new[] { "mining", "flying", "fighting", "jumping", "station", "resting", "waiting" }) ticks += time["ticks"][doing].AsFloat();
            Assert.That(ticks, Is.EqualTo((float)bot.Ticks), "every tick of the run is counted once");
            Assert.That(time["pieces"].AsFloat(), Is.GreaterThan(time["rocks"].AsFloat()).And.GreaterThan(0f), "and the ore it mined");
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

        /// <summary>A bot that goes on from a game in which the pilot is level 5, has the drive, a Micro and the first two main missions behind them, docked at Earth; its Sims can be left by a jump.</summary>
        static AiPlayer Later(SaveData save, int minutes, string plan = null)
        {
            var host = Host.Load(Root());
            var data = BotData.Read(host.Files);
            var station = SolFeature.Home(host.Data).Stations[0].At;
            save.System = "sol"; save.X = station.X; save.Y = station.Y; save.Flying = "micro"; save.Xp = 3000; save.Level = 5; save.JumpDrive = true;
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 160 });
            save.Missions.Done.AddRange(new[] { "night-shift", "past-mars" });
            var fit = new List<Placed> { new Placed("shield", 1, 0), new Placed("generator", 1, 1), new Placed("cargo", 1, 2), new Placed("cargo", 1, 4), new Placed("thruster", 1, 6), new Placed("laser", 1, 7) };
            foreach (var g in fit.GroupBy(p => p.Module)) save.Stock.Add(new Stocked(g.Key, 1, g.Count()));
            save.Setups.Add(new ShipSetup { Ship = "micro", Fitting = fit });
            var bot = new AiPlayer(NewGame.Create(1, host.Data, out _, save, 1_800_000_000), data, BotPlan.Read(plan, data), 0.8f, 1, new Galaxy(host, 1, "sol"));
            bot.Run(minutes * 60 * Simulation.TickRate);
            return bot;
        }

        [Test]
        public void TheBotJumpsToTheNarrowsForTheCopperAndHandsItInAtHomeWithoutADetourBeforeACheapShip()
        {
            var bot = Later(new SaveData { Lode = 6000 }, 20);
            var there = bot.Ms.TickOf("jump:narrows");
            var back = bot.Ms.TickOf("jump:sol");
            Assert.That(there, Is.GreaterThan(0), "it flew into the arc and jumped");
            Assert.That(back, Is.GreaterThan(there), "it came home");
            Assert.That(bot.Ms.TickOf("mission:copper"), Is.GreaterThan(back), "the copper is handed in at Earth");
            Assert.That((bot.Ms.TickOf("module:cargo:2"), bot.Ms.TickOf("module:thruster:2")), Is.EqualTo((-1, -1)), "a Cargo (3000) or Thruster (6000) Mark 2 is no detour before a Mili of 9300");
            Assert.That(bot.Stuck, Is.False);
        }

        [Test]
        public void BeforeADearShipTheThrusterMarkTwoIsADetourTooAndItIsSoldInTheShallows()
        {
            var save = new SaveData { Lode = 12000 };
            save.Missions.Done.Add("copper");
            var bot = Later(save, 20, "{\"wants\":[{\"kind\":\"ship\",\"ship\":\"mids\",\"by\":11}]}");   // a tenth of it is more than the Thruster's 6000
            var thruster = bot.Ms.TickOf("module:thruster:2");
            Assert.That(thruster, Is.GreaterThan(bot.Ms.TickOf("jump:shallows")).And.GreaterThan(0));
            Assert.That(GD.DevTools.Scenarios.StateJson.Of(bot.Sim)["entities"].Items[0]["fitted"]["micro_6"].AsString(), Is.EqualTo("thruster:2"), "over the Mark 1 in the engine slot");
            var fitted = GD.DevTools.Scenarios.StateJson.Of(bot.Sim)["entities"].Items[0]["fitted"];
            Assert.That((fitted["micro_2"].AsString(), fitted["micro_4"]), Is.EqualTo(("cargo:2", (GD.Data.Json)null)), "the Cargo lies in two cells, the one below is its own");
            Assert.That(bot.Ms.TickOf("module:cargo:2"), Is.GreaterThan(bot.Ms.TickOf("jump:narrows")).And.GreaterThan(thruster), "then the other neighbour's Cargo");
            Assert.That(bot.Ms.TickOf("jump:sol"), Is.GreaterThan(thruster), "home between the two");
        }

        [Test]
        public void TheBotStudiesABookItHasInTheLab()
        {
            var save = new SaveData();
            save.Lab.Books.Add("krett");
            var bot = Later(save, 15);
            Assert.That(bot.Ms.TickOf("research:krett"), Is.GreaterThan(0), "ten minutes in the lab");
        }

        [Test]
        public void AWreckCountsAsTheEnemyThatDiedNotAsItsShipClass()
        {
            var state = Json.Parse("{\"tick\":1,\"entities\":[{\"id\":5,\"pos\":[0,0],\"wreck\":\"mili\",\"pieces\":2,\"foe\":\"kiter\"},{\"id\":6,\"pos\":[0,0],\"wreck\":\"mili\",\"pieces\":2}]}");
            Assert.That(BotView.Read(state).Wrecks.Select(w => w.Kind), Is.EqualTo(new[] { "kiter", "mili" }));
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
