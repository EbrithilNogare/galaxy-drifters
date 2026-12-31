using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>Where each order's open step is, for the Map's flags: a collect order in the system its ore is mined in while the hold lacks it, then at home; a delivery at home, then its place; a find and a hunt in their system;
    /// every contract at home; the tracked one marked.</summary>
    public class OrderFlagsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static Orders On(params string[] done) => new Orders { MainDone = done.ToList(), Active = new List<Job>(), Offers = new List<Job>() };

        static List<OrderFlag> Flags(in Orders o, int held = 0, string home = "sol", string here = null, bool full = false)
        {
            var list = new List<OrderFlag>();
            OrderFlags.Of(Data, o, new Bearings(home, here, res => held, full), list);
            return list;
        }

        [Test]
        public void ANewGameHasOneFlagInSolAndEveryContractAddsToIt()
        {
            var o = On();
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            o.Active.Add(new Job { Resource = "iron", N = 200 });
            o.Track = "c1";
            var flags = Flags(o);
            Assert.That(flags.Select(f => (f.System, f.Kind, f.Order)), Is.EqualTo(new[] { ("sol", "collect", "m"), ("sol", "collect", "c0"), ("sol", "collect", "c1") }));
            Assert.That(flags.Select(f => f.Tracked), Is.EqualTo(new[] { false, false, true }));
            Assert.That(flags[1].Title, Is.EqualTo("150 Iron"));
        }

        [Test]
        public void ADeliveryIsAtHomeUntilLoadedThenAtItsPlace()
        {
            var o = On("night-shift");
            OrderFlag Main(string home = null) => (home == null ? Flags(o) : Flags(o, home: home)).Single(f => f.Order == "m");   // the side story beside it has its own flag
            Assert.That(Main().Kind, Is.EqualTo("deliver"));
            Assert.That(Main().System, Is.EqualTo("sol"), "the parts are loaded at Earth Station");
            o.Progress = 1;
            Assert.That(Main().System, Is.EqualTo("sol"), "the miners are in Sol too");
            Assert.That(Main("elsewhere").System, Is.EqualTo("sol"), "loaded: the place, not home");
            o.Progress = 0;
            Assert.That(Main("elsewhere").System, Is.EqualTo("elsewhere"), "not loaded: home");
        }

        [Test]
        public void ACollectOrderIsWhereTheOreIsUntilTheHoldHasIt()
        {
            var o = On("night-shift", "past-mars");
            var lacking = Flags(o, held: 0).Single(f => f.Order == "m");
            Assert.That((lacking.System, lacking.Kind, lacking.Title), Is.EqualTo(("narrows", "collect", "Copper from the Narrows")));
            Assert.That(Flags(o, held: 200).Single(f => f.Order == "m").System, Is.EqualTo("sol"), "the hold has it: hand it in at home");
        }

        [Test]
        public void AFindAndAHuntAreInTheirOwnSystems()
        {
            var find = Flags(On("night-shift", "past-mars", "copper")).Single(f => f.Order == "m");
            Assert.That((find.System, find.Kind), Is.EqualTo(("fence", "find")));
            var hunt = Flags(On("night-shift", "past-mars", "copper", "impossible-star")).Single(f => f.Order == "m");
            Assert.That((hunt.System, hunt.Kind), Is.EqualTo(("sieve", "hunt")));
        }

        [Test]
        public void SetCoursePointsTheShipOnlyForAStepInItsOwnSystemAndOtherwiseNamesTheSystem()
        {
            var flags = new List<OrderFlag>
            {
                new OrderFlag("sol", FlagKinds.Collect, "c0", "150 Iron", false),
                new OrderFlag("fence", FlagKinds.Find, "m", "An impossible star", false),
                new OrderFlag("sieve", FlagKinds.Hunt, "c1", "Five Wakeful", false),
            };
            var dock = new Vec2(10, 20);
            var place = new Vec2(-25, -250);
            Assert.That(OrderFlags.Course(flags, "c0", "sol", null, dock), Is.EqualTo(("sol", (Vec2?)dock)), "in the system: the station's dock");
            Assert.That(OrderFlags.Course(flags, "m", "fence", place, dock), Is.EqualTo(("fence", (Vec2?)place)), "a place beats the dock");
            Assert.That(OrderFlags.Course(flags, "m", "sol", place, null), Is.EqualTo(("fence", (Vec2?)null)), "another system: only the Map opens");
            Assert.That(OrderFlags.Course(flags, "c1", "sieve", null, null), Is.EqualTo(("sieve", (Vec2?)null)), "a hunt has no place and no station: nothing to point at");
            Assert.That(OrderFlags.Course(flags, "c0", null, null, dock), Is.EqualTo(("sol", (Vec2?)dock)), "the game does not say where the ship is: taken as here");
            Assert.That(OrderFlags.Course(flags, "c9", "sol", place, dock).System, Is.Null, "no such order: no Map");
        }

        [Test]
        public void AllMissionsDoneLeavesOnlyTheContracts()
        {
            var o = On(Data.Get(MainMission.Topic()).Select(m => m.Id).ToArray());
            Assert.That(Flags(o), Is.Empty);
            o.Active.Add(new Job { Resource = "iron", N = 50 });
            Assert.That(OrderFlags.SystemOf(Flags(o), "c0"), Is.EqualTo("sol"));
            Assert.That(OrderFlags.SystemOf(Flags(o), "m"), Is.Null);
        }
    }
}
