using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Paints.Sim;
using GD.Features.Skills.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Wakeful side story (data/missions.json "side", docs/design/08-progress.md → Side missions): four missions beside the main one, with its own order, the paint Raspberry at its end. Missions, Lairs, Combat,
    /// Paints and Skills meet here by their events.</summary>
    public class SideMissionTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission[] All = Data.Get(MainMission.Topic()).ToArray();
        static readonly string[] Story = { "raiders-belt", "where-sleep", "oru-again", "quiet-one" };
        static MainMission Of(string id) => All.Single(m => m.Id == id);
        static string[] MainBefore(string id) => All.Where(m => !m.Side).Select(m => m.Id).TakeWhile(m => m != id).ToArray();

        /// <summary>Runs first in the tick and says what it is told to, as a feature before Missions would.</summary>
        sealed class Shout : ISystem
        {
            public readonly List<Event> Say = new List<Event>();
            public void Tick(Simulation sim) { foreach (var e in Say) sim.Emit(e); Say.Clear(); }
        }

        Simulation sim;
        Shout shout;
        int player;
        readonly List<string> heard = new List<string>();

        void Game(string system, IEnumerable<string> done, System.Action<SaveData> more = null, Vec2? at = null)
        {
            var save = new SaveData { System = system, X = at?.X ?? 0f, Y = at?.Y ?? 0f };
            if (at == null) { var start = GD.Features.Sol.Sim.SolFeature.Entry(Data, system).Start; save.X = start.X; save.Y = start.Y; }
            save.Missions.Done.AddRange(done);
            more?.Invoke(save);
            Load(system, save);
        }

        void Load(string system, SaveData save)
        {
            shout = new Shout();
            sim = new Simulation(1, new ISystem[] { shout }.Concat(FeatureList.Systems(Data, true, system)).ToArray());
            player = NewGame.Start(sim, Data, save, 0);
            heard.Clear();
            Step(2);
        }

        void Step(int ticks = 1)
        {
            for (var i = 0; i < ticks; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Entity == player) heard.Add(e.Type);
            }
        }

        void Say(string type, int entity = 0) { shout.Say.Add(new Event(type, entity == 0 ? player : entity)); Step(); }
        void Send(string type) { sim.Send(new Command(type, player)); Step(); }

        ref Orders Now => ref sim.World.Find<Orders>().Get(player);
        string[] Open { get { var o = Now; return All.Where((m, i) => MissionsFeature.IsOpen(All, o, i)).Select(m => m.Id).ToArray(); } }
        SaveData Saved() => GameSave.Capture(sim, player, new SaveData(), 0);
        int Lode => sim.World.Find<Wallet>().Get(player).Lode;
        int Gems => sim.World.Find<Antimatter>().Has(player) ? sim.World.Find<Antimatter>().Get(player).Amount : 0;
        bool HasPaint(string id) => PaintsFeature.Owns(Data, sim.World, player, id);

        [Test]
        public void TheFourAreSideMissionsOfTheWakefulWithTheWordsNumbersAndOrderTheUserChose()
        {
            Assert.That(All.Where(m => m.Arc == "wakeful").Select(m => m.Id), Is.EqualTo(Story));
            Assert.That(Story.Select(id => Of(id).Side), Is.All.True);
            Assert.That(Story.Select(id => (Of(id).Arc, Of(id).Rec, Of(id).Lode, Of(id).Antimatter)), Is.EqualTo(new[] { ("wakeful", 2, 400, 5), ("wakeful", 10, 5000, 15), ("wakeful", 15, 22000, 25), ("wakeful", 24, 38000, 30) }));
            Assert.That(Story.Select(id => string.Join(" ", Of(id).After)), Is.EqualTo(new[] { "night-shift", "sieve", "where-sleep other-side", "oru-again" }));
            Assert.That(Story.Select(id => Of(id).Objective()), Is.EqualTo(new[] { "destroy the Wakeful ship", "fly to where they sleep", "destroy Oru", "destroy the Quiet One" }));
            Assert.That(Story.Select(id => Of(id).Chapter), Is.All.Null, "no chapter's");
            var mars = GD.Features.Sol.Sim.StarSystem.Find(Data, "sol").Homes.Single(h => h.Id == "mars-belt");
            Assert.That((Of("raiders-belt").Kill, Of("raiders-belt").Goal.At), Is.EqualTo(("mili", mars.At)));
            foreach (var id in new[] { "oru-again", "quiet-one" })
            {
                var lair = Data.Get(GD.Features.Lairs.Sim.LairPlan.Topic()).Single(l => l.Id == Of(id).Lair);
                Assert.That((lair.System, lair.At), Is.EqualTo((Of(id).Goal.SystemId, Of(id).Goal.At)), id);
            }
        }

        [Test]
        public void EachOpensAfterTheOneBeforeItAndWhatItNamesOneAtATime()
        {
            Game("sol", new string[0]);
            Assert.That(Open, Is.Empty, "a new game");
            Game("sol", new[] { "night-shift" });
            Assert.That(Open, Is.EqualTo(new[] { "raiders-belt" }));
            Game("sol", MainBefore("go-on"));
            Assert.That(Open, Is.EqualTo(new[] { "voice-dark", "missing-sun", "raiders-belt" }), "far ahead: the first of each story is open, the rest wait their turn");
            Game("sol", MainBefore("pulse").Append("raiders-belt"));
            Assert.That(Open, Is.EqualTo(new[] { "where-sleep" }), "after the Sieve");
            Game("sol", MainBefore("sieve").Append("raiders-belt"));
            Assert.That(Open, Is.Empty, "not before it");
            Game("sol", MainBefore("other-side").Concat(new[] { "raiders-belt", "where-sleep" }));
            Assert.That(Open, Is.Empty, "Oru waits for The other side");
            Game("sol", MainBefore("home-aurelite").Concat(new[] { "raiders-belt", "where-sleep" }));
            Assert.That(Open, Is.EqualTo(new[] { "oru-again" }));
            Game("sol", MainBefore("home-aurelite").Concat(new[] { "raiders-belt", "where-sleep", "oru-again" }));
            Assert.That(Open, Is.EqualTo(new[] { "quiet-one" }));
        }

        [Test]
        public void ASideMissionDoneOutOfOrderInASaveLeavesTheOneBeforeItOpen()
        {
            Game("sol", MainBefore("home-aurelite").Append("where-sleep"));
            Assert.That(Open, Is.EqualTo(new[] { "raiders-belt" }));
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "where-sleep" }));
            Say(MissionsFeature.Killed + "mili");
            Assert.That(Open, Is.EqualTo(new[] { "oru-again" }), "the one done is not done again");
        }

        [Test]
        public void ItIsAnOrderOfItsOwnWithAFlagAndTrackingAndNoContractSlot()
        {
            Game("sol", new[] { "night-shift" });
            var flags = new List<OrderFlag>();
            var bearings = new Bearings("sol", "sol", _ => 0);
            OrderFlags.Of(Data, Now, bearings, flags);
            Assert.That(flags.Select(f => (f.Order, f.System, f.Kind, f.Title)), Does.Contain(("s:raiders-belt", "sol", FlagKinds.Hunt, "Raiders at the belt")));
            Assert.That(flags.First().Order, Is.EqualTo("m"), "the main one first");
            Send(MissionsFeature.TrackOf("s:raiders-belt"));
            Assert.That((Now.Track, Now.Message), Is.EqualTo(("s:raiders-belt", (string)null)));
            Send(MissionsFeature.TrackOf("s:quiet-one"));
            Assert.That((Now.Track, Now.Message), Is.EqualTo(("s:raiders-belt", "Nothing to track.")), "a closed one is no order");
            Send(MissionsFeature.GiveOf("s:raiders-belt"));
            Assert.That(Now.MainDone, Is.EqualTo(new[] { "night-shift" }), "nothing to hand in");
            Assert.That(Now.Active, Is.Empty);
        }

        [Test]
        public void TheMainMissionStaysTrackedWhenASideOneOpens()
        {
            Game("sol", new string[0]);
            Send(MissionsFeature.TrackOf("m"));
            Game("sol", new string[0], s => { s.Stock.Add(new Stocked("cargo", 1, 1)); s.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("cargo", 1, 2) } }); s.Missions.Track = "m"; s.Missions.Progress = 114; });
            var docks = sim.World.Docks;
            for (var id = 1; id < sim.World.NextId; id++)
                if (docks.Has(id) && docks.Get(id).Name == "Earth Station") sim.World.Bodies.Set(player, Body.At(sim.World.Bodies.Get(id).Pos));
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 1);
            Send(MissionsFeature.GiveOf("m"));
            Step();
            Assert.That(Now.MainDone, Is.EqualTo(new[] { "night-shift" }));
            Assert.That((Now.Track, Open.Single()), Is.EqualTo(("m", "raiders-belt")));
        }

        [Test]
        public void TheLoneWakefulNearMarsDestroyedByThePlayerFinishesTheFirst()
        {
            var home = Of("raiders-belt").Goal.At;
            Game("sol", new[] { "night-shift" }, s => { s.Stock.Add(new Stocked("laser", 1, 1)); s.Setups.Add(new ShipSetup { Ship = "nano", Fitting = new List<Placed> { new Placed("laser", 1, Ships.Find(Data, "nano").Shape.Inner + Ships.Find(Data, "nano").Shape.Engines) } }); });
            var world = sim.World;
            var near = Enumerable.Range(1, world.NextId - 1).Where(id => world.Npcs.Has(id) && world.Bodies.Has(id) && (world.Bodies.Get(id).Pos - home).Length < 90f).ToArray();
            var lone = near.FirstOrDefault(id => world.Npcs.Get(id).FoeId == "mili");
            Assert.That(lone, Is.Not.Zero, "the lone Wakeful of the mars-belt home");
            sim.World.Bodies.Set(player, Body.At(world.Bodies.Get(lone).Pos + new Vec2(0f, -8f)));
            for (var i = 0; i < 600 && !heard.Contains(MissionsFeature.DoneOf("raiders-belt")); i++)
            {
                var fighters = world.Find<Fighter>();   // one hit is enough: the fight itself is FirstFightTests'
                if (fighters.Has(lone)) { fighters.Get(lone).Shield = 0f; fighters.Get(lone).Hp = System.Math.Min(fighters.Get(lone).Hp, 1f); sim.Send(new Command(Combat.Fire, lone)); }
                Step();
            }
            Assert.That(heard, Does.Contain("enemy.killed:mili"));
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "raiders-belt" }));
        }

        [Test]
        public void ItPaysAndSaysSoAndNeverTouchesTheMainMission()
        {
            Game("sol", MainBefore("copper"), s => { s.Missions.Progress = 1; s.Missions.Track = "s:raiders-belt"; });
            var (lode, am, progress, step) = (Lode, Gems, Now.Progress, Now.Step);
            Say(MissionsFeature.Killed + "mili", 999);
            Say(MissionsFeature.Killed + "kiter");
            Say(MissionsFeature.ShipDestroyed);
            Assert.That(Now.SideDone, Is.Empty, "another's kill, another foe, any wreck");
            Say(MissionsFeature.Killed + "mili");
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "raiders-belt" }));
            Step();   // Trade folds what was earned into the purse
            Assert.That((Lode - lode, Gems - am), Is.EqualTo((400, 5)));
            Assert.That(heard, Does.Contain(MissionsFeature.MissionDone).And.Contain("mission.done:raiders-belt"));
            Assert.That(heard.Count(t => t == MissionsFeature.MissionDone), Is.EqualTo(1));
            Assert.That((Now.MainDone.Count, Now.Progress, Now.Step, MissionsFeature.Current(All, Now).Id), Is.EqualTo((2, progress, step, "copper")));
            Assert.That(Now.Track, Is.EqualTo("m"), "nothing of the story is open: the HUD goes back to the main one");
            Step(5);
            Assert.That(Lode - lode, Is.EqualTo(400), "once");
        }

        [Test]
        public void AKillInAnotherSystemDoesNotCount()
        {
            Game("sieve", MainBefore("copper"));
            Say(MissionsFeature.Killed + "mili");
            Assert.That(Now.SideDone, Is.Empty);
        }

        [Test]
        public void WhereTheySleepIsFoundByFlyingThere()
        {
            var goal = Of("where-sleep").Goal;
            Game("lastlight", MainBefore("pulse").Append("raiders-belt"));
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "raiders-belt" }), "at the arrival: not found");
            sim.World.Bodies.Set(player, Body.At(goal.At + new Vec2(goal.Radius - 2f, 0f)));
            Step(2);
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "raiders-belt", "where-sleep" }));
            Assert.That(heard, Does.Contain("mission.done:where-sleep"));
        }

        [Test]
        public void ABossBeatenBeforeItsMissionWasOpenDoesNotCountAndIsKnownToBeAway()
        {
            Game("fence", MainBefore("pulse").Append("raiders-belt"));
            Say("lair.beaten:oru");
            Assert.That(Now.SideDone, Is.EqualTo(new[] { "raiders-belt" }));
            Assert.That(sim.World.Find<Fallen>().Get(player).At("oru"), Is.EqualTo(WallClock.Second(sim)).Within(1));
            Game("fence", MainBefore("home-aurelite").Concat(new[] { "raiders-belt", "where-sleep" }), s => s.Lairs.Add(new LairDeath("oru", 0)));
            Assert.That(sim.World.Find<Fallen>().Get(player).At("oru"), Is.Zero, "from the save");
            var ahead = Saved();
            ahead.Lairs = new List<LairDeath> { new LairDeath("oru", 999999) };
            Load("fence", ahead);
            Assert.That(sim.World.Find<Fallen>().Get(player).At("oru"), Is.LessThan(5), "a clock set back: he died just now");
            Assert.That(Open, Is.EqualTo(new[] { "oru-again" }));
        }

        [Test]
        public void TheTwoHuntsCountOnlyTheirOwnBossAndTheLastGivesRaspberryAndASkillPoint()
        {
            Game("fence", MainBefore("home-aurelite").Concat(new[] { "raiders-belt", "where-sleep" }), s => s.Missions.Track = "s:oru-again");
            Say("lair.beaten:quiet");
            Say("lair.beaten:oru", 999);
            Assert.That(Now.SideDone.Count, Is.EqualTo(2));
            var lode = Lode;
            Say("lair.beaten:oru");
            Step();
            Assert.That((Now.SideDone.Last(), Lode - lode, Now.Track), Is.EqualTo(("oru-again", 22000, "s:quiet-one")), "the HUD goes on with the story");
            Step(3);
            Assert.That(HasPaint("red"), Is.False);
            Say("lair.beaten:quiet");
            Step(3);
            Assert.That((Now.SideDone.Last(), Now.Track), Is.EqualTo(("quiet-one", "m")));
            Assert.That(heard, Does.Contain("thread.done:wakeful").And.Contain("paint.earned"));
            Assert.That((HasPaint("red"), HasPaint("night")), Is.EqualTo((true, false)), "Ultraviolet is the Hush's");
            Assert.That(sim.World.Find<SkillTree>().Get(player).Givers, Does.Contain("quiet-one"));
        }

        [TestCase("pulse")]
        [TestCase("map-wrecks")]
        [TestCase("go-on")]
        [TestCase("quiet-one")]
        public void TheEndOfAChapterAndOfTheStoryGivesASkillPointAlsoInASaveThatHasItDone(string mission)
        {
            Game("sol", new[] { mission });
            Assert.That(sim.World.Find<SkillTree>().Get(player).Givers, Is.EqualTo(new[] { mission }));
            Assert.That(Data.Get(SkillTuning.Topic()).Single().Givers.Select(g => g.Event), Does.Contain(MissionsFeature.DoneOf(mission)));
        }

        [Test]
        public void TheSaveKeepsWhatIsDoneAndTrackedAndAnOldSaveWithTheStoryDoneHasThePaint()
        {
            Game("sol", MainBefore("pulse").Append("raiders-belt"), s => s.Missions.Track = "s:where-sleep");
            var save = Saved();
            Assert.That(save.Missions.Done, Is.EqualTo(MainBefore("pulse").Append("raiders-belt")));
            Assert.That(save.Missions.Track, Is.EqualTo("s:where-sleep"));
            var text = GD.Core.Sim.Save.Write(save, GameSave.Rules(Data));
            Load("sol", GD.Core.Sim.Save.Read(text, GameSave.Rules(Data)));
            Assert.That((Now.SideDone.Single(), Now.Track, Now.MainDone.Count, Open.Single()), Is.EqualTo(("raiders-belt", "s:where-sleep", 5, "where-sleep")));
            Assert.That(HasPaint("red"), Is.False);

            Game("sol", MainBefore("home-aurelite").Concat(Story), s => s.Missions.Track = "s:quiet-one");
            Step(3);
            Assert.That(Now.Track, Is.EqualTo("m"), "a mission done is tracked no more");
            Assert.That(HasPaint("red"), Is.True);
            Assert.That(Saved().Paints, Does.Contain("red"));
        }

        [Test]
        public void ASideMissionFillsALineOfTheHistoryButNoChapter()
        {
            var book = new Book();
            Game("sol", All.Where(m => m.Chapter == "Milky Way").Select(m => m.Id).Concat(Story));
            foreach (var s in sim.Systems) if (s is MissionsSystem missions) missions.Tally(sim, player, book);
            Assert.That((book.Numbers["learned"], book.Numbers["chapters"]), Is.EqualTo((All.Count(m => m.Chapter == "Milky Way") + 4, 1)));
        }

        sealed class Book : ITallyBook
        {
            public readonly Dictionary<string, int> Numbers = new Dictionary<string, int>();
            public void Number(string counter, int value) => Numbers[counter] = value;
            public void Member(string counter, int place) { }
        }
    }
}
