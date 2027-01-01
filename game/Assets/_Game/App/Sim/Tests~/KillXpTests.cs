using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Levels.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>Kills pay XP (data/xp.json: an enemy "enemy", a boss "boss", and more for each point it could take) and Antimatter (the foe's own, data/foes.json), once; a kill by another ship pays nothing.</summary>
    public class KillXpTests
    {
        static Simulation Game(bool boss, out int player, out int raider, out int other)
        {
            var files = AppSimTests.RepoFiles();
            if (boss) files["foes"] = files["foes"].Replace("\"name\": \"Wakeful raider\"", "\"boss\": true, \"name\": \"Wakeful raider\"");
            var sim = NewGame.Create(1, GD.Data.DataSet.Load(files, FeatureList.Topics()), out player);
            sim.Step(2);
            raider = other = 0;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Friendly) continue;
                if (sim.World.Npcs.Get(id).Class == "mili" && raider == 0) raider = id; else if (other == 0) other = id;
            }
            Assert.That(raider, Is.Not.EqualTo(0), "the lone raider");
            other = sim.World.Create();   // a second enemy, made by hand; Combat arms it in the next tick
            sim.World.Npcs.Set(other, new Npc { Class = "mili" });
            sim.World.Bodies.Set(other, Body.At(new Vec2(300, 300)));
            sim.Step();
            return sim;
        }

        static int Xp(Simulation sim, int player) => sim.World.Find<Experience>().Get(player).Xp;

        static int Am(Simulation sim, int player) => sim.World.Find<Antimatter>() is { } a && a.Has(player) ? a.Get(player).Amount : 0;

        static int Kill(Simulation sim, int shooter, int target, int pay)
        {
            var fighters = sim.World.Find<Fighter>();
            var near = sim.World.Bodies.Get(target).Pos + new Vec2(2, 0);
            sim.World.Bodies.Get(shooter) = Body.At(near);
            fighters.Get(target).Hp = 1; fighters.Get(target).Shield = 0; fighters.Get(target).ShieldMax = 0;
            fighters.Get(shooter).Dps = 500;
            if (sim.World.Ships.Has(shooter)) { sim.Send(new Command(CombatApi.Focus, target)); sim.Send(new Command(CombatApi.Fire, target)); }
            else { fighters.Get(shooter).Target = target; fighters.Get(shooter).Firing = true; }
            for (int i = 0; i < 20 * Simulation.TickRate && sim.World.Alive(target); i++) sim.Step();
            sim.Step(3);
            return pay;
        }

        [Test]
        public void ThePlayersKillOfAnEnemyPaysByWhatItCouldTakeOnce()
        {
            var sim = Game(false, out var player, out var raider, out _);
            var before = Xp(sim, player);
            Kill(sim, player, raider, 0);
            Assert.That(sim.World.Alive(raider), Is.False);
            Assert.That((Xp(sim, player) - before, Am(sim, player)), Is.EqualTo((10, 1)), "4 and 0.02 for each of its 300 points of hull (the test took its shield)");
            sim.Step(60);
            Assert.That((Xp(sim, player) - before, Am(sim, player)), Is.EqualTo((10, 1)), "not paid twice");
            Assert.That(GameSave.Capture(sim, player, null, 0).Antimatter, Is.EqualTo(1), "the save keeps it");
        }

        [Test]
        public void ThePlayersKillOfABossPaysFiftyAndByWhatItCouldTake()
        {
            var sim = Game(true, out var player, out var raider, out _);
            var before = Xp(sim, player);
            Kill(sim, player, raider, 0);
            Assert.That(sim.World.Alive(raider), Is.False);
            Assert.That(Xp(sim, player) - before, Is.EqualTo(62));
        }

        [Test]
        public void AHunterPaysMoreThanARaiderAndAnHourOfFightsMoreThanAnHourOfMining()
        {
            XpGain enemy = null, ore = null;
            foreach (var g in AppSimTests.RepoData().Get(XpGain.Topic())) { if (g.Id == "enemy") enemy = g; if (g.Id == "ore") ore = g; }
            int Of(float points) => enemy.Of(new Event(CombatApi.EnemyKilled, 1, 2, value: points));
            Assert.That((Of(320), Of(1000), Of(3500)), Is.EqualTo((10, 24, 74)), "raider, hunter, leader");
            Assert.That(100 * Of(320), Is.GreaterThan(2 * 450 * ore.Xp), "100 raiders an hour, as a Mid Speed hunts them (tools/balance.js --jobs), against the 450 rocks it takes");
            Assert.That(130 * Of(1000), Is.GreaterThan(2 * 1200 * ore.Xp), "130 ships of their strength an hour against the 1200 rocks of the fastest miner measured");
        }

        [Test]
        public void AKillByAnotherShipPaysNothing()
        {
            var sim = Game(false, out var player, out var raider, out var other);
            var before = Xp(sim, player);
            sim.World.Bodies.Get(player) = Body.At(new Vec2(1e5f, 1e5f));
            Kill(sim, raider, other, 0);
            Assert.That(sim.World.Alive(other), Is.False, "the other raider died");
            Assert.That((Xp(sim, player), Am(sim, player)), Is.EqualTo((before, 0)));
        }

        [Test]
        public void EnemiesPayUpToTenByTierAScoutADroneAndWhoCannotBeKilledNothingAndALairsBossIsPaidByItsLairOnly()
        {
            var data = AppSimTests.RepoData();
            var bosses = new HashSet<string>();
            foreach (var l in data.Get(LairPlan.Topic()))
            {
                bosses.Add(l.Boss.Foe);
                Assert.That(l.Antimatter, Is.InRange(2, 100), l.Id);
            }
            foreach (var f in data.Get(Foe.Topic()))
                if (f.Id == "drone" || f.Id.EndsWith("_scout", System.StringComparison.Ordinal) || f.Mends > 0f || bosses.Contains(f.Id)) Assert.That(f.Antimatter, Is.Zero, f.Id);
                else Assert.That(f.Antimatter, Is.InRange(1, 10), f.Id);
        }
    }
}
