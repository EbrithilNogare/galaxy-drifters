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

        static TableStop Next(in Orders o, string key, int held = 0, string here = "sol", bool full = false)
        {
            Assert.That(TableStops.Of(Data, Chart, o, key, new Bearings("sol", here, _ => held, full), out var next, out _), "no such order");
            return next;
        }

        [Test]
        public void ACollectOrderGoesHomeWithAFullHoldAndBackToTheRocksAfterwards()
        {
            var o = On();
            o.Step = 99;   // the lessons are over
            Assert.That((Next(o, "m").Kind, Next(o, "m").Gather), Is.EqualTo((TableKind.Rock, true)));
            Assert.That(Next(o, "m", held: 40).Kind, Is.EqualTo(TableKind.Rock), "room for more");
            Assert.That((Next(o, "m", held: 40, full: true).Name, Next(o, "m", held: 40, full: true).Gather), Is.EqualTo(("Earth Station", false)), "the hold is full");
            Assert.That(Next(o, "m", held: 0, full: true).Kind, Is.EqualTo(TableKind.Rock), "full of other things: nothing to hand in");
        }

        [Test]
        public void ALessonSaysWhereWhileItIsOpen()
        {
            var o = On();
            TableStop At(int step, int held) { o.Step = step; return Next(o, "m", held); }
            Assert.That((At(1, 12).Gather, At(1, 12).Words), Is.EqualTo((true, "Mine 28 Iron")), "mine 40");
            Assert.That(At(2, 40).Name, Is.EqualTo("Earth Station"), "hand in what there is, though 115 are asked");
            Assert.That(At(3, 0).Kind, Is.EqualTo(TableKind.Rock), "sell: something to sell first");
            Assert.That(At(3, 20).Name, Is.EqualTo("Earth Station"));
            Assert.That(At(4, 0).Name, Is.EqualTo("Earth Station"), "buy a module: at the station, with an empty hold too");
            Assert.That(At(5, 20).Kind, Is.EqualTo(TableKind.Rock), "the rest");
        }

        [Test]
        public void AContractsOreIsWhereItCanBeMinedAndAPieceCountsForOneOrderOnly()
        {
            var o = On("night-shift", "past-mars", "copper");
            foreach (var job in new[] { new Job { Resource = "cobalt", N = 300 }, new Job { Resource = "iron", N = 300 }, new Job { Resource = "iron", N = 150 } }) o.Active.Add(job);
            var where = MissionsSystem.Source(ContractTuning.Of(Data), Data.Get(MainMission.Topic()), o, "sol", "sol", "cobalt").System;
            Assert.That(where, Is.Not.EqualTo("sol"), "Sol has no cobalt, else this test says nothing");
            Assert.That(Next(o, "c0").System, Is.EqualTo(where));
            var flags = new List<OrderFlag>();
            OrderFlags.Of(Data, o, new Bearings("sol", "sol", _ => 0), flags);
            Assert.That(OrderFlags.SystemOf(flags, "c0"), Is.EqualTo(where), "the Map's flag says the same");
            Assert.That(Next(o, "c2", held: 200).Gather, "the first contract has all 200 pieces");
            Assert.That(Next(o, "c1", held: 300).Gather, Is.False);
        }

        [Test]
        public void AnOrdersPictureIsTheOreTheEnemyTheMinersOrTheStationAndNoneForAPlaceNobodySaw()
        {
            TableThing Sign(Orders o, string key) => TablePlan.Sign(Data, Chart, o, key, "sol");
            Assert.That(Sign(On(), "m").Model, Is.EqualTo("ore_boulder_3"), "the ore");
            Assert.That(Sign(On("night-shift"), "m").Model, Is.EqualTo("crew_miner"), "a delivery: who waits for it");
            Assert.That(Sign(On("night-shift", "past-mars", "copper"), "m"), Is.Null, "a hidden place");
            Assert.That(Sign(On("night-shift", "past-mars", "copper", "impossible-star"), "m").Kind, Is.EqualTo(TableKind.Foe));
            var o = On();
            o.Active.Add(new Job { Resource = "cobalt", N = 300, To = "greyfield" });
            Assert.That(Sign(o, "c0").Kind, Is.EqualTo(TableKind.Station), "a contract's goods: where they go");
            Assert.That(Sign(o, "c1"), Is.Null, "no such order");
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
        public void AHuntInAnotherSystemStartsWithTheJump()
        {
            var s = Plan(On("night-shift", "past-mars", "copper", "impossible-star"), "m");
            Assert.That(s.System, Is.EqualTo("sieve"));
            Assert.That(s.Here, Is.False);
            Assert.That(Kinds(s), Is.EqualTo("Jump,Foe,Player"), "first the jump, then the enemy; you stand on the table too");
            Assert.That(s.Things[0].Model, Is.EqualTo("fuel_cell"));
            Assert.That(s.Things[s.Next].Model, Is.EqualTo("mili"));
        }

        [Test]
        public void AFindShowsTheHiddenPlaceInTheOtherSystem()
        {
            var o = On("night-shift", "past-mars", "copper");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            var s = Plan(o, "m");
            Assert.That(s.System, Is.EqualTo("fence"));
            Assert.That(s.Things[s.Next].Kind, Is.EqualTo(TableKind.Hidden));
            Assert.That(s.Things[s.Next].Model, Is.Null, "a mark drawn in code");
            Assert.That(Kinds(s), Is.EqualTo("Jump,Hidden,Player"), "only the steps of this order");
        }

        [Test]
        public void ADeliveryToAnotherSystemIsLoadJumpAndHandOver()
        {
            var o = On("night-shift");
            o.Active.Add(new Job { Resource = "iron", N = 150 });
            o.Active.Add(new Job { Resource = "cobalt", N = 300, To = "shallows" });
            var c1 = Plan(o, "c1");
            Assert.That(Kinds(c1), Is.EqualTo("Station,Jump,Station,Player"));
            Assert.That(c1.Things.Select(t => t.Name), Is.EqualTo(new[] { "Earth Station", "The Shallows", "Adit Station", "You" }));
            Assert.That(c1.Things.Select(t => t.Words), Is.EqualTo(new[] { "Load 300 Cobalt", "Then jump", "Then deliver", null }));
            o.Active[1] = new Job { Resource = "cobalt", N = 300, To = "shallows", Aboard = true };
            var there = Plan(o, "c1");
            Assert.That(there.System, Is.EqualTo("shallows"));
            Assert.That(Kinds(there), Is.EqualTo("Jump,Station,Player"), "loaded: the jump comes first");
            Assert.That(there.Things[there.Next].Name, Is.EqualTo("Adit Station"));
            Assert.That(there.NextWords, Is.EqualTo("Hand over"));
            Assert.That(Kinds(Plan(o, "c1", "shallows")), Is.EqualTo("Station,Player"), "there: no jump");
        }
        [Test]
        public void NoOrderShowsTheSystemYouAreInAndAStationOrSystemTheDataLacksDoesNotBreak()
        {
            var o = On("night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse");
            var none = Plan(o, null, "narrows");
            Assert.That(none.System, Is.EqualTo("narrows"));
            Assert.That(none.Chosen, Is.Null);
            Assert.That(none.Next, Is.EqualTo(-1));
            Assert.That(Kinds(none), Is.EqualTo("Station,Player"));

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

        /// <summary>The user, 2027-01-01: evenly round the circle, three things 120 degrees apart, clockwise, the step to do now nearest to the viewer, the player shown.</summary>
        [Test]
        public void TheStepsStandEvenlyRoundTheCircleClockwiseFromTheViewer()
        {
            var t = HoloTuning.Of(Data);
            var o = On("night-shift");
            o.Active.Add(new Job { Resource = "cobalt", N = 300, To = "shallows" });
            foreach (var (key, count) in new[] { ("m", 3), ("c0", 4) })
            {
                var s = Plan(o, key);
                Assert.That(s.Things.Count, Is.EqualTo(count), key);
                Assert.That(s.Player, Is.EqualTo(count - 1), "the player stands last, before the first step");
                for (var i = 0; i < count; i++)
                {
                    var d = s.Things[i].Disc;
                    Assert.That(d.Length, Is.EqualTo(t.Ring).Within(.001f));
                    var clockwise = (Math.Atan2(-d.X, -d.Y) * 180 / Math.PI + 360.001) % 360;   // from the viewer's side, clockwise seen from above
                    Assert.That(clockwise, Is.EqualTo(360.0 / count * i).Within(.01), $"{key}: {s.Things[i].Name}");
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
    }
}
