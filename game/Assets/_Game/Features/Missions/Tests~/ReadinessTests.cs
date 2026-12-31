using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The Fit Check: what an order asks against the ship, as rows (ok, fix, cannot) and the chip words. It warns and never blocks.</summary>
    public class ReadinessTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        // A ship that meets a plain order: level 5, a 200 hold with 50 used, 3 cells of 4, armed, 2 laser slots, a ceiling of 5000.
        static Loadout Ship() => new Loadout { Level = 5, Capacity = 200, Used = 50, Fuel = 3, FuelMax = 4, Outer = 2, CargoCeiling = 5000, Armed = true };

        static List<ReadyRow> Rows(Needs n, Loadout ship, int held = 0, params string[] done) => Readiness.Rows(Data, n, ship, held, done);

        [Test]
        public void AnOrderThatAsksNothingHasNoRowsAndIsReady()
        {
            var rows = Rows(Needs.None, Ship());
            Assert.That(rows, Is.Empty);
            Assert.That(Readiness.Chip(rows, out var worst), Is.EqualTo("READY"));
            Assert.That(worst, Is.EqualTo(ReadyState.Ok));
        }

        [Test]
        public void EveryNeedTheShipMeetsIsOkAndTheChipIsReady()
        {
            var rows = Rows(new Needs(5, "past-mars", 150, 3, true), Ship(), 0, "past-mars");
            Assert.That(rows.Select(r => r.What), Is.EqualTo(new[] { "Level", "Done first", "Hold room", "Fuel cells", "Laser" }));
            Assert.That(rows.All(r => r.State == ReadyState.Ok), Is.True);
            Assert.That(Readiness.Chip(rows, out _), Is.EqualTo("READY"));
        }

        [Test]
        public void AFixIsWhatThePlayerCanMendNowAndSaysHow()
        {
            var ship = Ship();
            ship.Fuel = 0;
            var rows = Rows(new Needs(0, null, 0, 1, false), ship);
            Assert.That(rows.Single().State, Is.EqualTo(ReadyState.Fix));
            Assert.That((rows[0].Asks, rows[0].Have, rows[0].FixText), Is.EqualTo(("1", "0", "Buy one at a station or craft one in the Lab")));
            Assert.That(Readiness.Chip(rows, out var worst), Is.EqualTo("1 FIX"));
            Assert.That(worst, Is.EqualTo(ReadyState.Fix));

            ship.Level = 2;
            rows = Rows(new Needs(5, null, 0, 2, false), ship);
            Assert.That(rows.Select(r => r.State), Is.All.EqualTo(ReadyState.Fix));
            Assert.That(rows[1].FixText, Is.EqualTo("Buy 2 at a station or craft them in the Lab"));
            Assert.That(Readiness.Chip(rows, out _), Is.EqualTo("2 FIX"), "the number is the rows to mend");

            ship.FuelMax = 1;
            Assert.That(Rows(new Needs(0, null, 0, 2, false), ship).Single().FixText, Does.Contain("Cell store"), "a store too small is mended in the Lab too");
        }

        [Test]
        public void ARoomShortHoldIsAFixByEmptyingOrByFittingCargo()
        {
            var ship = Ship();   // 150 room
            var rows = Rows(new Needs(0, null, 180, 0, false), ship);
            Assert.That((rows.Single().State, rows.Single().Have), Is.EqualTo((ReadyState.Fix, "150")));
            Assert.That(rows.Single().FixText, Does.StartWith("Sell or hand in"), "the hold is big enough, it is only full");
            Assert.That(Rows(new Needs(0, null, 180, 0, false), ship, held: 40).Single().State, Is.EqualTo(ReadyState.Ok), "pieces of the order's own ore in the hold are room it may use");
            Assert.That(Rows(new Needs(0, null, 400, 0, false), ship).Single().FixText, Does.Contain("Cargo"), "the hold is too small now: fit Cargo");
        }

        [Test]
        public void CannotIsWhatNoRefitOfTheClassMends()
        {
            var ship = Ship();
            var rows = Rows(new Needs(0, null, 6000, 0, false), ship);
            Assert.That(rows.Single().State, Is.EqualTo(ReadyState.Cannot), "past the most the class's whole grid could hold");
            Assert.That(Readiness.Chip(rows, out var worst), Is.EqualTo("SHIP CANNOT"));
            Assert.That(worst, Is.EqualTo(ReadyState.Cannot));

            ship.Outer = 0; ship.Armed = false;
            Assert.That(Rows(new Needs(0, null, 0, 0, true), ship).Single().State, Is.EqualTo(ReadyState.Cannot), "no laser slot");
            ship.Outer = 2;
            Assert.That(Rows(new Needs(0, null, 0, 0, true), ship).Single().State, Is.EqualTo(ReadyState.Fix), "a slot is free to fit one");

            var mixed = Rows(new Needs(9, null, 6000, 0, false), Ship());
            Assert.That(Readiness.Chip(mixed, out _), Is.EqualTo("SHIP CANNOT"), "cannot wins over fix");
        }

        [Test]
        public void ALoadoutIsReadFromCoreAndTheClassCeilingIsItsWholeGridOfCargo()
        {
            var sim = NewGame.Create(1, Data, out var player);
            sim.Step(2);
            var ship = Loadout.Read(Data, sim.World, player);
            var hold = sim.World.Find<Hold>().Get(player);
            Assert.That((ship.Level, ship.Capacity, ship.Used), Is.EqualTo((1, hold.Capacity, hold.Items.Total)));
            Assert.That(ship.Fuel, Is.EqualTo(sim.World.Find<Cells>().Get(player).Count));
            Assert.That(ship.CargoCeiling, Is.EqualTo(1500), "three cells at the 500 a cell of Cargo M1: a pilot of level 1 can buy no better");
            Assert.That(ship.Outer, Is.GreaterThan(0));

            var before = sim.Hash();
            Readiness.Rows(Data, new Needs(50, "copper", 99999, 9, true), ship, 0, new List<string>());
            Assert.That(sim.Hash(), Is.EqualTo(before), "the check reads and changes nothing");
        }

        [Test]
        public void ACollectOrderAsksRoomForWhatIsLeftAndAHuntAsksALaser()
        {
            var main = Data.Get(MainMission.Topic());
            var night = main.Single(m => m.Id == "night-shift");
            var o = new Orders { Progress = 40 };
            Assert.That(Readiness.Of(night, o).Cargo, Is.EqualTo(75), "115 asked, 40 handed in");
            Assert.That(Readiness.Of(main.Single(m => m.Id == "sieve"), o).Weapons, Is.True);
            Assert.That(Readiness.Of(night, o).Weapons, Is.False);
            var t = ContractTuning.Of(Data);
            Assert.That(Readiness.Of(t, new Job { Resource = "iron", N = 300, Done = 100 }).Cargo, Is.EqualTo(200));
        }

        [Test]
        public void TheJourneysNameTheirFuelInData()
        {
            var main = Data.Get(MainMission.Topic());
            Assert.That(main.Where(m => !m.Side && m.Needs.Fuel > 0).Select(m => (m.Id, m.Needs.Fuel)), Is.EqualTo(new[] { ("copper", 2), ("impossible-star", 2), ("sieve", 4), ("pulse", 2) }));
            Assert.That(main.Single(m => m.Id == "night-shift").Needs, Is.EqualTo(Needs.None));
        }

        [Test]
        public void NeedsAreRangeCheckedAndAMissionNeededMustExist()
        {
            var files = AppSimTests.RepoFiles();
            const string good = "\"needs\": { \"fuel\": 2 }";
            Assert.That(files["missions"], Does.Contain(good));
            foreach (var (bad, says) in new[] { ("\"needs\": { \"fuel\": 101 }", "must be 0 to 100"), ("\"needs\": { \"level\": 501 }", "must be 0 to 500"), ("\"needs\": { \"cargo\": -1 }", "must be 0 to 400000"), ("\"needs\": { \"mission\": \"nope\" }", "nope") })
            {
                files["missions"] = AppSimTests.RepoFiles()["missions"].Replace(good, bad);
                Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains("missions.json").And.Some.Contains(says), bad);
            }
            files["missions"] = AppSimTests.RepoFiles()["missions"];
            files["contracts"] = AppSimTests.RepoFiles()["contracts"].Replace("\"step\": 50,", "\"needs\": { \"level\": 3 }, \"step\": 50,");
            Assert.That(ContractTuning.Of(DataSet.Load(files, FeatureList.Topics())).Needs.Level, Is.EqualTo(3), "a contract's needs are optional data too");
        }

        [Test]
        public void AHuntAsksALaserAndAtHomeTheFuelOfTheWayThere()
        {
            var t = ContractTuning.Of(Data);
            var hunt = new Job { Foe = "krett_scout", FoeSystem = "trikk", N = 3 };
            var needs = Readiness.Of(t, hunt);
            Assert.That((needs.Weapons, needs.Cargo, needs.Fuel), Is.EqualTo((true, 0, 6)), "six jumps to Trikk");
            Assert.That(Readiness.Of(t, hunt, home: false).Fuel, Is.Zero, "on the way and there: the cells are used up, not missing");
            hunt.Done = 2;
            Assert.That((Readiness.Of(t, hunt).Weapons, Readiness.Of(t, hunt).Fuel), Is.EqualTo((true, 0)), "already been there");
        }
    }
}
