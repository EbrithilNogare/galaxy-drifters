using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Bell.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Umbra's Bell on the real game: it stops the engines of every enemy in reach for three seconds, whatever they steer, they still shoot; then it rests; no friend and no boss is stopped.</summary>
    public class BellTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly BellTuning Tuning = BellTuning.Of(Data);
        static readonly Vec2 Empty = new Vec2(-125f, -150f);
        const int Rate = Simulation.TickRate;
        Simulation sim;
        int player, foe;

        /// <summary>A Mili with a Bell of that mark in the Sieve, one raider that hunts it from <paramref name="away"/> cells, all others far off.</summary>
        void Game(int mark, float away)
        {
            var save = new SaveData { System = "sieve", X = Empty.X, Y = Empty.Y, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            if (mark > 0) { save.Stock.Add(new Stocked("bell", mark, 1)); save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("bell", mark, 0) } }); }
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            var foes = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Find<Fighter>().Has(id) && !sim.World.Npcs.Get(id).Friendly).ToArray();
            foe = foes[0];
            for (var k = 0; k < foes.Length; k++) sim.World.Bodies.Get(foes[k]) = Body.At(k == 0 ? Empty + new Vec2(0f, away) : new Vec2(3000f + 200f * k, 3000f));
            ref var f = ref sim.World.Find<Fighter>().Get(foe);
            f.Angry = f.Firing = true; f.Target = player;
            sim.World.Npcs.Get(foe).Follow = player;
        }

        void Ring() { sim.Send(new Command(BellFeature.Ring, player)); sim.Step(1); }
        float Speed => sim.World.Bodies.Get(foe).Vel.Length;

        [Test]
        public void AHunterDriftsToAStopAndComesOnAgainAfterThreeSeconds()
        {
            Game(1, 25f);
            sim.Step(Rate);
            var hunts = Speed;
            Assert.That(hunts, Is.GreaterThan(1f), "it comes closer");
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.True);
            sim.Step(Rate);
            Assert.That(Speed, Is.LessThan(hunts * .1f), "dead in space after a second");
            sim.Step((int)((Tuning.Seconds - 1f) * Rate) - 2);
            Assert.That((BellFeature.Dead(sim.World, foe), Speed < hunts * .1f), Is.EqualTo((true, true)), "for all three seconds");
            sim.Step(Rate);
            Assert.That(BellFeature.Dead(sim.World, foe), Is.False);
            Assert.That(Speed, Is.GreaterThan(.5f), "its engines are back");
        }

        /// <summary>A Krett that rams and an enemy that dashes at a far shooter are stopped like any other (docs/design/04-combat-death.md → The Lance, The surge).</summary>
        [TestCase("krett_warship", true), TestCase("umbra_warship", false)]
        public void ItStopsARamAndADashToo(string kind, bool ram)
        {
            Game(3, 30f);
            var f = Data.Get(Foe.Topic()).Single(x => x.Id == kind);
            sim.World.Npcs.Get(foe).Class = f.ClassId; sim.World.Npcs.Get(foe).Foe = kind;
            sim.World.Find<Fighter>().Remove(foe);
            sim.Step(1);
            var fast = 0f;
            for (var i = 0; i < 40 * Rate && fast < 20f; i++)
            {
                ref var me = ref sim.World.Find<Fighter>().Get(player);
                me.Hp = me.HpMax;
                ref var it = ref sim.World.Find<Fighter>().Get(foe);
                it.Angry = it.Firing = true; it.Target = player; it.Hp = it.HpMax;
                sim.World.Npcs.Get(foe).Follow = player;
                if (!ram && it.Surge >= 0 && it.Surge < CombatTuning.Of(Data).SurgeGo) { it.LanceTick = 0; it.Surge = CombatTuning.Of(Data).SurgeGo; sim.World.Bodies.Get(foe) = Body.At(Empty + new Vec2(0f, 36f)); }   // as after three seconds of shots from too far
                sim.Step(1);
                fast = Speed;
            }
            Assert.That(fast, Is.GreaterThanOrEqualTo(20f), "it shoots forward");
            Ring();
            sim.Step(Rate / 2);
            Assert.That(Speed, Is.LessThan(fast * .2f), "and hangs there half a second later");
        }

        [Test]
        public void ItStillShoots()
        {
            Game(1, 8f);
            Ring();
            sim.World.Find<Fighter>().Get(player).Hp = 300f;
            sim.Step(2 * Rate);
            Assert.That(BellFeature.Dead(sim.World, foe), Is.True);
            Assert.That(sim.World.Find<Fighter>().Get(player).Hp, Is.LessThan(300f));
        }

        [TestCase(1, 28f, true)]
        [TestCase(1, 34f, false)]
        [TestCase(3, 36f, true)]
        [TestCase(3, 42f, false)]
        [TestCase(4, 43f, true)]
        public void ItsMarkSaysHowFarItReaches(int mark, float away, bool stopped)
        {
            Game(mark, away);
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.EqualTo(stopped));
        }

        [Test]
        public void ItRestsBeforeItRingsAgain()
        {
            Game(1, 25f);
            Ring();
            Assert.That(BellFeature.Rests(sim.World, player), Is.EqualTo(Simulation.Ticks(Tuning.Rest)));
            sim.Step(Simulation.Ticks(Tuning.Rest) - 2);
            sim.World.Bodies.Get(foe) = Body.At(sim.World.Bodies.Get(player).Pos + new Vec2(0f, 20f));
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.False, "a tick too early");
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.True);
        }

        [Test]
        public void WithoutABellNothingRings()
        {
            Game(0, 25f);
            Ring();
            Assert.That((BellFeature.Dead(sim.World, foe), BellFeature.Rests(sim.World, player)), Is.EqualTo((false, 0)));
        }

        [Test]
        public void NoFriendAndNoBossIsStopped()
        {
            Game(1, 25f);
            sim.World.Npcs.Get(foe).Friendly = true;
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.False, "a friend");
            Game(1, 25f);
            sim.World.Npcs.Get(foe).Foe = "oru";
            Ring();
            Assert.That(BellFeature.Dead(sim.World, foe), Is.False, "a boss");
            Assert.That(Tuning.Deaf, Is.EquivalentTo(Data.Get(Foe.Topic()).Where(f => f.Boss).Select(f => f.Id).Append("deaf-one")), "every boss and the Umbra who cannot hear, nobody else");
        }

        [Test]
        public void ItIsACornerOfFiveCells()
        {
            var rules = new FitRules(Data);
            var mili = rules.Ship("mili").Shape;   // 3 x 3 cells
            Assert.That(Enumerable.Range(0, 9).Where(c => rules.At(mili, new List<Placed> { new Placed("bell", 1, 0) }, c) == 0), Is.EqualTo(new[] { 0, 3, 6, 7, 8 }));
        }

        [Test]
        public void TwoDoNoMoreThanOne()
        {
            var rules = new FitRules(Data);
            var list = new List<Placed>();
            var stock = new ModuleStock();
            stock.Add("bell", 3, 2);
            var max = rules.Ship("max").Shape;
            for (var cell = 0; cell < max.Inner && list.Count < 2; cell++) rules.Put(max, stock, list, new Placed("bell", 3, cell));
            Assert.That(list.Count, Is.EqualTo(2));
            Assert.That(rules.Report("max", list).Stats.Bell, Is.EqualTo(rules.Report("max", list.GetRange(0, 1)).Stats.Bell).And.GreaterThan(0f));
        }
    }
}
