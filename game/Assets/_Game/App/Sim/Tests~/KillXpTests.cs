using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Levels.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>Kills pay XP (data/xp.json): the player's kill of an enemy pays "enemy", of a boss "boss", once; a kill by another ship pays nothing.</summary>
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
        public void ThePlayersKillOfAnEnemyPaysEightOnce()
        {
            var sim = Game(false, out var player, out var raider, out _);
            var before = Xp(sim, player);
            Kill(sim, player, raider, 0);
            Assert.That(sim.World.Alive(raider), Is.False);
            Assert.That(Xp(sim, player) - before, Is.EqualTo(8));
            sim.Step(60);
            Assert.That(Xp(sim, player) - before, Is.EqualTo(8), "not paid twice");
        }

        [Test]
        public void ThePlayersKillOfABossPaysFifty()
        {
            var sim = Game(true, out var player, out var raider, out _);
            var before = Xp(sim, player);
            Kill(sim, player, raider, 0);
            Assert.That(sim.World.Alive(raider), Is.False);
            Assert.That(Xp(sim, player) - before, Is.EqualTo(50));
        }

        [Test]
        public void AKillByAnotherShipPaysNothing()
        {
            var sim = Game(false, out var player, out var raider, out var other);
            var before = Xp(sim, player);
            sim.World.Bodies.Get(player) = Body.At(new Vec2(1e5f, 1e5f));
            Kill(sim, raider, other, 0);
            Assert.That(sim.World.Alive(other), Is.False, "the other raider died");
            Assert.That(Xp(sim, player), Is.EqualTo(before));
        }
    }
}
