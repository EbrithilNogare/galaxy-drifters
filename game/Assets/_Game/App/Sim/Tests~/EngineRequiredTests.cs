using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Flight.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Speed comes only from engines (decisions 2026-12-19): a player can never get stuck for want of one. Every way to end up with no engine and the rule that closes it: the last engine cannot be sold,
    /// a save without one gets one, a ship with an empty fitting is fitted where it stands (fitting works anywhere outside a fight), a move order with no engine says so.</summary>
    public class EngineRequiredTests
    {
        const int EngineSlot = 3;   // the Nano's engine cell (data/start.json)

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Game(out int player, SaveData save = null)
        {
            var sim = NewGame.Create(1, Repo(), out player, save, 0);
            sim.Step(3);
            return sim;
        }

        static void Do(Simulation sim, string type, int player, float x = 0, float y = 0)
        {
            sim.Send(new Command(type, player, new Vec2(x, y)));
            sim.Step(2);
        }

        static float Speed(Simulation sim, int player) => sim.World.Stats.Get(player).Speed;
        static int Engines(Simulation sim, int player) => Locker.Of(sim.World, player).Items.At(Index(sim, player)).Count;

        static int Index(Simulation sim, int player)
        {
            var items = Locker.Of(sim.World, player).Items;
            for (int i = 0; i < items.Entries; i++) if (items.At(i).Module == "thruster") return i;
            return -1;
        }

        static void AtStation(Simulation sim, int player) => sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(2).Pos);

        [Test]
        public void TheLastEngineCannotBeSoldButAnotherCopyCan()
        {
            var sim = Game(out var player);
            AtStation(sim, player);
            Do(sim, FitFeature.Take, player, EngineSlot);
            Assert.That(Speed(sim, player), Is.EqualTo(0f), "no engine fitted: no speed");
            var purse = sim.World.Find<Purse>();
            var lode = purse.Get(player).Lode;
            Do(sim, TradeFeature.ResellOf("thruster", 1), player);
            Assert.That((purse.Get(player).Message, purse.Get(player).Lode, Engines(sim, player)), Is.EqualTo(("Keep your last engine: no engine, no flight.", lode, 1)), "the only Thruster stays, even unfitted");
            Do(sim, TradeFeature.BuyOf("thruster", 1), player);   // 300 of the 500 lode
            Do(sim, TradeFeature.ResellOf("thruster", 1), player);
            Assert.That((purse.Get(player).Message, Engines(sim, player)), Is.EqualTo(((string)null, 1)), "with a second copy one can go");
        }

        [Test]
        public void ADifferentMarkOfEngineCountsAsAnEngineToo()
        {
            var sim = Game(out var player);
            AtStation(sim, player);
            Do(sim, FitFeature.Take, player, EngineSlot);
            Locker.Of(sim.World, player).Items.Add("thruster", 2, 1);
            Do(sim, TradeFeature.ResellOf("thruster", 1), player);
            Assert.That(sim.World.Find<Purse>().Get(player).Message, Is.Null, "an M2 Thruster is left to fly with");
            Assert.That(Locker.Of(sim.World, player).Items.Count("thruster", 1), Is.EqualTo(0));
        }

        [Test]
        public void ASaveThatOwnsNoEngineGetsOneStandardEngineAndTheShipInSpaceFitsItThere()
        {
            var save = new SaveData { X = 400, Y = 300 };   // far from the station: in space
            save.Stock.Add(new Stocked("shield", 1, 1));
            var sim = Game(out var player, save);
            Assert.That(Locker.Of(sim.World, player).Items.Count("thruster", 1), Is.EqualTo(1), "an old save that sold its last engine gets one standard engine");
            Assert.That(Speed(sim, player), Is.EqualTo(0f), "nothing is fitted in it");
            var at = sim.World.Bodies.Get(player).Pos;
            Assert.That((at - sim.World.Bodies.Get(2).Pos).Length, Is.GreaterThan(100f), "in space, not at a station");
            Do(sim, FitFeature.Place + ":thruster:1", player, EngineSlot);
            Assert.That(Speed(sim, player), Is.EqualTo(160f).Within(1e-3), "fitting works anywhere outside a fight");
            Do(sim, Commands.MoveTo, player, 0, 0);
            Assert.That(sim.World.Find<Flying>().Get(player).Going, Is.True, "and the ship flies");
        }

        [Test]
        public void ASaveThatHasAnEngineOfAnyMarkGetsNoExtraOne()
        {
            var save = new SaveData();
            save.Stock.Add(new Stocked("thruster", 3, 1));
            var sim = Game(out var player, save);
            var items = Locker.Of(sim.World, player).Items;
            Assert.That((items.Count("thruster", 1), items.Count("thruster", 3)), Is.EqualTo((0, 1)));
        }

        [Test]
        public void AShipWithAnEmptyFittingStandsStillSaysWhyAndFliesOnceFitted()
        {
            var save = new SaveData { Flying = "micro" };   // a ship bought and boarded: its setup is empty, the Thruster is the player's one, shared
            save.Ships.Add(new OwnedShip { Id = "micro", Hp = 160 });
            save.Stock.Add(new Stocked("thruster", 1, 1));
            var sim = Game(out var player, save);
            var flying = sim.World.Find<Flying>();
            Assert.That(Speed(sim, player), Is.EqualTo(0f));
            Do(sim, Commands.MoveTo, player, 50, 0);
            Assert.That((flying.Get(player).Going, flying.Get(player).Refused), Is.EqualTo((false, 1)), "the order is refused, the View says: " + ShipSpeeds.NoEngine);
            sim.Step(60);
            Assert.That(sim.World.Bodies.Get(player).Vel.Length, Is.EqualTo(0f), "it does not move");
            var micro = Repo().Get(Ships.Topic()).First(s => s.Id == "micro");
            Do(sim, FitFeature.Place + ":thruster:1", player, micro.Shape.Inner);
            Assert.That(Speed(sim, player), Is.EqualTo(640f / 4.6f).Within(1e-3));
            Do(sim, Commands.MoveTo, player, 50, 0);
            Assert.That(flying.Get(player).Going, Is.True);
        }

        [Test]
        public void ALostShipWakesDockedInTheFreeShipWithTheEngineStillOwned()
        {
            var sim = Game(out var player);
            var stock = Locker.Of(sim.World, player).Items;
            sim.Send(new Command(FitFeature.Take, player, new Vec2(EngineSlot, 0)));
            sim.Step(2);
            sim.World.Ships.Get(player).CombatUntil = 0;
            sim.Emit(new Event(ShipEvents.Lost, player, point: sim.World.Bodies.Get(player).Pos));
            sim.Step(3);
            var dock = Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out _);
            Assert.That(dock || (sim.World.Bodies.Get(player).Pos - sim.World.Bodies.Get(2).Pos).Length < 400f, Is.True, "it wakes at the station");
            Assert.That(stock.Count("thruster", 1), Is.GreaterThanOrEqualTo(1), "the engine is still owned (a loss keeps the modules), so the free ship is fitted there");
            Do(sim, FitFeature.Place + ":thruster:1", player, EngineSlot);
            Assert.That(Speed(sim, player), Is.EqualTo(160f).Within(1e-3));
        }

        static int FarRock(Simulation sim, int player)
        {
            var here = sim.World.Bodies.Get(player).Pos;
            for (int id = 1; id < sim.World.NextId; id++)
                if (sim.World.Pickups.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - here).Length > 40f) return id;
            throw new System.InvalidOperationException("no rock in reach of the test");
        }

        [Test]
        public void ATapOnARockWithNoEngineIsRefusedEachTimeAndWorksOnceTheEngineIsFitted()
        {
            var sim = Game(out var player);
            var rock = FarRock(sim, player);
            var flying = sim.World.Find<Flying>();
            Do(sim, FitFeature.Take, player, EngineSlot);
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(3);
            Assert.That(flying.Get(player).Refused, Is.EqualTo(1), "the first tap: the move was sent, flight refused it, the line shows");
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(3);
            Assert.That(flying.Get(player).Refused, Is.EqualTo(2), "the same tap again: refused again, not silently dead");
            Do(sim, FitFeature.Place + ":thruster:1", player, EngineSlot);
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(3);
            Assert.That(flying.Get(player).Going, Is.True, "the same tap with the engine fitted: the queue is not dead, the ship flies to the rock");
            sim.Step(60);
            Assert.That(sim.World.Bodies.Get(player).Vel.Length, Is.GreaterThan(1f));
        }

        [Test]
        public void TakingTheEngineOutOnTheWayToARockEndsTheWalkAndTheNextTapFliesAgain()
        {
            var sim = Game(out var player);
            var rock = FarRock(sim, player);
            var flying = sim.World.Find<Flying>();
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(30);
            Assert.That(flying.Get(player).Going, Is.True);
            Do(sim, FitFeature.Take, player, EngineSlot);
            sim.Step(5);
            Assert.That((flying.Get(player).Going, flying.Get(player).Refused), Is.EqualTo((false, 1)), "the walk ends and says why");
            sim.Step(120);
            Assert.That(flying.Get(player).Refused, Is.EqualTo(1), "and it does not go on sending");
            Do(sim, FitFeature.Place + ":thruster:1", player, EngineSlot);
            sim.Send(new Command(Pickups.Take, rock));
            sim.Step(3);
            Assert.That(flying.Get(player).Going, Is.True, "the next tap on the same rock flies");
        }

        [Test]
        public void AFlightInProgressEndsCleanlyWhenTheEngineIsTakenOut()
        {
            var sim = Game(out var player);
            Do(sim, Commands.MoveTo, player, 300, 0);
            sim.Step(30);
            Assert.That(sim.World.Bodies.Get(player).Vel.Length, Is.GreaterThan(1f), "it flies");
            Do(sim, FitFeature.Take, player, EngineSlot);
            sim.Step(200);
            var b = sim.World.Bodies.Get(player);
            Assert.That(float.IsFinite(b.Pos.X) && float.IsFinite(b.Pos.Y) && float.IsFinite(b.Vel.X) && float.IsFinite(b.Vel.Y), Is.True, "no NaN");
            Assert.That(b.Vel.Length, Is.LessThan(0.01f), "it drifts to a stop");
            Assert.That(sim.World.Find<Flying>().Get(player).Going, Is.False, "and the course is over");
        }
    }
}
