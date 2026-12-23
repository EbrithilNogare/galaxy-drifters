using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Scenarios;
using NUnit.Framework;

namespace GD.DevTools.Scenarios.Tests
{
    public class ScenarioTests
    {
        // Single quotes stand for double quotes.
        static string Q(string s) => s.Replace('\'', '"');

        static Simulation Game(ulong seed) => NewGame.Bare(seed, GD.App.Sim.Tests.AppSimTests.RepoData(), out _); // a bare world: these tests count entities

        static ScenarioResult Run(string json) => ScenarioRun.Start(Scenario.Parse(Q(json)), Game).Run();

        /// <summary>Emits "ship.arrived" for entity 1 at tick 5, so event expectations have something to see.</summary>
        sealed class Beeper : ISystem
        {
            public void Tick(Simulation sim) { if (sim.Tick == 5) sim.Emit(new Event("ship.arrived", 1, 0, new Vec2(2, 3), 1.5f)); }
        }

        const string Drift = "{'start':{'seed':3,'bodies':[{'pos':[1,2],'vel':[3,0]}]},'steps':[" +
            "{'at':0,'snapshot':'start'},{'at':30,'expect':{'path':'entities[id=2].pos[0]','value':4,'tolerance':0.01}}," +
            "{'at':30,'expect':{'path':'entities[id=2].pos[1]','value':2}},{'at':30,'snapshot':'later'}]}";

        [Test]
        public void ARunMovesBodiesAndPassesExpectations()
        {
            var r = Run(Drift);
            Assert.That(r.Ok, Is.True, string.Join("; ", r.Failures));
            Assert.That((r.Ticks, r.Checked, r.Snapshots.Select(s => s.Name)), Is.EqualTo((30, 2, new[] { "start", "later" })));
            Assert.That(r.Snapshots[1].State.Need("tick").AsInt(), Is.EqualTo(30));
        }

        [Test]
        public void TheSameScenarioTwiceGivesTheSameHashAndState()
        {
            var a = Run(Drift);
            var b = Run(Drift);
            Assert.That(a.Hash, Is.EqualTo(b.Hash));
            Assert.That(a.Snapshots[1].State.ToString(), Is.EqualTo(b.Snapshots[1].State.ToString()));
            Assert.That(Run(Drift.Replace("'seed':3", "'seed':4")).Hash, Is.Not.EqualTo(a.Hash), "the seed is part of the run");
        }

