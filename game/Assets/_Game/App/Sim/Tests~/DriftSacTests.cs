using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Cloak.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Oolm's Drift Sac on the real game: a ship that lies still with its guns off and unhurt is gone from sight after a moment, whoever hunted it gives up, and it is seen again as soon as it moves, fires or is hit.</summary>
    public class DriftSacTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly Vec2 Empty = new Vec2(-125f, -150f);
        const int Rate = Simulation.TickRate;
        Simulation sim;
        int player;
        readonly List<string> heard = new List<string>();

        void Game(params Placed[] fitting) => GameAt("sieve", Empty, fitting);

        void GameAt(string system, Vec2 at, params Placed[] fitting)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var p in fitting) save.Stock.Add(new Stocked(p.Module, p.Mark, 1));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting.ToList() });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);   // who lives there comes in
            heard.Clear();
        }

        void Step(int ticks) { for (var i = 0; i < ticks; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Entity == player) heard.Add(e.Type); } }

        bool Hidden => Cloaked.Is(sim.World, player);

        /// <summary>The raider of the system that hunts the ship from that far away; every other one is far off.</summary>
        int Hunter(float away)
        {
            var foes = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Find<Fighter>().Has(id) && !sim.World.Npcs.Get(id).Friendly).ToArray();
            for (var k = 0; k < foes.Length; k++) sim.World.Bodies.Get(foes[k]) = Body.At(k == 0 ? Empty + new Vec2(0f, away) : new Vec2(3000f + 200f * k, 3000f));
            ref var f = ref sim.World.Find<Fighter>().Get(foes[0]);
            f.Angry = f.Firing = true; f.Target = player;
            sim.World.Npcs.Get(foes[0]).Follow = player;
            return foes[0];
        }

        [TestCase(1, 2.5f)]
        [TestCase(3, 2f)]
        [TestCase(4, 1.667f)]
        public void AShipThatLiesStillIsGoneFromSightAfterAMoment(int mark, float seconds)
        {
            Game(new Placed("drift", mark, 0));
            Hunter(500f);
            Step((int)(seconds * Rate) - 6);
            Assert.That(Hidden, Is.False);
            Step(9);
            Assert.That((Hidden, heard.Count(e => e == CloakFeature.Adrift)), Is.EqualTo((true, 1)));
            Step(60 * Rate);
            Assert.That((Hidden, heard.Contains(CloakFeature.Off)), Is.EqualTo((true, false)), "for as long as it lies there");
        }

        [Test]
        public void WithoutTheSacNobodyLosesAShipThatLiesStill()
        {
            Game();
            Hunter(500f);
            Step(10 * Rate);
            Assert.That(Hidden, Is.False);
        }

        [Test]
        public void WhoHuntsItGivesUpAndMovingEndsIt()
        {
            Game(new Placed("drift", 3, 0), new Placed("thruster", 1, Ships.Find(Data, "mili").Shape.Inner));
            var foe = Hunter(45f);   // out of its lasers' reach, well inside its sight
            for (var i = 0; i < 3 * Rate && !Hidden; i++) { sim.World.Bodies.Get(foe) = Body.At(Empty + new Vec2(0f, 45f)); Step(1); }
            Assert.That(Hidden, Is.True);
            Step(2);
            Assert.That((sim.World.Find<Fighter>().Get(foe).Angry, sim.World.Npcs.Get(foe).Follow), Is.EqualTo((false, 0)));
            sim.Send(new Command(Commands.MoveTo, player, Empty + new Vec2(60f, 0f)));
            Step(Rate);
            Assert.That((Hidden, heard.Last(e => e.StartsWith("cloak"))), Is.EqualTo((false, CloakFeature.Off)));
        }

        [Test]
        public void AShipUnderFireIsNotLost()
        {
            Game(new Placed("drift", 4, 0));
            var foe = Hunter(8f);
            for (var i = 0; i < 6 * Rate && sim.World.Alive(player); i++)
            {
                if (sim.World.Bodies.Has(foe)) sim.World.Bodies.Get(foe) = Body.At(sim.World.Bodies.Get(player).Pos + new Vec2(0f, 8f));
                sim.World.Find<Fighter>().Get(player).Hp = 300f;
                Step(1);
            }
            Assert.That(sim.World.Ships.Get(player).CombatUntil, Is.GreaterThan(0), "it was hit");
            Assert.That(heard, Does.Not.Contain(CloakFeature.Adrift));
        }

        [Test]
        public void AHitShowsItAgain()
        {
            Game(new Placed("drift", 3, 0));
            Hunter(500f);
            Step(3 * Rate);
            Assert.That(Hidden, Is.True);
            sim.World.Ships.Get(player).CombatUntil = sim.Tick + 600;   // what a hit does (Combat's beam)
            Step(1);
            Assert.That(Hidden, Is.False);
            Step(3 * Rate);
            Assert.That(Hidden, Is.True, "and it can lie still again");
        }

        /// <summary>A Drift Sac and a laser fitted, the raider close by and kept alive and harmless, and one hit taken: Core's fight mark then stands still for ten seconds.</summary>
        int Armed()
        {
            var shape = Ships.Find(Data, "mili").Shape;
            Game(new Placed("drift", 4, 0), new Placed("laser", 1, shape.Inner + shape.Engines));
            var foe = Hunter(6f);
            sim.World.Ships.Get(player).CombatUntil = sim.Tick + 600;
            return foe;
        }

        void Beside(int foe, int ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                ref var f = ref sim.World.Find<Fighter>().Get(foe);
                f.Hp = 300f;
                sim.World.Npcs.Get(foe).Holds = true;   // it never fires
                sim.World.Bodies.Get(foe) = Body.At(Empty + new Vec2(0f, 6f));
                Step(1);
            }
        }

        bool Guns => sim.World.Find<Gunfire>().Get(player).On;

        [Test]
        public void AShipThatFiresIsNotLyingStillHoweverLongAgoItWasHit()
        {
            var foe = Armed();
            sim.Send(new Command(Combat.Fire, foe));
            Beside(foe, 4 * Rate);
            Assert.That((Guns, Hidden, heard.Contains(CloakFeature.Adrift)), Is.EqualTo((true, false, false)), "the guns go on, nothing hides the ship");
        }

        [Test]
        public void FireShowsItAndTheGunsGoOn()
        {
            var foe = Armed();
            Beside(foe, 4 * Rate);
            Assert.That(Hidden, Is.True, "still, and not firing");
            heard.Clear();
            sim.Send(new Command(Combat.Fire, foe));
            Beside(foe, 3 * Rate);
            Assert.That((Guns, Hidden, heard.Count(e => e == CloakFeature.Off), heard.Contains(CloakFeature.Adrift)), Is.EqualTo((true, false, 1, false)), "seen again, told once, and firing");
        }

        [Test]
        public void OverADockItStaysInSight()
        {
            GameAt("sol", StarSystem.Find(Data, "sol").Stations[0].At, new Placed("drift", 3, 0));
            Step(5 * Rate);
            Assert.That(Hidden, Is.False);
        }

        [Test]
        public void ItIsABlockOfFourAndOneMore()
        {
            var rules = new FitRules(Data);
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            Assert.That(Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed("drift", 1, 0) }, c) == 0), Is.EqualTo(new[] { 0, 1, 3, 4, 6 }));
        }
    }
}
