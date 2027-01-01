using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Fit.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The two Krett modules on the real game (docs/design/04-combat-death.md → Weapons): the Shard Laser's beam splits to two more enemies that fight you, the Prism Plate sends a fifth back; both are bought with Krett Teeth.</summary>
    public class KrettModulesTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        Simulation sim;
        Store<Fighter> fighters;
        int player, a, b;

        /// <summary>A Mili with those modules in the Swallow, beside two scouts of one pack; every other scout is far away.</summary>
        void Game(params Placed[] fitting)
        {
            var save = new SaveData { System = "swallow", X = 70, Y = 0, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var g in fitting.GroupBy(p => (p.Module, p.Mark))) save.Stock.Add(new Stocked(g.Key.Module, g.Key.Mark, g.Count()));
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = fitting.ToList() });
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            fighters = sim.World.Find<Fighter>();
            var scouts = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_scout").Take(2).ToArray();
            (a, b) = (scouts[0], scouts[1]);
        }

        /// <summary>One second of firing at the first scout, both held still beside the player; the HP each lost.</summary>
        (float a, float b, float me) Second(float apart, bool angry = true)
        {
            sim.Send(new Command(Combat.Fire, a));
            var (ha, hb, me) = (0f, 0f, 0f);
            for (int i = 0; i < 36; i++)
            {
                var at = new Vec2(70, 0);
                sim.World.Bodies.Get(player) = Body.At(at); sim.World.Bodies.Get(a) = Body.At(at + new Vec2(12, 0)); sim.World.Bodies.Get(b) = Body.At(at + new Vec2(12, apart));
                if (!angry) sim.World.Npcs.Get(b).Foe = "mili";   // of no pack: it does not join in
                foreach (var id in new[] { a, b, player }) { ref var f = ref fighters.Get(id); f.Hp = f.HpMax; }
                sim.Step();
                ha += fighters.Get(a).HpMax - fighters.Get(a).Hp; hb += fighters.Get(b).HpMax - fighters.Get(b).Hp; me += fighters.Get(player).HpMax - fighters.Get(player).Hp;
            }
            return (ha, hb, me);
        }

        static Placed Out(string id, int slot) => new Placed(id, 3, Ships.Find(Data, "mili").Shape.Inner + Ships.Find(Data, "mili").Shape.Engines + slot);

        [Test]
        public void ASplitBeamDoesMostOfItsDamageToASecondEnemyNearby()
        {
            Game(Out("shard", 0));
            Assert.That((sim.World.Stats.Get(player).Dps, sim.World.Stats.Get(player).Shard), Is.EqualTo((44f, 30.8f)).Within(1e-3));
            var hit = Second(8f);
            Assert.That(hit.a, Is.GreaterThan(30f));
            Assert.That(hit.b, Is.EqualTo(hit.a * .7f).Within(1.5f));
            Assert.That(fighters.Get(player).Split, Is.EqualTo(b).Or.EqualTo(0));
        }

        /// <summary>The Shard Laser's job (docs/design/04-combat-death.md → Weapons): against three it does more in all than a Laser of its level, against one alone less. A fourth is left out.</summary>
        [TestCase("shard", 1, 44f), TestCase("laser", 1, 79.2f), TestCase("shard", 3, 105.6f), TestCase("laser", 3, 79.2f), TestCase("shard", 4, 105.6f)]
        public void TheShardLaserIsTheGunAgainstGroups(string gun, int enemies, float dps)
        {
            Game(Out(gun, 0));
            var all = new List<int> { a };
            while (all.Count < enemies) { var id = sim.World.Create(); sim.World.Bodies.Set(id, Body.At(new Vec2(70, 0))); sim.World.Npcs.Set(id, sim.World.Npcs.Get(a)); all.Add(id); }
            sim.World.Bodies.Get(b) = Body.At(new Vec2(400, 400));
            sim.Step();
            sim.Send(new Command(Combat.Fire, a));
            var lost = new float[enemies];
            var ticks = 72;   // two whole cycles of 1.0 s of beam and 0.2 s of rest
            for (int i = 0; i < ticks; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(new Vec2(70, 0));
                fighters.Get(player).Hp = fighters.Get(player).HpMax;
                for (int k = 0; k < enemies; k++) { sim.World.Bodies.Get(all[k]) = Body.At(new Vec2(82, 5 * k)); ref var f = ref fighters.Get(all[k]); f.Hp = f.HpMax; f.Shield = 0f; f.Angry = f.Firing = true; f.Target = player; }
                sim.Step();
                for (int k = 0; k < enemies; k++) lost[k] += fighters.Get(all[k]).HpMax - fighters.Get(all[k]).Hp;
            }
            Assert.That(lost.Sum() / (ticks / (float)Simulation.TickRate), Is.EqualTo(dps).Within(dps * .06f));
            Assert.That(lost.Count(l => l > 0f), Is.EqualTo(gun == "shard" ? System.Math.Min(3, enemies) : 1));
        }

        [Test]
        public void ItNeverReachesOneTooFarOrOneThatDoesNotFightYouAndALaserDoesNotSplit()
        {
            Game(Out("shard", 0));
            Assert.That(Second(25f).b, Is.Zero, "400 px are 20 cells");
            Game(Out("laser", 0));
            Assert.That(Second(8f).b, Is.Zero);
            Game(Out("shard", 0));
            Assert.That(Second(8f, false).b, Is.Zero, "a calm ship is left alone");
        }

        [Test]
        public void APrismPlateSendsAFifthOfTheLaserDamageBack()
        {
            Game(new Placed("prism", 3, 0), Out("laser", 0));
            var laser = Second(8f);
            Assert.That(laser.me, Is.GreaterThan(5f), "they shoot");
            Assert.That(laser.b, Is.GreaterThan(0f), "only what was thrown back hits the second one");
            Assert.That(laser.b, Is.LessThanOrEqualTo(laser.me * .2f + .01f));
            Game(Out("laser", 0));
            Assert.That(Second(8f).b, Is.Zero, "no plate, nothing back");
        }

        /// <summary>A hand-edited save of today: two plates in the ship flown and two in one in the garage, and an M4 plate. It loads; each ship keeps one, the M4 one is not fitted.</summary>
        [Test]
        public void AShipCarriesOnePlateFromAStoredFittingByHandAndAfterBoarding()
        {
            var at = StarSystem.Find(Data, "sol").Stations[0].At;
            var save = new SaveData { System = "sol", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Ships.Add(new OwnedShip { Id = "mids", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked("prism", 3, 2)); save.Stock.Add(new Stocked("prism", 4, 1)); save.Stock.Add(new Stocked("thruster", 1, 1));
            var engine = Ships.Find(Data, "mili").Shape.Inner;
            save.Setups.Add(new ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("prism", 3, 0), new Placed("prism", 3, 3), new Placed("thruster", 1, engine) } });
            save.Setups.Add(new ShipSetup { Ship = "mids", Fitting = new List<Placed> { new Placed("prism", 4, 0), new Placed("prism", 3, 2), new Placed("prism", 3, 5) } });
            var rules = GameSave.Rules(Data);
            sim = NewGame.Create(1, Data, out player, Save.Read(Save.Write(save, rules), rules), 0);
            sim.Step(3);
            string Plates(string ship) => string.Join(" ", FitFeature.Of(sim.World.Find<Fitted>().Get(player), ship).Where(p => p.Module == "prism").Select(p => p.Mark + "@" + p.Cell));
            Assert.That((Plates("mili"), Plates("mids")), Is.EqualTo(("3@0", "3@2")));
            Assert.That(sim.World.Stats.Get(player).Prism, Is.EqualTo(.2f).Within(1e-5));
            sim.Send(new Command(FitFeature.PlaceOf("prism", 3), player, new Vec2(1, 1)));   // turned on the cells 1 2 5, all free
            sim.Step(2);
            Assert.That((sim.World.Find<Fitted>().Get(player).Message, Plates("mili")), Is.EqualTo(("A ship carries only one Prism Plate.", "3@0")));
            var again = Save.Read(Save.Write(GameSave.Capture(sim, player, null, 0), rules), rules);
            Assert.That(again.Setups.Sum(s => s.Fitting.Count(p => p.Module == "prism")), Is.EqualTo(2), "one for each ship");
            again.Flying = "mids";
            sim = NewGame.Create(1, Data, out player, again, 0);
            sim.Step(3);
            Assert.That((Plates("mids"), sim.World.Stats.Get(player).Prism), Is.EqualTo(("3@2", .2f)));
        }

        [Test]
        public void SplinterStationSellsThemForLodePartsAndTeethToWhoSpeaksKrett()
        {
            var at = StarSystem.Find(Data, "trikk").Stations[0].At;
            var save = new SaveData { System = "trikk", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Lode = 1000000 };
            save.Lab.Done.Add("krett"); save.Lab.Parts = 4;
            save.Missions = new MissionsSave { Done = { "three-four" } };   // it gives the Shard Laser's technology
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            string Buy(string id) { sim.Send(new Command(TradeFeature.BuyOf(id, 3), player)); sim.Step(2); return sim.World.Find<Purse>().Get(player).Message; }
            Assert.That(Buy("shard"), Is.EqualTo("Missing 20 Krett Teeth."));
            sim.World.Find<Salvage>().Get(player).Items.Add("teeth", 50);
            Assert.That((Buy("shard"), Buy("prism")), Is.EqualTo(((string)null, (string)null)));
            Assert.That(sim.World.Find<Salvage>().Get(player).Items.Of("teeth"), Is.Zero);
            Assert.That((Locker.Of(sim.World, player).Items.Count("shard", 3), Locker.Of(sim.World, player).Items.Count("prism", 3)), Is.EqualTo((1, 1)));
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.EqualTo(1000000 - 90000 - 250000));
        }
    }
}
