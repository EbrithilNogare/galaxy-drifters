using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Lissa in Wehla on the real game (docs/design/04-combat-death.md → Species bosses): silk takes every hit while one of her four spinners lives, then she is open until she has spun new ones.</summary>
    public class LissaTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "lissa");
        Simulation sim;
        int player;

        void Game(Vec2 at)
        {
            var save = new SaveData { System = "wehla", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Flying = "mili" };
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
            for (int id = 1; id < sim.World.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "lissa") return ref lairs.Get(id);
            throw new System.Exception("no lair");
        }

        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;

        /// <summary>Steps with the player held at a place and whole; returns how often she spun.</summary>
        int Stay(Vec2 at, float seconds, System.Action each = null)
        {
            var calls = 0;
            for (int i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(at);
                ref var f = ref sim.World.Find<Fighter>().Get(player); f.Hp = f.HpMax;
                each?.Invoke();
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == LairsFeature.Spun) calls++;
            }
            return calls;
        }

        void Kill(int slot) => sim.World.Destroy(Nest().Spires[slot]);
        float Hull => sim.World.Find<Fighter>().Get(Nest().Boss).Hp;
        static readonly Vec2 Far = new Vec2(290, 130);

        [Test]
        public void FourSpinnersCircleHerFarOut()
        {
            Game(Far);
            sim.Step(20 * Simulation.TickRate);
            var n = Nest();
            Assert.That((n.SpiresUp, sim.World.Npcs.Get(n.Boss).Shell), Is.EqualTo((4, true)));
            foreach (var s in n.Spires) Assert.That((Pos(s) - Plan.At).Length, Is.EqualTo(Plan.Spires.From).Within(.5f));
            var before = Pos(n.Spires[0]);
            sim.Step(Simulation.TickRate);
            Assert.That((Pos(n.Spires[0]) - before).Length, Is.EqualTo(Plan.Spires.Turn).Within(.2f), "they go round");
        }

        [Test]
        public void SilkTakesEveryHitUntilTheLastSpinnerIsDead()
        {
            Game(Far);
            var here = Plan.At + new Vec2(0, 14);
            Stay(here, 2f);
            var full = Hull;
            sim.Send(new Command(Combat.Fire, Nest().Boss));
            Stay(here, 5f);
            Assert.That(sim.World.Find<Fighter>().Get(Nest().Boss).Hits, Is.GreaterThan(0));
            Assert.That(Hull, Is.EqualTo(full));
            for (int i = 0; i < 3; i++) Kill(i);
            Stay(here, 3f);
            Assert.That(Hull, Is.EqualTo(full), "one spinner is enough");
            Kill(3);
            Stay(here, 5f);
            Assert.That(Hull, Is.LessThan(full));
        }

        [Test]
        public void SheSpinsNewOnesAfterAWhileAndTheyRunOutToTheirRing()
        {
            Game(Far);
            var here = Plan.At + new Vec2(0, 30);
            Stay(here, 1f);
            for (int i = 0; i < 4; i++) Kill(i);
            Assert.That(Stay(here, Plan.Spires.OpenSeconds - 2f), Is.Zero);
            Assert.That(sim.World.Npcs.Get(Nest().Boss).Shell, Is.False);
            Assert.That(Stay(here, 4f), Is.EqualTo(1));
            Assert.That((Nest().SpiresUp, sim.World.Npcs.Get(Nest().Boss).Shell), Is.EqualTo((4, true)));
            Stay(here, 8f);
            foreach (var s in Nest().Spires) Assert.That((Pos(s) - Plan.At).Length, Is.EqualTo(Plan.Spires.From).Within(1f));
        }

        [Test]
        public void HerDeathEndsItAndHerSpinnersGoWithHer()
        {
            Game(Far);
            var here = Plan.At + new Vec2(0, 14);
            Stay(here, 1f);
            for (int i = 0; i < 4; i++) Kill(i);
            Stay(here, .2f);
            sim.Send(new Command(Combat.Fire, Nest().Boss));
            var beaten = false;
            Stay(here, 4f, () => { foreach (var e in sim.Events.Items) beaten |= e.Type == LairsFeature.BeatenOf("lissa"); if (Nest().Boss != 0) { ref var f = ref sim.World.Find<Fighter>().Get(Nest().Boss); if (f.Hp > 1f) f.Hp = 1f; } });
            Assert.That((beaten, Nest().Boss, Nest().SpiresUp), Is.EqualTo((true, 0, 0)));
            Assert.That(Nest().Back, Is.GreaterThan(0), "away for an hour");
        }
    }
}
