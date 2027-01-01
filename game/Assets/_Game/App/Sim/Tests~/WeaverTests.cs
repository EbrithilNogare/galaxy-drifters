using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The Wenna weaver (docs/design/04-combat-death.md → Silk): it spins new silk for the others of its pack, so it is the one to shoot first.</summary>
    public class WeaverTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static Foe Weaver => Data.Get(Foe.Topic()).Single(f => f.Id == "wenna_worker");

        /// <summary>A Big Speed of hour 47 and a small Wenna pack that hunts it: a warship, two snipers, a weaver behind them.</summary>
        static Simulation Pack(out int player, out List<int> pack, bool weaver = true)
        {
            var kit = HuntPilot.Everyday(HuntPilot.Path.Single(p => p.System == "wehla").Kit);
            var sim = kit.Game(Data, 1, new Vec2(400f, 250f), out player, "wehla");
            sim.Step(3);
            pack = new List<int>();
            foreach (var (foe, by) in new[] { ("wenna_warship", new Vec2(20f, 0f)), ("wenna_scout", new Vec2(23f, 9f)), ("wenna_scout", new Vec2(23f, -9f)), ("wenna_worker", new Vec2(38f, 2f)) })
            {
                if (foe == "wenna_worker" && !weaver) continue;
                var f = Data.Get(Foe.Topic()).Single(x => x.Id == foe);
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(sim.World.Bodies.Get(player).Pos + by));
                sim.World.Npcs.Set(id, new Npc { Class = f.ClassId, Foe = foe });
                pack.Add(id);
            }
            sim.Step(2);
            return sim;
        }

        /// <summary>Seconds until the pack is dead when it is shot in that order, the ship kept whole and always in reach.</summary>
        static float Clear(params int[] order)
        {
            var sim = Pack(out var player, out var pack);
            var fighters = sim.World.Find<Fighter>();
            for (int tick = 0; tick < 300 * Simulation.TickRate; tick++)
            {
                var target = order.Select(i => pack[i]).FirstOrDefault(id => sim.World.Alive(id));
                if (target == 0) return tick / (float)Simulation.TickRate;
                var me = sim.World.Bodies.Get(player).Pos;
                var to = sim.World.Bodies.Get(target).Pos - me;
                if (tick % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(target).Pos - to * (24f / System.Math.Max(to.Length, 0.1f))));
                if (to.Length < 30f && !(fighters.Get(player).Target == target && fighters.Get(player).Firing)) sim.Send(new Command(CombatApi.Fire, target));
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
            }
            return 300f;
        }

        [Test]
        public void WhoShootsTheWeaverFirstIsDoneMuchSooner()
        {
            float first = Clear(3, 0, 1, 2), last = Clear(0, 1, 2, 3);
            TestContext.Out.WriteLine($"WEAVER first {first:0.0} s, last {last:0.0} s");
            Assert.That(first, Is.LessThan(last * 0.85f));
        }

        [Test]
        public void ItSpinsForTheOneWithTheLeastSilkOneAtATimeAndOnlyWhileTheyHunt()
        {
            var sim = Pack(out var player, out var pack);
            var fighters = sim.World.Find<Fighter>();
            fighters.Get(pack[1]).Shield = 0f; fighters.Get(pack[2]).Shield = 60f;
            sim.Step(10);
            Assert.That(fighters.Get(pack[3]).Weaving, Is.Zero, "calm: nothing is spun");
            sim.Send(new Command(CombatApi.Fire, pack[0]));
            for (int i = 0; i < 60 && !fighters.Get(pack[3]).Angry; i++) sim.Step();
            sim.Send(new Command(CombatApi.Fire, pack[0]));   // stops
            fighters.Get(pack[1]).Shield = 0f; fighters.Get(pack[2]).Shield = 60f;
            sim.Step();
            Assert.That(fighters.Get(pack[3]).Weaving, Is.EqualTo(pack[1]), "the torn one first");
            float before = fighters.Get(pack[1]).Shield, other = fighters.Get(pack[2]).Shield;
            sim.Step(Simulation.TickRate);
            Assert.That(fighters.Get(pack[1]).Shield - before, Is.EqualTo(Weaver.Weaves).Within(3f), "its points a second");
            Assert.That(fighters.Get(pack[2]).Shield, Is.EqualTo(other).Within(.1f), "the other one waits");
            sim.World.Bodies.Get(pack[1]) = Body.At(sim.World.Bodies.Get(pack[3]).Pos + new Vec2(Weaver.WeaveReach / Ships.PixelsPerCell + 10f, 0f));
            sim.Step();
            Assert.That(fighters.Get(pack[3]).Weaving, Is.Not.EqualTo(pack[1]), "out of the thread's reach");
        }

        [TestCase("\"weaves\": 60", "\"weaves\": 0")]
        [TestCase("\"weaveReach\": 900", "\"weaveReach\": -1")]
        public void WrongNumbersAreRefused(string from, string to)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["foes"], Does.Contain(from));
            files["foes"] = files["foes"].Replace(from, to);
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.Exception.Message.Contains("weave"));
        }
    }
}
