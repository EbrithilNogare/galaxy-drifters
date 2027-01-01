using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using GD.Features.Paints.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Umbra's and the Hush's missions run beside the main story of Shroud (docs/design/08-progress.md → Side missions): what opens when, the glass handed in a part at a time, the harbour's technology, and the saves made
    /// while the six stood in the main list.</summary>
    public class ShroudThreadsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly MainMission[] All = Data.Get(MainMission.Topic()).ToArray();
        static readonly string[] Main = All.Where(m => !m.Side).Select(m => m.Id).ToArray();
        /// <summary>The one list saves before version 19 knew, written out: today's data must not change it.</summary>
        internal static readonly string[] OldOrder = ("night-shift past-mars copper impossible-star sieve pulse other-side home-aurelite three-four slowly-wehla burn map-wrecks out-dark lights-off tesk-ledger voice-dark "
            + "to-keep-the-relay tesk-price their-harbour missing-sun what-is-left the-listener glass-hums go-on").Split(' ');
        static readonly (string id, string[] after)[] Six =
        {
            ("voice-dark", new[] { "tesk-ledger" }), ("their-harbour", new[] { "voice-dark", "tesk-price" }), ("the-listener", new[] { "their-harbour" }),
            ("missing-sun", new[] { "tesk-price" }), ("what-is-left", new[] { "missing-sun" }), ("glass-hums", new[] { "what-is-left" }),
        };
        static MainMission Of(string id) => All.Single(m => m.Id == id);
        static StarSystem Setik => StarSystem.Find(Data, "setik");
        static Vec2 Folio => Setik.Stations.Single(s => s.Name == "Folio Station").At;

        Simulation sim;
        int player;
        readonly List<string> heard = new List<string>();

        static SaveData Save(string system, Vec2 at, IEnumerable<string> done, string track = "m")
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000, Missions = new MissionsSave { Done = done.ToList(), Track = track } };
            var kit = StartKit.Of(Data);   // with an engine: a ship that cannot fly is never loud
            save.Flying = kit.Ship; save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new ShipSetup { Ship = kit.Ship, Fitting = new List<Placed>(kit.Fitting) });
            return save;
        }

        void Load(SaveData save)
        {
            sim = NewGame.Create(1, Data, out player, save, 0);
            heard.Clear();
            Step(3);
        }

        /// <summary>The game saved as text, read back and built again.</summary>
        string Reload()
        {
            var rules = GameSave.Rules(Data);
            var text = GD.Core.Sim.Save.Write(GameSave.Capture(sim, player, new SaveData(), 0), rules);
            Load(GD.Core.Sim.Save.Read(text, rules));
            return text;
        }

        void Step(int ticks = 1)
        {
            for (var i = 0; i < ticks; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Entity == player) heard.Add(e.Type);
            }
        }

        ref Orders Now => ref sim.World.Find<Orders>().Get(player);
        string Next => MissionsFeature.Current(Data, Now)?.Id;
        bool Done(string id) => MissionsFeature.Done(Now, id);
        string[] Open { get { var o = Now; return Six.Select(s => s.id).Where(id => MissionsFeature.Side(All, o, id) != null).ToArray(); } }
        int Lode => sim.World.Find<Wallet>().Get(player).Lode;
        int Gems => sim.World.Find<Antimatter>() is { } a && a.Has(player) ? a.Get(player).Amount : 0;
        Stock Cargo => sim.World.Find<Hold>().Get(player).Items;
        Stock Salvage => sim.World.Find<Salvage>().Get(player).Items;
        void Send(string command) { sim.Send(new Command(command, player)); Step(2); }
        void At(Vec2 at) { sim.World.Bodies.Get(player) = Body.At(at); Step(2); }
        void Earn() => Step(2);   // Trade folds what was earned into the purse

        /// <summary>What of the six is open, as the user chose it: not done, and every mission named done.</summary>
        static string[] Expected(IReadOnlyCollection<string> done) => Six.Where(s => !done.Contains(s.id) && s.after.All(done.Contains)).Select(s => s.id).ToArray();

        [Test]
        public void TheSixAreSideMissionsInTheirPlacesAndTheMainStoryIsSixOfShroud()
        {
            foreach (var (id, after) in Six)
            {
                Assert.That((Of(id).Side, string.Join(" ", Of(id).After)), Is.EqualTo((true, string.Join(" ", after))), id);
                Assert.That(Of(id).Chapter, Is.Null, id);
            }
            Assert.That(All.Where(m => m.Chapter == "Shroud").Select(m => m.Id), Is.EqualTo(new[] { "out-dark", "lights-off", "tesk-ledger", "to-keep-the-relay", "tesk-price", "go-on" }));
            Assert.That(Six.Select(s => (Of(s.id).Lode, Of(s.id).Antimatter)), Is.EqualTo(new[] { (60000, 30), (65000, 30), (80000, 40), (68000, 30), (70000, 30), (84000, 40) }), "no reward changed");
            Assert.That(All.Where(m => m.More).Select(m => m.Id), Is.EqualTo(new[] { "glass-hums" }), "the Hush goes on in the Halo");
        }

        [Test]
        public void TheMainStoryGoesToItsEndWithNoSideMissionDone()
        {
            var ledger = Of("tesk-ledger").Goal;
            Load(Save("setik", Setik.Start, Main.TakeWhile(id => id != "tesk-ledger")));
            Assert.That((Next, Open.Length), Is.EqualTo(("tesk-ledger", 0)));
            At(ledger.At);
            Assert.That((Next, string.Join(" ", Open)), Is.EqualTo(("to-keep-the-relay", "voice-dark")));
            At(Folio);
            Cargo.Add("pyrax", 150);
            Send(MissionsFeature.GiveOf("m"));
            Salvage.Add("gel", 40);
            Send(MissionsFeature.GiveOf("m"));
            Assert.That((Next, string.Join(" ", Open)), Is.EqualTo(("go-on", "voice-dark missing-sun")));
            var goOn = Of("go-on").Goal;
            Load(Save("leaving", goOn.At, Main.TakeWhile(id => id != "go-on")));
            Assert.That((Next, Done("go-on"), Now.SideDone.Count), Is.EqualTo(((string)null, true, 0)));
            Assert.That(string.Join(" ", Open), Is.EqualTo("voice-dark missing-sun"), "they wait");
        }

        [Test]
        public void EachOpensAfterWhatItNamesAndTwoStoriesStandBesideTheMainOne()
        {
            foreach (var done in new[]
            {
                new[] { "tesk-ledger", "tesk-price" },
                new[] { "tesk-ledger", "voice-dark" },
                new[] { "tesk-ledger", "voice-dark", "tesk-price" },
                new[] { "tesk-ledger", "tesk-price", "voice-dark", "their-harbour", "missing-sun" },
                new[] { "tesk-ledger", "tesk-price", "voice-dark", "their-harbour", "the-listener", "missing-sun", "what-is-left" },
            })
            {
                Load(Save("sol", new Vec2(0f, -40f), done));
                Assert.That(Open, Is.EqualTo(Expected(done)), string.Join(" ", done));
            }
        }

        [Test]
        public void TheGlassIsHandedInAPartAtATimeKeptByTheSaveAndPaidOnce()
        {
            var done = Main.Where(id => id != "go-on").Concat(Six.Select(s => s.id).Where(id => id != "glass-hums")).ToArray();
            Load(Save("setik", Folio, done));
            var key = MissionsFeature.SideKey("glass-hums");
            Assert.That((Open.Single(), Next), Is.EqualTo(("glass-hums", "go-on")));
            Send(MissionsFeature.TrackOf(key));
            Assert.That(Now.Track, Is.EqualTo(key));
            Send(MissionsFeature.GiveOf(key));
            Assert.That(Now.Message, Is.EqualTo("No Voidglass in the hold."));
            var flags = new List<OrderFlag>();
            void Flags() { flags.Clear(); OrderFlags.Of(Data, Now, new Bearings("sol", "setik", r => Held.Count(sim.World, player, r)), flags); }
            Flags();
            Assert.That(OrderFlags.SystemOf(flags, key), Is.EqualTo("hollow"), "to mine it first");
            Assert.That(Readiness.Of(Of("glass-hums"), Now).Cargo, Is.EqualTo(200));
            var (lode, gems) = (Lode, Gems);

            Cargo.Add("voidglass", 120);
            Assert.That(PickedUp.Of(MissionsFeature.Current(Data, Now), Now, key, r => Held.Count(sim.World, player, r), All), Is.EqualTo(120), "picked up, not handed in yet");
            Send(MissionsFeature.GiveOf(key));
            Earn();
            var glass = Of("glass-hums");
            Assert.That((MissionsFeature.ProgressOf(Now, glass), Now.Progress, Cargo.Of("voidglass"), Lode - lode, Done("glass-hums")), Is.EqualTo((120, 0, 0, 0, false)));
            Assert.That(Readiness.Of(glass, Now).Cargo, Is.EqualTo(80));
            Assert.That(Reload(), Does.Contain("\"parts\":\"glass-hums 120\""));
            Assert.That((MissionsFeature.ProgressOf(Now, glass), Now.Progress, Now.Track), Is.EqualTo((120, 0, key)));

            (lode, gems) = (Lode, Gems);
            Cargo.Add("voidglass", 100);
            Flags();
            Assert.That(OrderFlags.SystemOf(flags, key), Is.EqualTo("setik"), "enough: to the station");
            Send(MissionsFeature.GiveOf(key));
            Earn();
            Assert.That((Done("glass-hums"), Cargo.Of("voidglass"), Lode - lode, Gems - gems, Now.Parts.Count, Now.Track), Is.EqualTo((true, 20, 84000, 40, 0, "m")));
            Assert.That(heard.Count(t => t == MissionsFeature.DoneOf("glass-hums")), Is.EqualTo(1));
            Assert.That(heard, Does.Not.Contain("thread.done:hush"), "the Hush has a fourth mission coming");
            Send(MissionsFeature.GiveOf(key));
            Assert.That(Now.Message, Is.EqualTo("No mission to hand in."));
            Assert.That(Cargo.Of("voidglass"), Is.EqualTo(20));
            (lode, gems) = (Lode, Gems);
            Assert.That(Reload(), Does.Not.Contain("\"parts\":\""));   // the lab's "parts" is a number
            Assert.That((Done("glass-hums"), Lode, Gems), Is.EqualTo((true, lode, gems)), "paid once");
            Assert.That(PaintsFeature.Owns(Data, sim.World, player, "night"), Is.False, "its paint comes with the Halo");
            Assert.That(heard, Does.Not.Contain("thread.done:hush"));
        }

        [Test]
        public void PartsOfAMissionThisVersionDoesNotKnowStayInTheSave()
        {
            var save = Save("sol", new Vec2(0f, -40f), Main.Take(3));
            save.Missions.Parts.Add(new SavedFind("from-a-newer-game", 7));
            save.Missions.Parts.Add(new SavedFind("night-shift", 7));   // not a side collect: no pieces of its own
            Load(save);
            Assert.That(Now.Parts, Is.Empty);
            var again = GameSave.Capture(sim, player, save, 0);
            Assert.That(again.Missions.Parts.Select(p => (p.Id, p.N)), Is.EqualTo(new[] { ("from-a-newer-game", 7L) }));
        }

        [Test]
        public void TheUmbraStoryEndsWithTheListener()
        {
            Load(Save("uloh", new Vec2(0f, -40f), Main.Concat(new[] { "voice-dark", "their-harbour", "the-listener" })));
            Assert.That(heard, Does.Contain("thread.done:umbra").And.Not.Contain("thread.done:hush"), "said again after a load, as for every finished story");
        }

        /// <summary>Flies at the harbour from <paramref name="from"/> cells out at that share of the top speed.</summary>
        void ComeIn(float from, float throttle)
        {
            var goal = Of("their-harbour").Goal.At;
            var top = Ships.Cells(sim.World.Stats.Get(player).Speed) * Conditions.SpeedOf(sim.World, player);
            for (var away = from; away > 0f && !Done("their-harbour"); away -= top * throttle * Simulation.Dt)
            {
                sim.World.Bodies.Get(player) = new Body { Pos = goal + new Vec2(away, 0f), Vel = new Vec2(-top * throttle, 0f) };
                Step();
            }
        }

        [Test]
        public void TheHarbourIsEnteredQuietlyBesideTheMainMissionAndGivesItsTechnologyOnce()
        {
            var gave = MissionsFeature.GaveOf("umbra-harbour");
            var done = Main.TakeWhile(id => id != "go-on").Append("voice-dark").ToArray();
            Load(Save("uloh", UlohStart, done));
            Assert.That((Next, Now.Track, Techs.Has(sim.World, player, "umbra-harbour")), Is.EqualTo(("go-on", "m", false)));
            ComeIn(160f, 1f);
            Assert.That((Done("their-harbour"), heard.Count(t => t == MissionsFeature.TooLoud)), Is.EqualTo((false, 1)));
            ComeIn(140f, .4f);
            Step(3);
            Assert.That((Done("their-harbour"), Techs.Has(sim.World, player, "umbra-harbour"), heard.Count(t => t == gave)), Is.EqualTo((true, true, 1)));
            Assert.That((Now.MainDone.Count, Now.Progress, Now.Track), Is.EqualTo((done.Length - 1, 0, "m")));
            var station = StarSystem.Find(Data, "uloh").Stations.Single(s => s.Name == "Hark Station");
            Assert.That(Dock.At(sim.World, station.At, out var dock), Is.True);
            Assert.That(Speech.Locked(sim.World, player, dock), Is.False);
            var (lode, gems) = (Lode, Gems);
            Reload();
            Step(3);
            Assert.That((heard.Count(t => t == gave), Techs.Has(sim.World, player, "umbra-harbour"), Speech.Locked(sim.World, player, dock)), Is.EqualTo((1, true, false)));
            Assert.That((Lode, Gems), Is.EqualTo((lode, gems)));
        }

        static Vec2 UlohStart => SolFeature.Entry(Data, "uloh").Start;

        /// <summary>Every place a version 18 save could stand in the one list: what is done stays done, nothing is paid, the right missions are open, and the pieces handed in for a mission that now runs beside the story are still its own.</summary>
        [Test]
        public void AVersion18SaveAtAnyPlaceOfTheOldListKeepsEverything()
        {
            var rules = GameSave.Rules(Data);
            for (var n = 0; n <= OldOrder.Length; n++)
            {
                var done = OldOrder.Take(n).ToArray();
                var at = n < OldOrder.Length ? Of(OldOrder[n]) : null;
                var pieces = at != null && at.Kind == MainMission.Collect ? 7 : 0;
                var old = Save("sol", new Vec2(0f, -40f), done);
                old.Missions.Progress = pieces; old.Lode = 777;
                var text = GD.Core.Sim.Save.Write(old, rules).Replace("{\"v\":23,", "{\"v\":18,");
                Load(GD.Core.Sim.Save.Read(text, rules));
                var why = "next of the old list: " + (at?.Id ?? "nothing");
                Assert.That(Now.MainDone.Concat(Now.SideDone), Is.EquivalentTo(done), why);
                Assert.That(Next, Is.EqualTo(Main.FirstOrDefault(id => !done.Contains(id))), why);
                Assert.That(Open, Is.EqualTo(Expected(done)), why);
                Assert.That(Lode, Is.EqualTo(777), why);
                var side = at is { Side: true };
                Assert.That((Now.Progress, side ? MissionsFeature.ProgressOf(Now, at) : 0), Is.EqualTo((side ? 0 : pieces, side ? pieces : 0)), why);
                Assert.That(Now.Track, Is.EqualTo(at == null ? null : side ? MissionsFeature.SideKey(at.Id) : "m"), why);
                Assert.That(Techs.Has(sim.World, player, "umbra-harbour"), Is.EqualTo(done.Contains("their-harbour")), why);
                Assert.That(heard.Count(t => t == MissionsFeature.GaveOf("umbra-harbour")), Is.LessThanOrEqualTo(1), why);
                Assert.That(PaintsFeature.Owns(Data, sim.World, player, "night"), Is.False, why);
            }
        }

        [Test]
        public void TheSampleOfAVersion18SaveKeepsItsGlass()
        {
            var rules = GameSave.Rules(Data);
            var folder = System.IO.Path.Combine(GD.Core.Sim.Tests.SaveSamples.Root(), "tests", "saves");
            foreach (var file in new[] { "v18-glass.json", "v19-parts.json" })
            {
                Load(GD.Core.Sim.Save.Read(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, file)).Trim(), rules));
                Assert.That((Next, Now.Progress, MissionsFeature.ProgressOf(Now, Of("glass-hums")), Now.Track), Is.EqualTo(("go-on", 0, 120, "s:glass-hums")), file);
                Assert.That(Now.SideDone, Is.EquivalentTo(new[] { "voice-dark", "their-harbour", "missing-sun", "what-is-left", "the-listener" }), file);
            }
        }
    }
}
