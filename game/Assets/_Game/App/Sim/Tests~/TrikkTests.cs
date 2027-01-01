using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Trikk, the Krett home (docs/design/03-universe-zones.md → Trikk): heat, one Krett station near the arrival, two packs of scouts and two led by a warship, room for a new pilot to land in peace.</summary>
    public class TrikkTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Trikk => StarSystem.Find(Data, "trikk");

        static Simulation Game(Vec2 at, out int player)
        {
            var sim = NewGame.Create(1, Data, out player, new SaveData { System = "trikk", X = at.X, Y = at.Y, Level = 18 }, 0);
            sim.Step(3);
            return sim;
        }

        static int[] Krett(Simulation sim, string foe) => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == foe).ToArray();

        [Test]
        public void ItIsAHotKrettSystemBeyondTheKilns()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = Trikk;
            Assert.That((s.Name, s.Zone, s.Stationless, s.Stations.Single().Race), Is.EqualTo(("Trikk", "badlands", false, "krett")));
            Assert.That(Travel.Rule(Data, "trikk"), Is.EqualTo("heat"));
            Assert.That(Travel.Gates(Data, "trikk").Select(g => g.Target), Is.EqualTo(new[] { "kilns", "kett" }));
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == "trikk").Ores, Is.EqualTo(new[] { "aurelite", "copper" }));
            Assert.That((s.Stations[0].At - s.Start).Length - s.Stations[0].Cells / 2f, Is.InRange(0f, 40f), "a few seconds from the arrival");
            Assert.That(TradeFeature.ShopAt(Data, s.Stations[0].Name), Is.Not.Null);
        }

        [Test]
        public void ThePacksStandApartAndFarFromTheArrivalAndTheStation()
        {
            var t = CombatTuning.Of(Data);
            var s = Trikk;
            var sight = t.SensorRange / Ships.PixelsPerCell;
            Assert.That(s.Homes.Take(4).Select(h => string.Join(" ", s.Cast.Where(c => c.HomeId == h.Id).Select(c => c.FoeId))), Is.EquivalentTo(new[] {
                "krett_scout krett_scout krett_scout", "krett_warship krett_scout krett_scout", "krett_warship krett_scout krett_scout", "krett_scout krett_scout krett_scout" }));
            Assert.That(s.Homes.Length, Is.EqualTo(8), "and four patrols farther out");
            foreach (var h in s.Homes)
            {
                Assert.That((h.At - s.Start).Length, Is.GreaterThan(sight + h.Radius + 100f), h.Id + ": nobody sees you arrive");
                Assert.That((h.At - s.Stations[0].At).Length, Is.GreaterThan(sight + h.Radius + 100f), h.Id + ": nobody waits at the dock");
                Assert.That((h.At - s.Middle).Length + h.Radius, Is.LessThan(Chart.Radius(Data, s) - 50f), h.Id);
                foreach (var o in s.Homes.Where(o => o != h)) Assert.That((h.At - o.At).Length, Is.GreaterThan(t.PackReach / Ships.PixelsPerCell + h.Radius + o.Radius), "two packs, not one");
            }
        }

        [Test]
        public void WhoWaitsAtTheArrivalIsLeftInPeace()
        {
            var sim = Game(Trikk.Start, out _);
            var fighters = sim.World.Find<Fighter>();
            for (int i = 0; i < 90 * Simulation.TickRate; i++) sim.Step();
            var all = Krett(sim, "krett_scout").Concat(Krett(sim, "krett_warship")).ToArray();
            Assert.That(all, Has.Length.EqualTo(Trikk.Cast.Length));
            Assert.That(all.Any(id => fighters.Get(id).Angry), Is.False);
        }

        [Test]
        public void AWarshipIsBareHullAndBringsItsScouts()
        {
            var sim = Game(Trikk.Start, out var player);
            var fighters = sim.World.Find<Fighter>();
            var warship = Krett(sim, "krett_warship")[0];
            Assert.That((fighters.Get(warship).HpMax, fighters.Get(warship).ShieldMax), Is.EqualTo((1000f, 0f)));
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(warship).Pos + new Vec2(20f, 0f));
            for (int i = 0; i < 10 * Simulation.TickRate && !fighters.Get(warship).Angry; i++) { ref var me = ref fighters.Get(player); me.Hp = me.HpMax; sim.Step(); }
            sim.Step(5);
            Assert.That(fighters.Get(warship).Angry, Is.True, "the Badlands: it attacks on sight");
            Assert.That(Krett(sim, "krett_scout").Count(id => fighters.Get(id).Angry), Is.EqualTo(2), "its own two scouts, no more");
        }
    }
}
