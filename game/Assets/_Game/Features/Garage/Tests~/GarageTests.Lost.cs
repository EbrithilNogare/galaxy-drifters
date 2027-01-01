using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using NUnit.Framework;

namespace GD.Features.Garage.Tests
{
    /// <summary>The three ways a lost ship comes back (docs/design/01-ship.md → Garage): a tenth of its price at once, half of that in five minutes, nothing in an hour; the waits run on with the game closed.</summary>
    public partial class GarageTests
    {
        const long Then = 1_765_432_100;

        /// <summary>A rich pilot in the free ship over the station at that second, with a Micro (4000 lode) that is whole again at <paramref name="back"/> (0: a save that does not say).</summary>
        static Simulation Lost(long now, long back, out int player)
        {
            var save = new SaveData { Lode = 10000 };
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 0, Back = back });
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out player, Save.Read(Save.Write(save, GameSave.Rules(data)), GameSave.Rules(data)), now);
            sim.Step(2);
            Dock(sim, player, true);
            return sim;
        }

        static long Wait(Simulation sim, int player) => GarageFeature.Wait(sim, Hangar(sim, player), "micro");
        static void Clock(Simulation sim, int player, long second) => Do(sim, WallClock.At(second), player);

        [Test]
        public void TenPercentBringsALostShipBackAtOnce()
        {
            var sim = Lost(Then, Then + 3000, out var player);
            Do(sim, GarageFeature.BuyOf("micro"), player);
            Assert.That((Lode(sim, player), Hangar(sim, player).Owns("micro"), Hangar(sim, player).HasLost("micro")), Is.EqualTo((9600, true, false)));
        }

        [Test]
        public void FivePercentBringsItBackInFiveMinutesAndThePilotFliesSomethingElse()
        {
            var sim = Lost(Then, Then + 3000, out var player);
            Do(sim, GarageFeature.MendOf("micro"), player);
            Assert.That((Lode(sim, player), Hangar(sim, player).Message), Is.EqualTo((9800, (string)null)));
            Assert.That(Wait(sim, player), Is.InRange(298, 300));
            Do(sim, GarageFeature.MendOf("micro"), player);
            Assert.That((Lode(sim, player), Hangar(sim, player).Message), Is.EqualTo((9800, "It is almost repaired.")), "never paid twice");
            Dock(sim, player, false);   // far from any station
            sim.Step(295 * Simulation.TickRate);
            Assert.That(Hangar(sim, player).HasLost("micro"), Is.True);
            var said = 0;
            for (var i = 0; i < 6 * Simulation.TickRate; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == GarageFeature.Mended) said++; }
            Assert.That((Hangar(sim, player).Owns("micro"), Hangar(sim, player).HasLost("micro"), said), Is.EqualTo((true, false, 1)));
        }

        [Test]
        public void AnHourBringsItBackForNothingAlsoWithTheGameClosed()
        {
            var data = AppSimTests.RepoData();
            var sim = Lost(Then, 0, out var player);
            Assert.That(Wait(sim, player), Is.InRange(3598, 3600), "a save of before says no time: the whole hour");
            Clock(sim, player, Then + 1000);   // the tab was hidden
            Assert.That(Wait(sim, player), Is.InRange(2598, 2600));
            var text = Save.Write(GameSave.Capture(sim, player, null, Then + 1000), GameSave.Rules(data));
            var later = NewGame.Create(1, data, out var p2, Save.Read(text, GameSave.Rules(data)), Then + 3500);
            later.Step(2);
            Assert.That((Hangar(later, p2).HasLost("micro"), Wait(later, p2) < 101), Is.EqualTo((true, true)));
            Assert.That(GarageFeature.CanMend(later, Hangar(later, p2), "micro", GarageTuning.Of(data)), Is.False, "paying would not make it faster");
            var after = NewGame.Create(1, data, out var p3, Save.Read(text, GameSave.Rules(data)), Then + 3700);
            after.Step(2);
            Assert.That((Hangar(after, p3).Owns("micro"), Lode(after, p3)), Is.EqualTo((true, 10000)));
            Assert.That(GameSave.Capture(after, p3, null, Then + 3700).Ships.Find(s => s.Id == "micro").Back, Is.Zero);
        }

        [Test]
        public void AClockSetBackNeverMakesItLongerThanAnHour()
        {
            var sim = Lost(Then, Then + 90_000, out var player);
            Assert.That(Wait(sim, player), Is.InRange(3598, 3600));
        }

        [Test]
        public void ASaveRefusesATimeOnAShipThatIsNotLost()
        {
            var rules = GameSave.Rules(AppSimTests.RepoData());
            var save = new SaveData();
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 10, Back = Then });
            Assert.Throws<System.FormatException>(() => Save.Write(save, rules));
        }
    }
}
