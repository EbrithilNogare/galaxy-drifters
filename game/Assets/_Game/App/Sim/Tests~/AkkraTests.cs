using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Akkra's nest in Trikk on the real game (docs/design/04-combat-death.md → Bosses): three spires call packs until they are broken, she stays at home while one stands, then she charges.</summary>
    public class AkkraTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "akkra");
        Simulation sim;
        int player;

        void Game(Vec2 at)
        {
            var save = new SaveData { System = "trikk", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked("laser", 1, 1));
            var shape = Ships.Find(Data, "mili").Shape;
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = new System.Collections.Generic.List<Placed> { new Placed("laser", 1, shape.Inner + shape.Engines) } });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        ref Lair Nest()
        {
            var lairs = sim.World.Find<Lair>();
            for (int id = 1; id < sim.World.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "akkra") return ref lairs.Get(id);
            throw new System.Exception("no nest");
        }

        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;

        /// <summary>Steps with the player held at a place and whole; returns the calls said.</summary>
        int Stay(Vec2 at, float seconds, System.Action each = null)
        {
            var calls = 0;
            for (int i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(at);
                ref var f = ref sim.World.Find<Fighter>().Get(player); f.Hp = f.HpMax;
                each?.Invoke();
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == LairsFeature.Called) calls++;
            }
            return calls;
        }

        void Break(int slot) => sim.World.Destroy(Nest().Spires[slot]);
        void KillScouts() { foreach (var d in Nest().Drones) if (d != 0 && sim.World.Find<Fighter>().Has(d)) sim.World.Destroy(d); }

        [Test]
        public void ThreeSpiresStandRoundHerAndNobodyCallsWhileItIsCalm()
        {
            Game(new Vec2(75, 305));
            sim.Step(20 * Simulation.TickRate);
            var n = Nest();
            Assert.That((n.SpiresUp, n.DronesOut, n.Boss != 0), Is.EqualTo((3, 0, true)));
            for (int i = 0; i < 3; i++) Assert.That((Pos(n.Spires[i]) - LairShips.SpireAt(Plan, i)).Length, Is.LessThan(.01f), "a spire never moves");
        }

        [Test]
        public void PacksOfThreeComeOneAfterAnotherAndRarerWithEverySpireBroken()
        {
            Game(new Vec2(75, 305));
            var here = Plan.At + new Vec2(0, 25);
            Assert.That(Stay(here, 12f), Is.EqualTo(1), "the second pack waits for the first to die");
            Assert.That(Nest().DronesOut, Is.EqualTo(3));
            Assert.That(Stay(here, 30f, KillScouts), Is.InRange(4, 6));
            Assert.That((LairShips.CallTicks(Plan, 1), LairShips.CallTicks(Plan, 3)), Is.EqualTo((15 * Simulation.TickRate, 5 * Simulation.TickRate)));
            for (int i = 0; i < 3; i++) Break(i);
            sim.Step(2);
            Assert.That(Nest().SpiresUp, Is.Zero);
            Assert.That(Stay(here, 40f, KillScouts), Is.Zero, "a broken spire calls nobody");
        }

        [Test]
        public void SheStaysAtHomeWhileOneSpireStandsThenCharges()
        {
            Game(new Vec2(75, 305));
            var here = Plan.At + new Vec2(0, 60);
            Stay(Plan.At + new Vec2(0, 25), CombatTuning.Of(Data).AlertSeconds + 1.5f);
            Break(0); Break(1);
            Stay(here, 8f, KillScouts);
            Assert.That((Pos(Nest().Boss) - Plan.At).Length, Is.LessThanOrEqualTo(Plan.Radius + 1f), "still home");
            Assert.That((Pos(Nest().Boss) - here).Length, Is.GreaterThan(40f));
            Break(2);
            Stay(here, 8f, KillScouts);
            Assert.That((Pos(Nest().Boss) - here).Length, Is.LessThan(20f), "she came herself");
        }

        [Test]
        public void HerDeathEndsTheNestAndPays()
        {
            Game(new Vec2(75, 305));
            Stay(Plan.At + new Vec2(0, 25), 9f);
            sim.Send(new Command(Combat.Fire, Nest().Boss));
            Stay(Plan.At + new Vec2(0, 25), 4f, () => { if (Nest().Boss != 0 && sim.World.Find<Fighter>().Has(Nest().Boss)) { ref var f = ref sim.World.Find<Fighter>().Get(Nest().Boss); if (f.Hp > 1f) f.Hp = 1f; } });
            var n = Nest();
            Assert.That((n.Boss, n.SpiresUp, n.DronesOut), Is.EqualTo((0, 0, 0)));
            Assert.That(n.Back, Is.GreaterThan(0), "away for an hour");
        }
    }
}
