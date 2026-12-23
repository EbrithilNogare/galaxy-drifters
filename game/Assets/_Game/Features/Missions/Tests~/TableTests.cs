using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>What the holo table of the Missions screen shows (TablePlan over TableChart): the places of a collect, a delivery, a hunt, a contract and another system, the other orders' places, at most six things,
    /// none piled on another, and no crash for a station or a system the data lacks.</summary>
    public class TableTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static Dictionary<string, string> Files([CallerFilePath] string here = "")
        {
            var folder = Path.Combine(Path.GetDirectoryName(here), "../../../../../../data");
            return new[] { "systems", "sun", "orefield" }.ToDictionary(n => n, n => File.ReadAllText(Path.Combine(folder, n + ".json")));
        }

        static readonly List<TableSystem> Chart = TableChart.Read(Files());

        static Orders On(params string[] done) => new Orders { MainDone = done.ToList(), Active = new List<Job>(), Offers = new List<Job>() };

        static TableScene Plan(in Orders o, string chosen, string playerSystem = "sol", int held = 0, Vec2? at = null) =>
            TablePlan.Build(Data, Chart, o, chosen, "sol", playerSystem, at ?? Vec2.Zero, _ => held);

        static string Kinds(TableScene s) => string.Join(",", s.Things.Select(t => t.Kind.ToString()));

        [Test]
        public void ADeliveryShowsTheStationToLoadAtThenTheMinersAndYou()
        {
            var s = Plan(On("night-shift"), "m");
            Assert.That(s.System, Is.EqualTo("sol"));
            Assert.That(s.Things[s.Next].Name, Is.EqualTo("Earth Station"));
            Assert.That(s.NextWords, Is.EqualTo("Load the parts"));
            Assert.That(s.Things[s.Final].Kind, Is.EqualTo(TableKind.Miners));
            Assert.That(s.Things[s.Final].Model, Is.EqualTo("crew_miner"));
            Assert.That(s.Things[s.Player].Kind, Is.EqualTo(TableKind.Player));
            var o = On("night-shift"); o.Progress = 1;
            var aboard = Plan(o, "m");
            Assert.That(aboard.Things[aboard.Next].Kind, Is.EqualTo(TableKind.Miners), "loaded: the miners are next");
            Assert.That(aboard.Final, Is.EqualTo(-1), "and the end");
            Assert.That(aboard.Shape(), Is.Not.EqualTo(s.Shape()), "another hologram");
        }

        [Test]
        public void ACollectOrderShowsTheOresRockUntilTheHoldHasEnoughThenTheStation()
        {
            var s = Plan(On(), "m");
            Assert.That(s.Things[s.Next].Kind, Is.EqualTo(TableKind.Rock));
            Assert.That(s.Things[s.Next].Model, Is.EqualTo("ore_boulder_3"));
            Assert.That(s.NextWords, Is.EqualTo("Mine 115 Iron"));
            Assert.That(s.Things[s.Final].Name, Is.EqualTo("Earth Station"));
            var full = Plan(On(), "m", held: 115);
            Assert.That(full.Things[full.Next].Name, Is.EqualTo("Earth Station"));
            Assert.That(full.NextWords, Is.EqualTo("Hand in"));
            Assert.That(full.Final, Is.EqualTo(-1));
        }

        [Test]
        public void AHuntShowsTheEnemysShipInItsSystemWithoutYou()
        {
            var s = Plan(On("night-shift", "past-mars", "copper", "impossible-star"), "m");
            Assert.That(s.System, Is.EqualTo("sieve"));
            Assert.That(s.Here, Is.False);
            Assert.That(s.Player, Is.EqualTo(-1), "no player marker in another system");
            Assert.That(s.Things[s.Next].Kind, Is.EqualTo(TableKind.Foe));
            Assert.That(s.Things[s.Next].Model, Is.EqualTo("mili"));
            Assert.That(s.Things.Any(t => t.Name == "Riddle Station"), "the system's station stands there too");
        }

        [Test]
        public void AFindShowsTheHiddenPlaceInTheOtherSystemAndAnOtherOrdersPlaceIsNotThere()
        {
            var o = On("night-shift", "past-mars", "copper");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            var s = Plan(o, "m");
            Assert.That(s.System, Is.EqualTo("fence"));
            Assert.That(s.Things[s.Next].Kind, Is.EqualTo(TableKind.Hidden));
            Assert.That(s.Things[s.Next].Model, Is.Null, "a mark drawn in code");
            Assert.That(s.Things.Where(t => t.Orders.Contains("c0")), Is.Empty, "the contract is in Sol");
        }

        [Test]
        public void TheOtherOrdersPlacesStandThereAndAPressCanChooseThem()
        {
            var o = On("night-shift");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            o.Active.Add(new Job { Resource = "cobalt", N = 300, To = "shallows" });
            var s = Plan(o, "m");
            var rock = s.Things.Single(t => t.Kind == TableKind.Rock);
            Assert.That(rock.Orders, Is.EqualTo(new[] { "c0" }));
            Assert.That(s.Things.Single(t => t.Name == "Earth Station").Orders, Is.EqualTo(new[] { "m", "c0", "c1" }), "the main order loads there, the contracts hand in and load there");
            var c1 = Plan(o, "c1");
            Assert.That(c1.Things[c1.Next].Name, Is.EqualTo("Earth Station"));
            Assert.That(c1.Final, Is.EqualTo(-1), "the destination is in another system");
            o.Active[1] = new Job { Resource = "cobalt", N = 300, To = "shallows", Aboard = true };
            var there = Plan(o, "c1");
            Assert.That(there.System, Is.EqualTo("shallows"));
            Assert.That(there.Things[there.Next].Name, Is.EqualTo("Adit Station"));
            Assert.That(there.NextWords, Is.EqualTo("Hand over"));
        }

        [Test]
        public void NoOrderShowsTheSystemYouAreInAndAStationOrSystemTheDataLacksDoesNotBreak()
        {
            var o = On("night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse");
            var none = Plan(o, null, "narrows");
            Assert.That(none.System, Is.EqualTo("narrows"));
            Assert.That(none.Chosen, Is.Null);
            Assert.That(none.Next, Is.EqualTo(-1));
            Assert.That(Kinds(none), Is.EqualTo("Player,Station"));

            o.Active.Add(new Job { Resource = "iron", N = 100, To = "nowhere", Aboard = true });
            var lost = Plan(o, "c0");
            Assert.That(lost.Charted, Is.False);
            Assert.That(lost.Things, Is.Empty);

            var full = Plan(On("night-shift"), "m");
            var chart = TableChart.Read(Files());
            chart.Find(c => c.Id == "sol").Stations.Clear();
            var missing = TablePlan.Build(Data, chart, On("night-shift"), "m", "sol", "sol", Vec2.Zero, _ => 0);
            Assert.That(missing.Missing, Is.EqualTo("Earth Station"));
            Assert.That(missing.Next, Is.EqualTo(-1));
            Assert.That(full.Missing, Is.Null);
        }

        [Test]
        public void NeverMoreThanSixThingsAndNoneOnAnother()
        {
            var t = HoloTuning.Of(Data);
            var o = On("night-shift");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            o.Active.Add(new Job { Resource = "cobalt", N = 300 });
            o.Active.Add(new Job { Resource = "copper", N = 200 });
            foreach (var at in new[] { Vec2.Zero, new Vec2(89, 6), new Vec2(112, 400), new Vec2(-221, 21) })
            {
                var s = Plan(o, "m", at: at);
                Assert.That(s.Things.Count, Is.LessThanOrEqualTo(t.Things));
                Assert.That(s.Things, Has.Some.Matches<TableThing>(x => x.Kind == TableKind.Player));
                for (var i = 0; i < s.Things.Count; i++)
                {
                    Assert.That(s.Things[i].Disc.Length, Is.InRange(t.Inner - .001f, t.Edge + .001f), s.Things[i].Name);
                    for (var j = 0; j < i; j++) Assert.That((s.Things[i].Disc - s.Things[j].Disc).Length, Is.GreaterThan(t.Apart * .8f), s.Things[i].Name + " and " + s.Things[j].Name);
                }
            }
        }

        [Test]
        public void ALostShipHasNoMarker()
        {
            var s = TablePlan.Build(Data, Chart, On("night-shift"), "m", "sol", "sol", null, _ => 0);
            Assert.That(s.Player, Is.EqualTo(-1));
            Assert.That(s.Next, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void NearDirectionsAreSpreadAndTheirOrderRoundTheStarKept()
        {
            var o = On("night-shift");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            var s = Plan(o, "m", at: Vec2.Zero);
            var star = TableChart.Find(Chart, "sol").Star;
            static double Turn(Vec2 v) => (Math.Atan2(v.Y, v.X) + 2 * Math.PI) % (2 * Math.PI);
            var byPlace = s.Things.OrderBy(t => Turn(t.At - star)).Select(t => t.Name).ToList();
            var byDisc = s.Things.OrderBy(t => Turn(t.Disc)).Select(t => t.Name).ToList();
            var from = byDisc.IndexOf(byPlace[0]);
            Assert.That(byDisc.Skip(from).Concat(byDisc.Take(from)), Is.EqualTo(byPlace), "the same way round");
            var turns = s.Things.Select(t => Turn(t.Disc)).OrderBy(a => a).ToList();
            for (var i = 1; i < turns.Count; i++) Assert.That((turns[i] - turns[i - 1]) * 180 / Math.PI, Is.GreaterThan(35), "apart");
        }

        [Test]
        public void AShipNorthOfTheStarStandsNorthOnTheDisc()
        {
            var s = Plan(On("night-shift"), "m", at: new Vec2(-221, 500));   // the player north of the star
            var you = s.Things[s.Player];
            Assert.That(you.Disc.Y, Is.GreaterThan(0.3f));
            Assert.That(Math.Abs(you.Disc.X), Is.LessThan(0.25f), "off only by what keeps it clear of the next thing");
        }
    }
}
