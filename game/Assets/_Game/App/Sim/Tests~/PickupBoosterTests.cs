using GD.Core.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Pickup Booster (Fit writes ShipStats.PickupBoost, Core's Errands shorten the break-up of what the ship reaches): in the whole game, since it needs Fit and Mining together.</summary>
    public class PickupBoosterTests
    {
        static Simulation Game(out int player)
        {
            var sim = NewGame.Create(1, AppSimTests.RepoData(), out player);
            sim.Step();
            return sim;
        }

        /// <summary>Breaks up the rock the ship stands beside: the ticks from taking it to its going.</summary>
        static int BreakTicks(bool booster, int mark = 1)
        {
            var sim = Game(out var player);
            if (booster)
            {
                Locker.Of(sim.World, player).Items.Add("pickup", mark, 1);
                sim.Send(new Command(FitFeature.PlaceOf("pickup", mark), player, new Vec2(1, 0)));   // on the Generator's cell
                sim.Step(2);
            }
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(8).Pos + new Vec2(1, 0));
            sim.Send(new Command(Pickups.Take, 8, Vec2.Zero));
            var taken = 0;
            for (int i = 1; i < 400 && sim.World.Alive(8); i++)
            {
                sim.Step();
                if (taken == 0 && sim.World.Pickups.Get(8).Taken != 0) taken = sim.Tick;
            }
            Assert.That(sim.World.Alive(8), Is.False, "the rock breaks up and is gone");
            return sim.Tick - taken;
        }

        /// <summary>The tick the ship reaches the rock, flying at it from far away (the tick it is taken), with a Pickup Booster of that mark or none (0).</summary>
        static (int tick, float away) Reach(int mark)
        {
            var sim = Game(out var player);
            if (mark > 0)
            {
                Locker.Of(sim.World, player).Items.Add("pickup", mark, 1);
                sim.Send(new Command(FitFeature.PlaceOf("pickup", mark), player, new Vec2(1, 0)));
                sim.Step(2);
            }
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(8).Pos + new Vec2(60, 0));
            sim.Send(new Command(Pickups.Take, 8, Vec2.Zero));
            for (int i = 0; i < 1500; i++)
            {
                sim.Step();
                if (sim.World.Pickups.Get(8).Taken != 0) return (i, (sim.World.Bodies.Get(player).Pos - sim.World.Bodies.Get(8).Pos).Length);
            }
            Assert.Fail("the rock was never taken");
            return default;
        }

        [Test]
        public void AShipWithAPickupBoosterTakesARockFromFurtherAwayAndSoonerThanWithout()
        {
            var plain = Reach(0);
            var boosted = Reach(1);
            Assert.That(boosted.away, Is.GreaterThan(plain.away * 1.4f), "M1: 50% more reach (1.5 times as far away)");
            Assert.That(boosted.tick, Is.LessThan(plain.tick), "it stops earlier, so it takes the rock sooner");
        }

        [Test]
        public void APickupBoosterShortensTheBreakUpOfARockByItsPercentAndWithoutOneItTakesTheDataTime()
        {
            var plain = BreakTicks(false);
            Assert.That(plain, Is.InRange(41, 43), "data/pickup.json breakSeconds 1.4 = 42 ticks");
            Assert.That(BreakTicks(true), Is.InRange(27, 29).Or.EqualTo(28), "M1: 50% faster: 42 / 1.5 = 28 ticks");
            Assert.That(BreakTicks(true, 2), Is.InRange(23, 25), "M2: 75% faster (the mark's multiplier 1.5): 42 / 1.75 = 24 ticks");
        }
    }
}
