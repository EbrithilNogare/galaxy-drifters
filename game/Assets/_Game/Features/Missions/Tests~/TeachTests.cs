using System.Collections.Generic;
using System.IO;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The teaching chain of Night shift (task teach-chain; data/missions.json "steps"): six steps in order from real commands, skip, a check that is true at once, old saves, a game without Trade and Fit, the data checks.</summary>
    public class TeachTests
    {
        static Simulation Game(out int player, SaveData save = null, params string[] without)
        {
            var data = AppSimTests.RepoData();
            var systems = FeatureList.Systems(data).Where(s => !without.Contains(s.GetType().Name)).ToArray();
            var sim = new Simulation(1, systems);
            player = NewGame.Start(sim, data, save, 0);
            sim.Step(2);
            return sim;
        }

        static void Do(Simulation sim, int player, string type, Vec2 point = default)
        {
            sim.Send(new Command(type, player, point));
            sim.Step(2);
        }

        static void Dock(Simulation sim, int player) => sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(2).Pos);
        static Orders Orders(Simulation sim, int player) => sim.World.Find<Orders>().Get(player);
        static Stock Hold(Simulation sim, int player) => sim.World.Find<Hold>().Get(player).Items;
        static string Open(Simulation sim, int player) => MissionsFeature.OpenStep(AppSimTests.RepoData(), Orders(sim, player))?.Id;

        [Test]
        public void TheChainWalksTheSixStepsInOrderFromRealCommands()
        {
            var names = FeatureList.Systems(AppSimTests.RepoData()).Select(s => s.GetType().Name).ToList();
            Assume.That(names, Does.Contain("TradeSystem").And.Contain("FitSystem"), "the walk sells and fits: it needs Trade and Fit (the plugins stay removable)");
            var sim = Game(out var p);
            Assert.That((Orders(sim, p).Track, Open(sim, p)), Is.EqualTo(((string)null, "take")), "a new game tracks nothing and the first step is open");
            sim.Step(30);
            Assert.That(Open(sim, p), Is.EqualTo("take"), "nothing moves it on by itself");
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Main));
            Assert.That(Open(sim, p), Is.EqualTo("mine"));
            Hold(sim, p).Add("iron", 39);
            sim.Step(3);
            Assert.That(Open(sim, p), Is.EqualTo("mine"), "39 are not 40");
            Hold(sim, p).Add("iron", 1);
            sim.Step(2);
            Assert.That(Open(sim, p), Is.EqualTo("give"));
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Open(sim, p), Is.EqualTo("give"), "not at the station: refused, not given");
            Dock(sim, p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That((Open(sim, p), Orders(sim, p).Progress), Is.EqualTo(("sell", 40)));
            Hold(sim, p).Add("iron", 30);
            Do(sim, p, "trade.sell:iron");
            Assert.That(Open(sim, p), Is.EqualTo("fit"));
            Do(sim, p, "trade.buy:repair:1");
            Assert.That(Open(sim, p), Is.EqualTo("fit"), "bought is not fitted");
            Do(sim, p, "fit.place:repair:1", new Vec2(1, 0));
            Assert.That(Open(sim, p), Is.EqualTo("fit"), "the step asks for a Shield: another module does not do");
            Do(sim, p, "trade.buy:shield:1");
            Do(sim, p, "fit.place:shield:1", new Vec2(2, 0));
            Assert.That(Open(sim, p), Is.EqualTo("rest"));
            sim.Step(60);
            Assert.That(Open(sim, p), Is.EqualTo("rest"), "only the mission's own hand-in ends it");
            Hold(sim, p).Add("iron", 300);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            var o = Orders(sim, p);
            Assert.That((o.MainDone.Single(), Open(sim, p), o.Step), Is.EqualTo(("night-shift", (string)null, 0)));
        }

        [Test]
        public void AStepFinishesOncePerTickEvenWhenTheNextChecksAreTrueAlready()
        {
            var sim = Game(out var p);
            Hold(sim, p).Add("iron", 40);
            sim.Send(new Command(MissionsFeature.TrackOf(MissionsFeature.Main), p));
            sim.Step(1);
            Assert.That(Orders(sim, p).Step, Is.EqualTo(1), "taken this tick; the full hold is seen in the next one");
            sim.Step(1);
            Assert.That(Open(sim, p), Is.EqualTo("give"), "a check that is already true finishes its step at once");
        }

        [Test]
        public void ATrackedContractDoesNotHideTheStepAndTakingTheOrderStillFinishesIt()
        {
            var sim = Game(out var p);
            Do(sim, p, MissionsFeature.AcceptOf(0));
            Assert.That((Orders(sim, p).Track, Open(sim, p)), Is.EqualTo(("c0", "take")), "the contract is tracked, the first step is still open");
            sim.Step(30);
            Assert.That(Open(sim, p), Is.EqualTo("take"));
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Main));
            Assert.That(Open(sim, p), Is.EqualTo("mine"));
        }

        [Test]
        public void SkipEndsTheChainAndTheMissionGoesOnAsThePlainCollect()
        {
            var sim = Game(out var p);
            Do(sim, p, MissionsFeature.Skip);
            Assert.That((Open(sim, p), Orders(sim, p).Step, Orders(sim, p).Message), Is.EqualTo(((string)null, 6, (string)null)));
            Assert.That(Orders(sim, p).Track, Is.EqualTo("m"), "nothing was tracked: the order is on the HUD now");
            Do(sim, p, MissionsFeature.Skip);
            Assert.That(Orders(sim, p).Message, Is.EqualTo("Nothing to skip."));
            Dock(sim, p);
            Hold(sim, p).Add("iron", 300);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Assert.That(Orders(sim, p).MainDone.Single(), Is.EqualTo("night-shift"));
            Assert.That(Orders(sim, p).Step, Is.Zero);
        }

        [Test]
        public void TheStepIsSavedAndAnOldSaveLoadsWithTheChainFinished()
        {
            var sim = Game(out var p);
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Main));
            Hold(sim, p).Add("iron", 40);
            sim.Step(2);
            var save = GameSave.Capture(sim, p, null, 0);
            Assert.That(save.Missions.Step, Is.EqualTo(2));
            var back = Game(out var p2, save);
            Assert.That((Orders(back, p2).Step, Open(back, p2)), Is.EqualTo((2, "give")), "the chain goes on where it was");

            var data = AppSimTests.RepoData();
            var old = File.ReadAllText(Path.Combine(Root(), "tests", "saves", "v6-lode-antimatter.json")).Trim().Replace("\"done\":\"night-shift\"", "\"done\":\"\"");
            var loaded = Save.Read(old, GameSave.Rules(data));
            Assert.That((loaded.Missions.Done.Count, loaded.Missions.Step), Is.EqualTo((0, MissionsSave.MaxStep)), "version 6 -> 7: a step past any chain");
            var game = Game(out var p3, loaded);
            Assert.That((Orders(game, p3).Step, Open(game, p3)), Is.EqualTo((6, (string)null)), "players already past it are never taught again");
            Assert.That(Orders(game, p3).Track, Is.EqualTo("c0"), "an old save keeps its track");
        }

        [Test]
        public void WithoutTradeAndFitTheirStepsNeverFinishAndNothingBreaks()
        {
            var sim = Game(out var p, null, "TradeSystem", "FitSystem");
            Do(sim, p, MissionsFeature.TrackOf(MissionsFeature.Main));
            Hold(sim, p).Add("iron", 40);
            sim.Step(2);
            Dock(sim, p);
            Do(sim, p, MissionsFeature.GiveOf(MissionsFeature.Main));
            Hold(sim, p).Add("iron", 30);
            Do(sim, p, "trade.sell:iron");
            sim.Step(120);
            Assert.That(Open(sim, p), Is.EqualTo("sell"), "no market: no sale");
            Do(sim, p, MissionsFeature.Skip);
            Assert.That(Open(sim, p), Is.Null, "skip still works");
        }

        [Test]
        public void TheDataIsCheckedLikeTheOtherFields()
        {
            var good = AppSimTests.RepoData().Get(MainMission.Topic()).Single(m => m.Id == "night-shift").Steps;
            Assert.That(good.Select(s => s.Id), Is.EqualTo(new[] { "take", "mine", "give", "sell", "fit", "rest" }));
            Assert.That(good.Select(s => s.Check), Is.EqualTo(new[] { "took", "hold", "given", "event", "event", "" }));
            Assert.That((good[3].EventType, good[3].Command, good[4].EventType, good[4].Command), Is.EqualTo(("cargo.sold", (string)null, "fit.changed", "fit.place:shield:")));
            Assert.That((good[1].Resource, good[1].N), Is.EqualTo(("iron", 40)));
            void Bad(string from, string to)
            {
                var files = new Dictionary<string, string>(AppSimTests.RepoFiles());
                Assert.That(files["missions"], Does.Contain(from), from);
                files["missions"] = files["missions"].Replace(from, to);
                Assert.Throws<DataException>(() => DataSet.Load(files, FeatureList.Topics()), to);
            }
            Bad("\"took\": 1", "\"swum\": 1");
            Bad("\"took\": 1", "\"took\": 2");
            Bad("\"took\": 1", "\"took\": 1, \"given\": 1");
            Bad("\"event\": \"cargo.sold\"", "\"event\": \"\"");
            Bad("\"event\": \"cargo.sold\"", "\"command\": \"fit.place:shield:\"");
            Bad("\"command\": \"fit.place:shield:\"", "\"command\": \"\"");
            Bad("\"hold\": \"iron\", \"n\": 40", "\"hold\": \"iron\", \"n\": 0");
            Bad("\"hold\": \"iron\", \"n\": 40", "\"hold\": \"iron\"");
            Bad("\"hold\": \"iron\", \"n\": 40", "\"hold\": \"unobtainium\", \"n\": 40");
            Bad("\"given\": 1", "\"given\": 1, \"n\": 5");
            Bad("\"id\": \"mine\"", "\"id\": \"take\"");
            Bad("\"do\": \"Mine 40 Iron in the belt\"", "\"do\": \"\"");
        }

        static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(here));
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            Assert.That(dir, Is.Not.Null, "repository root not found");
            return dir.FullName;
        }
    }
}
