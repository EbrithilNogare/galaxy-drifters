using System;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>The lab through the save (docs/design/12-save.md): what Export writes, what Import makes of it, the time away, and what a save that does not fit today's data is made to fit.</summary>
    public class LabSaveTests
    {
        static SaveRules Rules()
        {
            var data = Repo();
            return new SaveRules(id => { var c = Ships.Find(data, id); return c == null ? (ShipShape?)null : c.Shape; }, new ModuleLetters(data.Get(ModuleKind.Topic())), () => "sol");
        }

        static string Sample(string name, [System.Runtime.CompilerServices.CallerFilePath] string here = "")
        {
            var dir = new System.IO.DirectoryInfo(System.IO.Path.GetDirectoryName(here));
            while (!System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "global.json"))) dir = dir.Parent;
            return System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "tests", "saves", name)).Trim();
        }

        static Simulation Busy(out int ship)
        {
            var sim = Game(out ship, rank: 8, lode: 100000, zone: "frontier");
            var room = RoomOf(sim, ship);
            Fill(room, "hydrogen", 300); Fill(room, "helium", 200); Fill(room, "neon", 30);
            foreach (var c in new[] { LabFeature.CraftOf("cell"), LabFeature.CraftOf("parts"), LabFeature.CraftOf("cell"), LabFeature.UpgradeOf("helium"), LabFeature.BookOf("wenna"), LabFeature.StudyOf("wenna"), LabFeature.BookOf("krett"), LabFeature.DropOf("silk") })
                sim.Send(new Command(c, ship));
            sim.Step(1000);
            return sim;
        }

        [Test]
        public void ALabGoesThroughTheSaveTextAndComesBackTheSame()
        {
            var a = Busy(out var shipA);
            var data = new SaveData { Lab = LabFeature.Export(a.World, shipA, 1765432100) };
            var text = Save.Write(data, Rules());
            var read = Save.Read(text, Rules());
            var b = Game(out var shipB, rank: 8);
            LabFeature.Import(LabKit.Repo(), b, shipB, read.Lab, 0);
            var again = new SaveData { Lab = LabFeature.Export(b.World, shipB, 1765432100) };
            Assert.That(Save.Write(again, Rules()), Is.EqualTo(text), "export, write, read, import, export: the same text");
            var room = RoomOf(b, shipB);
            Assert.That((room.QueueCount, room.UpPart, room.ResTopic, room.Place), Is.EqualTo((3, room.Plan.PartOf("helium"), room.Plan.TopicOf("wenna"), room.Plan.PlaceOf("frontier"))));
            Assert.That(room.Owned[room.Plan.TopicOf("krett")] && room.Owned[room.Plan.TopicOf("silk")], Is.True);
            Assert.That(b.World.Find<Cells>().Get(shipB).Queued, Is.EqualTo(2), "Core's stores follow at once");
            Assert.That(text, Does.Contain("\"t\":\"1765432100\""));
        }

        /// <summary>The sample of the version 11 save (tests/saves/v11-lab-ten.json): a hydrogen collector at level 10 and a helium one on its way there.</summary>
        [Test]
        public void ACollectorAtLevelTenComesBackFromTheSave()
        {
            var data = Save.Read(Sample("v11-lab-ten.json"), Rules());
            var sim = Game(out var ship, rank: 40);
            LabFeature.Import(LabKit.Repo(), sim, ship, data.Lab, 0);
            var room = RoomOf(sim, ship);
            Assert.That(room.Level, Is.EqualTo(new[] { 10, 9, 6, 1, 5, 3, 4, 5 }));
            Assert.That((room.Units(0), room.UpPart, room.UpTo, room.UpLeft), Is.EqualTo((13500, 1, 10, 500000)));
            room.Advance(room.UpLeft);
            Assert.That((room.Level[1], room.Capacity(1)), Is.EqualTo((10, 9700 * LabPlan.Unit)));
        }

        [Test]
        public void TheTimeAwayIsWorkedThroughAndNotMoreThanTheOfflineHours()
        {
            var save = new LabSave { Saved = 5 };
            var plan = LabKit.Plan();
            var b = Game(out var ship, dry: true);
            LabFeature.Import(LabKit.Repo(), b, ship, save, 7200);
            Assert.That((Units(RoomOf(b, ship), "hydrogen"), Units(RoomOf(b, ship), "helium")), Is.EqualTo((120 + plan.StartGas[0], 60 + plan.StartGas[1])), "2 hours at level 1 on top of the start gas");
            var day = Game(out var shipDay, dry: true);
            LabFeature.Import(LabKit.Repo(), day, shipDay, save, 30 * 3600);
            var eight = Game(out var shipEight, dry: true);
            LabFeature.Import(LabKit.Repo(), eight, shipEight, save, 8 * 3600);
            Assert.That(RoomOf(day, shipDay).Hash(0), Is.EqualTo(RoomOf(eight, shipEight).Hash(0)), "30 hours away is 8 hours of work");
            var none = Game(out var shipNone, dry: true);
            LabFeature.Import(LabKit.Repo(), none, shipNone, save, -100);
            Assert.That(RoomOf(none, shipNone).Gas[0], Is.EqualTo(plan.StartGas[0] * LabPlan.Unit), "a clock that went backwards is no time: only the start gas");
        }

        [Test]
        public void TimeAwayFinishesWhatWasRunningAndTheNextJobsToo()
        {
            var a = Busy(out var ship);
            var save = LabFeature.Export(a.World, ship, 1);
            var b = Game(out var shipB, rank: 8);
            LabFeature.Import(LabKit.Repo(), b, shipB, save, 4 * 3600);
            var room = RoomOf(b, shipB);
            Assert.That((room.QueueCount, room.UpPart, room.ResTopic, room.Cells, room.Parts, room.Level[1]), Is.EqualTo((0, -1, -1, 2, 1, 2)), "queue done, upgrade and research done");
            Assert.That(room.Finished[room.Plan.TopicOf("wenna")], Is.True);
        }

        [Test]
        public void ASaveThatDoesNotFitTodaysDataIsMadeToFit()
        {
            var s = new LabSave { Cells = 50, Parts = 5000, Zone = "mars", CraftLeft = 999999999 };
            s.Collectors.AddRange(new[] { 12, 12, 12, 12 }); s.Machines.AddRange(new[] { 0, 9, 1, 1 }); s.Gas.AddRange(new[] { 10_000_000, 10_000_000, 10_000_000, 10_000_000, 5, 5 });
            s.Queue.AddRange(new[] { "cell", "ghost", "parts", "cell", "cell" });
            s.Upgrade = "ghost"; s.UpgradeTo = 3; s.UpgradeLeft = 5; s.Research = "krett"; s.ResearchLeft = 999_999_999;
            s.Done.AddRange(new[] { "krett", "ghost", "tesk" }); s.Books.AddRange(new[] { "wenna", "silk", "faster2" }); s.Drops.AddRange(new[] { "teeth", "oolm" });
            var sim = Game(out var ship);
            LabFeature.Import(LabKit.Repo(), sim, ship, s, 0);
            var room = RoomOf(sim, ship);
            Assert.That(room.Level, Is.EqualTo(new[] { 10, 10, 10, 10, 1, 5, 1, 1 }), "no level above the highest, a machine never below 1");
            for (int g = 0; g < 4; g++) Assert.That(room.Gas[g], Is.EqualTo(room.Capacity(g)), "a tank holds what it holds");
            Assert.That((room.Cells, room.Parts, room.Place), Is.EqualTo((4, 99, room.Plan.Haven)), "the store of level 1 holds 4; an unknown place is the safe one");
            Assert.That(room.Queue.Take(room.QueueCount).Select(r => room.Plan.RecipeId[r]), Is.EqualTo(new[] { "cell", "parts", "cell" }), "an unknown id is dropped, three slots");
            Assert.That(room.CraftLeft, Is.EqualTo(3600), "never more than the whole job");
            Assert.That(room.UpPart, Is.EqualTo(-1), "an unknown part");
            Assert.That(room.ResTopic, Is.EqualTo(-1), "a topic that is done does not run again");
            Assert.That(room.Finished.Count(x => x), Is.EqualTo(2));
            Assert.That(room.Owned.Count(x => x), Is.EqualTo(2), "wenna (a book) and oolm (not a drop: no), teeth (a drop): only what is the right kind");
        }

        [Test]
        public void AnUpgradeAndAResearchKeepTheirTimeLeftBetweenOneTickAndTheWholeJob()
        {
            var s = new LabSave { Upgrade = "crafter", UpgradeTo = 2, UpgradeLeft = 99999999, Research = "krett", ResearchLeft = 0 };
            var sim = Game(out var ship);
            LabFeature.Import(LabKit.Repo(), sim, ship, s, 0);
            var room = RoomOf(sim, ship);
            Assert.That((room.UpLeft, room.ResTopic), Is.EqualTo((18000, room.Plan.TopicOf("krett"))));
            Assert.That(room.ResLeft, Is.EqualTo(1));
            s.UpgradeTo = 5;
            LabFeature.Import(LabKit.Repo(), sim, ship, s, 0);
            Assert.That(room.UpPart, Is.EqualTo(-1), "a level that is not the next one is no upgrade");
        }

        [Test]
        public void ASaveCanBeImportedBeforeTheSimHasEverStepped()
        {
            var sim = new Simulation(1, LabFeature.Systems(Repo()));
            var ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            Assert.That(RoomOf(sim, ship), Is.Null, "no lab yet: it is given on the first tick");
            var save = new LabSave { Cells = 2 };
            LabFeature.Import(Repo(), sim, ship, save, 7200);
            var room = RoomOf(sim, ship);
            Assert.That(room, Is.Not.Null, "the import made the lab instead of throwing");
            Assert.That(room.Gas[0], Is.GreaterThan(0L), "two hours away were run through it");
            sim.Step();
            Assert.That(RoomOf(sim, ship), Is.SameAs(room), "the first tick keeps the lab that was imported");
            Assert.Throws<InvalidOperationException>(() => LabFeature.Import(Repo(), sim, ship + 5, save, 0), "only a ship has a lab");
        }

        [Test]
        public void ANewLabSaveMakesANewLabAndThePlayersLevelOpensTheCollectors()
        {
            var sim = Game(out var ship, rank: 15);
            LabFeature.Import(LabKit.Repo(), sim, ship, new LabSave(), 0);
            var room = RoomOf(sim, ship);
            Assert.That(room.Level, Is.EqualTo(new[] { 1, 1, 0, 0, 1, 1, 1, 1 }));
            sim.Step();
            Assert.That(room.Level.Take(4), Is.EqualTo(new[] { 1, 1, 1, 1 }), "the level opens neon and xenon on the next tick");
        }

        [Test]
        public void AnEmptyTankStaysEmptyThroughTheSaveAndANewLabStillHasItsStartGas()
        {
            var a = Game(out var ship, rank: 20, dry: true);
            Fill(RoomOf(a, ship), "hydrogen", 50);   // the three tanks after it are empty, and the save leaves them out
            var read = Save.Read(Save.Write(new SaveData { Lab = LabFeature.Export(a.World, ship, 1) }, Rules()), Rules());
            var b = Game(out var shipB, rank: 20);
            LabFeature.Import(Repo(), b, shipB, read.Lab, 0);
            var room = RoomOf(b, shipB);
            Assert.That(new[] { room.Units(0), room.Units(1), room.Units(2), room.Units(3) }, Is.EqualTo(new[] { 50, 0, 0, 0 }));
            System.Array.Clear(RoomOf(a, ship).Gas, 0, room.Plan.Gases);
            var none = Save.Read(Save.Write(new SaveData { Lab = LabFeature.Export(a.World, ship, 1) }, Rules()), Rules());
            var jumped = NewGame.Create(1, Repo(), out var player, none, 1);   // a jump builds the next system from a save, the way any load does
            jumped.Step(1);
            Assert.That(RoomOf(jumped, player).Units(0), Is.EqualTo(0), "every tank empty");
            Assert.That(RoomOf(jumped, player).Units(1), Is.EqualTo(0));
            var fresh = NewGame.Create(1, Repo(), out var newcomer, new SaveData(), 1);
            Assert.That(RoomOf(fresh, newcomer).Units(0), Is.EqualTo(Plan().StartGas[0]), "a lab that was never saved");
        }

        [Test]
        public void ANewGameWithTheWholeGameGivesItsPlayerTheLabInSolsZone()
        {
            var sim = NewGame.Create(1, Repo(), out var player);
            sim.Step();
            var room = RoomOf(sim, player);
            Assert.That(room.Plan.PlaceId[room.Place], Is.EqualTo("frontier"), "Sol writes the zone of Sol (frontier, decisions 2026-12-13)");
            Assert.That(LabFeature.Export(sim.World, player, 7).Zone, Is.EqualTo("frontier"));
        }
    }
}
