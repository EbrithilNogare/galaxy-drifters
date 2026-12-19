using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    /// <summary>Core's way of paying Antimatter (<see cref="Antimatter.Give"/>): what the daily reward uses; the Debug grant goes through it too.</summary>
    public class AntimatterTests
    {
        static Simulation Game(out int ship)
        {
            var sim = new Simulation(1, new Treasury());
            ship = sim.World.Create();
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            return sim;
        }

        static int Have(Simulation sim, int ship) => sim.World.Find<Antimatter>().Has(ship) ? sim.World.Find<Antimatter>().Get(ship).Amount : 0;

        [Test]
        public void GiveAddsAndKeepsAddingUpToTheSaveLimit()
        {
            var sim = Game(out var ship);
            Assert.That(Antimatter.Give(sim.World, ship, 10), Is.True);
            Assert.That(Antimatter.Give(sim.World, ship, 5), Is.True);
            Assert.That(Have(sim, ship), Is.EqualTo(15));
            Antimatter.Give(sim.World, ship, 5_000_000_000L);
            Assert.That(Have(sim, ship), Is.EqualTo(Save.MaxSingle), "it stops where a save can hold it");
            var other = Game(out var ship2);
            Assert.That(Antimatter.Give(other.World, ship2, long.MaxValue), Is.True);
            Assert.That(Have(other, ship2), Is.EqualTo(Save.MaxSingle), "the biggest amount cannot overflow the sum");
            Antimatter.Give(other.World, ship2, long.MaxValue);
            Assert.That(Have(other, ship2), Is.EqualTo(Save.MaxSingle));
        }

        [Test]
        public void GiveRefusesNothingToGiveANonShipAndAGameWithoutTheTreasury()
        {
            var sim = Game(out var ship);
            Assert.That(Antimatter.Give(sim.World, ship, 0), Is.False);
            Assert.That(Antimatter.Give(sim.World, ship, -5), Is.False);
            Assert.That(Antimatter.Give(sim.World, sim.World.Create(), 5), Is.False, "not a ship");
            Assert.That(sim.World.Find<Antimatter>().Has(ship), Is.False, "nothing given, no component made");
            var bare = new Simulation(1);
            var e = bare.World.Create();
            bare.World.Ships.Set(e, new Ship { Class = "nano" });
            Assert.That(Antimatter.Give(bare.World, e, 5), Is.False, "no Treasury: nobody keeps the currency");
        }
    }
}
