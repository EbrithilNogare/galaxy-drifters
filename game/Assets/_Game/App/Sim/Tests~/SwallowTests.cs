using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Swallow (data/systems.json, orefield.json, rocks.json; docs/design/03-universe-zones.md → The Swallow): where a ship comes out of the Drain, four Krett packs, the way on to the Kilns and a free way back.</summary>
    public class SwallowTests
    {
        const string Id = "swallow";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Swallow => StarSystem.Find(Data, Id);

        static Simulation Game(int cells, out int player)
        {
            var s = Swallow;
            var save = new SaveData { System = Id, Home = "narrows", X = s.Start.X, Y = s.Start.Y, Level = 14, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" } } };
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            sim.World.Find<Cells>().Get(player).Count = cells;
            return sim;
        }

        static int[] Scouts(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_scout").ToArray();

        [Test]
        public void ItIsAHoleWithoutAStationInTheBadlandsWithTwoRichOres()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = Swallow;
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless, s.Stations.Length), Is.EqualTo(("The Swallow", "black hole", "badlands", true, 0)));
            var hole = s.Backdrop.Single(b => b.Model == "hole_black");
            Assert.That((hole.At, hole.Size), Is.EqualTo((Vec2.Zero, s.Hole.Radius * 2f)), "the picture is as wide as the hole");
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == Id).Ores, Is.EqualTo(new[] { "aurelite", "cryonite" }));
        }

        [Test]
        public void TheDrainLeadsHereAndItLeadsBackAndOnToTheKilns()
        {
            Assert.That((Travel.Hole(Data, "drain").Target, Travel.Hole(Data, "drain").Free), Is.EqualTo((Id, false)));
            Assert.That((Travel.Hole(Data, Id).Target, Travel.Hole(Data, Id).Free), Is.EqualTo(("drain", true)));
            Assert.That(Travel.Gates(Data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "kilns", "burn" }), "one arc to each arm");
            Assert.That(Travel.Gates(Data, "kilns").Select(g => g.Target), Does.Contain(Id));
            foreach (var s in Data.Get(StarSystem.Topic()).Where(s => s.Hole != null && s.Stationless)) Assert.That(Travel.Hole(Data, s.Hole.To).Exists || !StarSystem.Find(Data, s.Hole.To).Stationless, s.Id + " leads somewhere one can leave");
        }

        [Test]
        public void ThePacksStandFarFromTheArrivalAndFromEachOther()
        {
            var t = CombatTuning.Of(Data);
            var s = Swallow;
            var sight = t.SensorRange / Ships.PixelsPerCell;
            Assert.That(s.Homes, Has.Length.EqualTo(8));
            foreach (var h in s.Homes)
            {
                Assert.That(s.Cast.Count(c => c.HomeId == h.Id && c.FoeId == "krett_scout"), Is.InRange(3, 6));
                Assert.That((h.At - s.Start).Length, Is.GreaterThan(sight + h.Radius + 100f), "nobody sees you arrive");
                foreach (var other in s.Homes.Where(o => o != h)) Assert.That((h.At - other.At).Length, Is.GreaterThan(t.PackReach / Ships.PixelsPerCell + h.Radius + other.Radius), "two packs, not one");
            }
        }

        [Test]
        public void WhoArrivesAndWaitsIsLeftInPeace()
        {
            var sim = Game(1, out var player);
            var fighters = sim.World.Find<Fighter>();
            for (int i = 0; i < 120 * Simulation.TickRate; i++)
            {
                sim.Step();
                if (i % 30 == 0) Assert.That(Scouts(sim).Any(id => fighters.Has(id) && (fighters.Get(id).Angry || fighters.Get(id).Alert > 0)), Is.False, "after " + i + " ticks");
            }
            Assert.That(Scouts(sim), Has.Length.EqualTo(Swallow.Cast.Count(c => c.FoeId == "krett_scout")));
            Assert.That(JumpFeature.StateOf(sim.World, player)?.Asking ?? false, Is.False, "the arrival is outside the hole's question");
        }

        [Test]
        public void WithoutACellTheWayBackIsStillOpenAndTheOneThereIsNot()
        {
            var sim = Game(0, out var player);
            sim.World.Bodies.Get(player) = Body.At(new Vec2(30f, 0f));
            sim.Step(2);
            Assert.That(JumpFeature.StateOf(sim.World, player).Value.Asking, Is.True, "the hole asks, also without a cell");
            sim.Send(new Command(JumpFeature.Confirm, player));
            sim.World.Bodies.Get(player) = Body.At(Vec2.Zero);
            Event done = default;
            for (int i = 0; i < 400 && done.Type == null; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) done = e; }
            Assert.That(done.Type, Is.EqualTo(JumpFeature.Done));
            Assert.That(sim.World.Find<Cells>().Get(player).Count, Is.EqualTo(0), "it cost nothing");
            Assert.That(Travel.After(Data, sim, player, null, done, 0).System, Is.EqualTo("drain"));

            var drain = StarSystem.Find(Data, "drain");
            var there = NewGame.Create(1, Data, out var p, new SaveData { System = "drain", Home = "narrows", X = 30, Y = 0, Level = 14, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" } } }, 0);
            there.World.Find<Cells>().Get(p).Count = 0;
            there.Step(5);
            Assert.That(JumpFeature.StateOf(there.World, p)?.Asking ?? false, Is.False, "the Drain wants its cell");
        }

        [Test]
        public void AFreeHoleTakesNoCellFromAShipThatHasSome()
        {
            var sim = Game(3, out var player);
            sim.World.Bodies.Get(player) = Body.At(new Vec2(30f, 0f));
            sim.Step(2);
            sim.Send(new Command(JumpFeature.Confirm, player));
            sim.World.Bodies.Get(player) = Body.At(Vec2.Zero);
            var crossed = false;
            for (int i = 0; i < 400 && !crossed; i++) { sim.Step(); foreach (var e in sim.Events.Items) crossed |= e.Type == JumpFeature.Done; }
            Assert.That((crossed, sim.World.Find<Cells>().Get(player).Count), Is.EqualTo((true, 3)));
        }
    }
}
