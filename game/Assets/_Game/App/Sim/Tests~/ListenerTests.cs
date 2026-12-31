using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Listener, the boss of the Umbra in Uloh (docs/design/04-combat-death.md → Species bosses): he stops, listens and shouts at whoever is loud; who is quiet has him helpless for a moment. And his strength against the ships of his hour (level 3 modules), flown by <see cref="LairPilot"/>.</summary>
    public class ListenerTests
    {
        const int Seeds = 3;
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "listener");
        static LairKit Kit(string ship, int generators, int shields) => new LairKit { Ship = ship, Mark = 3, Inner = new[] { ("generator", generators), ("shield", shields) } };
        Simulation sim;
        int player;

        void Game()
        {
            sim = Kit("max", 3, 9).Game(Data, 1, Plan.At + new Vec2(24f, 0f), out player, "uloh");
            sim.Step(5);
        }

        ref Lair Nest()
        {
            var lairs = sim.World.Find<Lair>();
            for (int id = 1; id < sim.World.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "listener") return ref lairs.Get(id);
            throw new System.Exception("no lair");
        }

        /// <summary>Holds the ship beside him, at that share of its top speed, until he has shouted; how much the shout took, and whether he ever fired while he listened.</summary>
        (float hurt, bool fired, bool lost) Shouted(float throttle, bool guns = false)
        {
            Game();
            var fired = false;
            for (var i = 0; i < 40 * Simulation.TickRate; i++)
            {
                var listening = Nest().Listening > 0;
                var speed = listening ? throttle : 1f;   // loud until he listens: a ship that only drifts he would never notice
                var top = Ships.Cells(sim.World.Stats.Get(player).Speed);
                sim.World.Bodies.Get(player) = new Body { Pos = sim.World.Bodies.Get(Nest().Boss).Pos + new Vec2(20f, 0f), Vel = new Vec2(0f, top * speed) };
                ref var f = ref sim.World.Find<Fighter>().Get(player);
                f.Hp = f.HpMax; f.Shield = f.ShieldMax; f.Firing = guns; f.Target = guns ? Nest().Boss : 0;
                sim.Step();
                if (listening && Nest().Listening > 0) fired |= sim.World.Find<Fighter>().Get(Nest().Boss).Beaming;
                foreach (var e in sim.Events.Items)
                    if (e.Type == LairsFeature.Shouted)
                    {
                        ref var after = ref sim.World.Find<Fighter>().Get(player);
                        return (after.HpMax + after.ShieldMax - after.Hp - after.Shield, fired, Nest().Lost > 0);
                    }
            }
            throw new AssertionException("he never shouted");
        }

        [Test]
        public void WhoDriftsIsNotHeardAndHasHimHelpless()
        {
            var (hurt, fired, lost) = Shouted(0f);
            Assert.That((hurt, fired, lost), Is.EqualTo((0f, false, true)));
        }

        [Test]
        public void TheLouderTheShipTheHarderTheShout()
        {
            var half = Shouted(.5f);
            var full = Shouted(1f);
            Assert.That((half.lost, full.lost, full.fired), Is.EqualTo((false, false, false)));
            Assert.That(half.hurt, Is.GreaterThan(0f).And.LessThan(full.hurt));
            Assert.That(Shouted(0f, guns: true).hurt, Is.EqualTo(full.hurt).Within(full.hurt * .02f), "guns are as loud as full speed");
        }

        [Test]
        public void HisDeathDoesTheMissionAndNobodyElsesDoes()
        {
            Game();
            ref var o = ref sim.World.Find<Orders>().Get(player);
            o.MainDone.Clear();
            var before = Data.Get(MainMission.Topic()).TakeWhile(m => m.Id != "the-listener").ToArray();
            o.MainDone.AddRange(before.Where(m => !m.Side).Select(m => m.Id));
            o.SideDone.AddRange(before.Where(m => m.Side).Select(m => m.Id));
            o.Track = MissionsFeature.Main;
            var other = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "umbra_scout");
            Kill(other);
            Assert.That(MissionsFeature.Done(sim.World.Find<Orders>().Get(player), "the-listener"), Is.False);
            Kill(Nest().Boss);
            Assert.That(sim.World.Find<Orders>().Get(player).SideDone, Does.Contain("the-listener"));
        }

        void Kill(int id)
        {
            for (var i = 0; i < 5 * Simulation.TickRate && sim.World.Alive(id); i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(id).Pos + new Vec2(18f, 0f));
                ref var me = ref sim.World.Find<Fighter>().Get(player);
                me.Hp = me.HpMax; me.Target = id; me.Firing = true;
                sim.World.Find<Fighter>().Get(id).Hp = 1f;
                sim.Step();
            }
            Assert.That(sim.World.Alive(id), Is.False);
            sim.Step(2);
        }

        static (int wins, float seconds) Play(LairKit kit, bool rest, bool hushes)
        {
            var all = Enumerable.Range(1, Seeds).Select(s => new LairPilot { Rest = rest, Hushes = hushes }.Fight(Data, kit, "listener", (ulong)s, 600f)).ToArray();
            TestContext.Out.WriteLine($"LIS {kit} rest={rest} hushes={hushes}: {all.Count(a => a.Won)}/{Seeds}, " + string.Join(" ", all.Select(a => $"{(a.Won ? "won" : "lost")} {a.Seconds:0}s left {a.Left:0.00} passes {a.Passes}")));
            return (all.Count(a => a.Won), all.Average(a => a.Seconds));
        }

        [Test]
        public void WhoGoesQuietBeatsHimAndWhoFightsOnDoesNot()
        {
            Assert.That(Play(Kit("max", 3, 9), true, true).wins, Is.EqualTo(Seeds));
            Assert.That(Play(Kit("max", 3, 9), true, false).wins, Is.Zero);
            Play(Kit("max", 2, 6), true, true);
            Assert.That(Play(Kit("bigs", 1, 3), true, true).wins, Is.Zero);
        }
    }
}