        [Test]
        public void AFailedExpectationSaysTheStepAndTheValuesAndTheRunGoesOn()
        {
            var r = Run("{'start':{'seed':1},'steps':[{'at':10,'expect':{'path':'tick','value':11}}," +
                "{'at':10,'expect':{'path':'entities[0].pos[0]','value':0.5,'tolerance':0.1}},{'at':20,'expect':{'path':'tick','value':20}}]}");
            Assert.That(r.Failures.Select(f => f.Step), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(r.Failures[0].ToString(), Is.EqualTo("steps[0] (tick 10): tick is 10, expected 11 ± 0.001"));
            Assert.That(r.Failures[1].Message, Does.Contain("is 0.0, expected 0.5 ± 0.1"));
            Assert.That(r.Checked, Is.EqualTo(3));
        }

        [TestCase("0.5", "0.5", true)]
        [TestCase("0.5", "0.55", false)]
        [TestCase("0.5", "0.45", false)]
        public void AToleranceIsAbsoluteAndBothSidesCount(string actualX, string value, bool ok)
        {
            var r = Run("{'start':{'seed':1,'bodies':[{'pos':[" + actualX + ",0]}]},'steps':[{'at':1,'expect':{'path':'entities[id=2].pos[0]','value':" + value + ",'tolerance':0.01}}]}");
            Assert.That(r.Ok, Is.EqualTo(ok));
        }

        [Test]
        public void BoundsTextAndMissingPaths()
        {
            var r = Run("{'start':{'seed':1},'steps':[{'at':3,'expect':{'path':'tick','min':3,'max':3}},{'at':3,'expect':{'path':'tick','max':2}}," +
                "{'at':3,'expect':{'path':'hash','value':'nope'}},{'at':3,'expect':{'path':'entities[id=9].pos','min':1}},{'at':3,'expect':{'path':'entities[5]','min':1}},{'at':3,'expect':{'path':'speed','min':1}}]}");
            Assert.That(r.Failures.Select(f => f.Step), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(r.Failures[0].Message, Does.Contain("tick is 3, expected at most 2"));
            Assert.That(r.Failures[2].Message, Does.Contain("no item with id=9"));
            Assert.That(r.Failures[3].Message, Does.Contain("1 item(s), no [5]"));
            Assert.That(r.Failures[4].Message, Does.Contain("has no \"speed\""));
        }

        [Test]
        public void EventsSeenSoFarAreCountedAndFiltered()
        {
            var s = Scenario.Parse(Q("{'start':{'seed':1},'steps':[{'at':4,'expect':{'event':'ship.arrived','count':0}},{'at':6,'expect':{'event':'ship.arrived'}}," +
                "{'at':6,'expect':{'event':'ship.arrived','entity':1,'count':1}},{'at':6,'expect':{'event':'ship.arrived','entity':2}},{'at':6,'expect':{'event':'ship.lost'}}]}"));
            var r = ScenarioRun.Start(s, seed => new Simulation(seed, new Beeper())).Run();
            Assert.That(r.Failures.Select(f => f.Step), Is.EqualTo(new[] { 3, 4 }));
            Assert.That(r.Failures[0].Message, Does.Contain("seen 0 time(s) so far, expected at least 1"));
            Assert.That((r.Events.Count, r.Events[0].Tick, r.Events[0].Type, r.Events[0].Value), Is.EqualTo((1, 5, "ship.arrived", 1.5f)));
        }

        [Test]
        public void ACommandSentAtATickRunsInTheNextOne()
        {
            var s = Scenario.Parse(Q("{'start':{'seed':1},'steps':[{'at':2,'command':{'type':'move.to','entity':1,'point':[5,6]}},{'at':2,'snapshot':'a'},{'at':3,'snapshot':'b'}]}"));
            var r = ScenarioRun.Start(s, Game).Run();
            Assert.That(r.Snapshots[0].State.Need("commands").Count, Is.EqualTo(0));
            var ran = r.Snapshots[1].State.Need("commands").Items[0];
            Assert.That((ran.Need("type").AsString(), ran.Need("entity").AsInt(), ran.Need("point").Items[1].AsFloat()), Is.EqualTo(("move.to", 1, 6f)));
        }

        [TestCase("not json", "not JSON")]
        [TestCase("[]", "expected an object")]
        [TestCase("{'steps':[]}", "start is missing")]
        [TestCase("{'start':{'seed':1}}", "steps is missing")]
        [TestCase("{'start':{'seed':1},'steps':[],'stpes':1}", "unknown key \"stpes\"")]
        [TestCase("{'version':2,'start':{'seed':1},'steps':[]}", "only version 1")]
        [TestCase("{'start':{'seed':-1},'steps':[]}", "start.seed: must be 0 or more")]
        [TestCase("{'start':{'seed':1.5},'steps':[]}", "start.seed")]
        [TestCase("{'start':{'seed':1,'save':'x.json'},'steps':[]}", "start.save: not yet")]
        [TestCase("{'start':{'seed':1,'fixture':'x'},'steps':[]}", "start.fixture: not yet")]
        [TestCase("{'start':{'seed':1,'bodies':[{'pos':[1]}]},'steps':[]}", "expected [x, y]")]
        [TestCase("{'name':'a/b','start':{'seed':1},'steps':[]}", "name: \"a/b\"")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'x'},{'at':2,'snapshot':'x'}]}", "steps[1].snapshot: \"x\" is already used by steps[0]")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'../x'}]}", "steps[0].snapshot")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':5,'snapshot':'a'},{'at':4,'snapshot':'b'}]}", "steps[1].at: 4 is before steps[0]")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':-1,'snapshot':'a'}]}", "steps[0].at: -1 is outside")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':99999999,'snapshot':'a'}]}", "steps[0].at")]
        [TestCase("{'start':{'seed':1},'steps':[{'snapshot':'a'}]}", "steps[0].at is missing")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1}]}", "steps[0]: needs exactly one of command, expect, snapshot (found 0)")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','command':{'type':'x'}}]}", "found 2")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'command':{'entity':1}}]}", "steps[0].command.type is missing")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'command':{'type':'x','pont':[1,1]}}]}", "unknown key \"pont\"")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'command':{'type':'x','point':[1,'a']}}]}", "expected a number")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'camera':{},'snapshot':'a'}]}", "steps[0].camera: not yet")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'b','differs':'a'},{'at':2,'snapshot':'a'}]}", "steps[0].differs: \"a\" is not an earlier snapshot")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':1},'differs':'a'}]}", "steps[0].differs: only a snapshot")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':0,'snapshot':'a'},{'at':1,'expect':{'path':'tick','value':1e40}}]}", "steps[1].expect.value")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','min':-1e40}}]}", "steps[0].expect.min")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':1,'tolerance':1e99}}]}", "steps[0].expect.tolerance")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'value':1}}]}", "exactly one of path")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick'}}]}", "needs a value, or min")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':1,'max':2}}]}", "value cannot go with min or max")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':[1]}}]}", "a value is a number")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'a[','value':1}}]}", "a [ has no ]")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'a..b','value':1}}]}", "a name is missing")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'a[x]','value':1}}]}", "neither a number nor key=value")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':'a','tolerance':1}}]}", "only a number value has a tolerance")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'event':'x','count':1,'min':1}}]}", "count cannot go with min or max")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'event':'x','min':3,'max':2}}]}", "min at most max")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':5}]}", "steps[0].screen: expected a string")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'La b'}]}", "steps[0].screen")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenAt':'1'}]}", "steps[0].screenAt: expected a number")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenAt':1e40}]}", "steps[0].screenAt")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenAt':61}]}", "more than 60 seconds")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenTab':3}]}", "steps[0].screenTab: expected a string")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenTab':'Cr aft'}]}", "steps[0].screenTab")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screenAt':1}]}", "need a screen")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screenTab':'Craft'}]}", "need a screen")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'command':{'type':'x'},'screen':'Lab'}]}", "belong to a snapshot")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'expect':{'path':'tick','value':1},'screenAt':2}]}", "belong to a snapshot")]
        [TestCase("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','scren':'Lab'}]}", "unknown key \"scren\"")]
        public void AnInvalidScenarioIsRefusedWithWhereAndWhy(string json, string says)
        {
            var e = Assert.Throws<ScenarioException>(() => Scenario.Parse(Q(json)));
            Assert.That(e.Message, Does.Contain(says));
        }

        [Test]
        public void ASnapshotMayAskTheRealBuildToShowAScreenAndTheOtherRunnersIgnoreIt()
        {
            var json = "{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a','screen':'Lab','screenAt':0.3,'screenTab':'Craft'},{'at':2,'snapshot':'b','screen':''},{'at':3,'snapshot':'c'},{'at':4,'snapshot':'d','screen':'Trade','screenAt':-1}]}";
            var scenario = Scenario.Parse(Q(json));
            var steps = scenario.Steps;
            Assert.That((steps[0].Screen, steps[0].ScreenAt, steps[0].ScreenTab), Is.EqualTo(("Lab", 0.3f, "Craft")));
            Assert.That((steps[1].Screen, steps[1].ScreenTab), Is.EqualTo(("", (string)null)), "an empty screen closes the open one");
            Assert.That((steps[2].Screen, steps[2].ScreenAt), Is.EqualTo(((string)null, -1f)), "no screen: the GUI is left as it is");
            Assert.That(steps[3].ScreenAt, Is.EqualTo(-1f), "negative: the animation runs");
            var run = ScenarioRun.Start(scenario, Game).Run();
            Assert.That((run.Ok, run.Snapshots.Count), Is.EqualTo((true, 4)));
            var first = ScenarioRun.Start(scenario, Game);
            Assert.That(first.Advance(out var snap) && snap.Screen == "Lab" && snap.ScreenAt == 0.3f && snap.ScreenTab == "Craft", Is.True, "the snapshot hands the request to the host");
        }

        [Test]
        public void TheErrorOfAStepCarriesItsIndex()
        {
            var e = Assert.Throws<ScenarioException>(() => Scenario.Parse(Q("{'start':{'seed':1},'steps':[{'at':1,'snapshot':'a'},{'at':2,'snapshot':'b'},{'at':3,'snapshot':7}]}")));
            Assert.That((e.Step, e.Message), Is.EqualTo((2, "steps[2].snapshot: expected a string, found a number")));
        }

        [Test]
        public void HostileScenariosAreStoppedByTheirLimits()
        {
            Assert.Throws<ScenarioException>(() => Scenario.Parse(new string('[', 100)), "depth");
            Assert.Throws<ScenarioException>(() => Scenario.Parse("{\"start\":{\"seed\":1},\"steps\":[],\"x\":\"" + new string('a', Scenario.MaxLength) + "\"}"), "length");
            var many = string.Join(",", Enumerable.Repeat("{\"at\":1,\"command\":{\"type\":\"x\"}}", Scenario.MaxSteps + 1));
            var e = Assert.Throws<ScenarioException>(() => Scenario.Parse("{\"start\":{\"seed\":1},\"steps\":[" + many + "]}"));
            Assert.That(e.Message, Does.Contain("steps: at most"));
        }

        [Test]
        public void ADataHashOfOtherDataIsRefusedAndTheSameOneRuns()
        {
            var s = Scenario.Parse(Q("{'start':{'seed':1,'dataHash':'aaaa'},'steps':[]}"));
            Assert.That(Assert.Throws<ScenarioException>(() => ScenarioRun.Start(s, Game, "bbbb")).Message, Does.Contain("start.dataHash"));
            Assert.That(ScenarioRun.Start(s, Game, "aaaa").Run().Ok, Is.True);
            Assert.That(ScenarioRun.Start(s, Game).Run().Ok, Is.True, "a host without a hash does not check");
        }

        [Test]
        public void ARecordedRunReplaysToTheSameState()
        {
            var recorder = new CommandRecorder();
            var sim = NewGame.Create(7, GD.App.Sim.Tests.AppSimTests.RepoData(), out var player, recorder);
            sim.World.Bodies.Get(player).Vel = new Vec2(0.5f, 0.25f);
            sim.Step(10);
            sim.Send(new Command("move.to", player, new Vec2(1.25f, -3f)));
            sim.Step(5);
            sim.Send(new Command("move.to", player, new Vec2(9f, 0.1f)));
            sim.Step(20);
            var text = recorder.Export(7, "abcd", sim.Tick);
            var replayed = ScenarioRun.Start(Scenario.Parse(text), seed => NewGame.Create(seed, GD.App.Sim.Tests.AppSimTests.RepoData(), out _), "abcd"); // the whole game, pilots and all
            Assert.That(text, Does.Contain("\"at\":10,\"command\"").And.Contain("\"at\":15,\"command\""));
            replayed.Sim.World.Bodies.Get(player).Vel = new Vec2(0.5f, 0.25f); // the recorded run set this by hand: no command carries it yet
            var r = replayed.Run();
            Assert.That((r.Ticks, r.Snapshots[0].Name, r.Hash), Is.EqualTo((sim.Tick, "end", sim.Hash().ToString("x16"))));
        }

        [Test]
        public void ACommandTheRulesSendThemselvesIsNotRecordedSoReplayDoesNotDoubleIt()
        {
            var recorder = new CommandRecorder();
            var sim = NewGame.Create(3, GD.App.Sim.Tests.AppSimTests.RepoData(), out _, recorder);
            sim.Step(2);
            sim.Send(new Command("pickup.take", 6)); // a click on a rock: Core's Errands answer by sending the ship a move.to of their own
            sim.Step(300);
            var text = recorder.Export(3, null, sim.Tick);
            Assert.That(text, Does.Contain("pickup.take").And.Not.Contain("move.to"), "only the click is recorded");
            var r = ScenarioRun.Start(Scenario.Parse(text), seed => NewGame.Create(seed, GD.App.Sim.Tests.AppSimTests.RepoData(), out _)).Run();
            Assert.That(r.Hash, Is.EqualTo(sim.Hash().ToString("x16")), "the replay does the same without the doubled command");
        }

        [Test]
        public void StartSystemStartsTheGameInThatSystemWithTheStartKitAndAHostThatCannotRefusesIt()
        {
            var text = Q("{'start':{'seed':1,'system':'narrows'},'steps':[{'at':3,'expect':{'path':'entities[id=1].pos[0]','value':0}}]}");
            var data = GD.App.Sim.Tests.AppSimTests.RepoData();
            var scenario = Scenario.Parse(text);
            Assert.That(scenario.System, Is.EqualTo("narrows"));
            var run = ScenarioRun.Start(scenario, (seed, system) => system == null ? NewGame.Create(seed, data, out _) : NewGame.In(system, seed, data, out _));
            Assert.That(GD.Features.Sol.Sim.SolFeature.Of(run.Sim).Id, Is.EqualTo("narrows"));
            run.Run();
            Assert.That(run.Failures, Is.Empty);
            var shape = data.Get(Ships.Topic()).First(c => c.Id == "nano").Shape;
            Assert.That(run.Sim.World.Stats.Get(1).Speed, Is.GreaterThan(0f), "the start kit is fitted: the ship flies (a bare save would have no engine)");
            Assert.That(shape.Engines, Is.GreaterThan(0));
            Assert.Throws<ScenarioException>(() => ScenarioRun.Start(scenario, seed => NewGame.Create(seed, data, out _)), "a host that starts only in the start system says so");
            Assert.Throws<ScenarioException>(() => Scenario.Parse(Q("{'start':{'seed':1,'system':''},'steps':[]}")));
        }

        [Test]
        public void TheMapDrawsEveryBodyWithItsNumberAndVelocity()
        {
            var svg = MapSvg.Draw(Run(Drift).Snapshots[1].State, "drift & <test>");
            Assert.That(svg, Does.StartWith("<svg").And.Contain("#1 (0, 0)").And.Contain("#2 (4, 2)").And.Contain("drift &amp; &lt;test&gt;").And.Contain("tick 30"));
            Assert.That(svg.Split('\n').Count(l => l.StartsWith("<circle", System.StringComparison.Ordinal)), Is.EqualTo(2));
            Assert.That(svg, Does.Contain("stroke-dasharray"), "the moving body has a velocity arrow");
        }

        [Test]
        public void TheDataHashIsTheSameForTheSameText() =>
            Assert.That((DataHash.Of("a"), DataHash.Of("a") == DataHash.Of("b")), Is.EqualTo(("af63dc4c8601ec8c", false)));
    }
}
