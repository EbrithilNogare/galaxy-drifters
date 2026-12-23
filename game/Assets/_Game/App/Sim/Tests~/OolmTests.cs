using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Cloak.Sim;
using GD.Features.Combat.Sim;
using GD.Features.SystemRules.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Oolm (docs/design/04-combat-death.md → Damage): gel that grows back in a fight, and ships that nobody sees in the dark until they fire.</summary>
    public class OolmTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        /// <summary>A ship and one Oolm <paramref name="away"/> cells from it, in a system with that rule.</summary>
        static Simulation World(string rule, float away, out int ship, out int foe, string kind = "oolm_warship")
        {
            var sim = new Simulation(1, SystemRulesFeature.Systems(Data, rule).Concat(CloakFeature.Systems(Data)).Concat(Combat.Systems(Data)).ToArray());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = "maxt" });
            sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Hostile = true, Radius = 100000f });
            foe = sim.World.Create();
            sim.World.Bodies.Set(foe, Body.At(new Vec2(away, 0f)));
            sim.World.Npcs.Set(foe, new Npc { Class = Kind(kind).ClassId, Foe = kind });
            sim.Step(2);
            return sim;
        }

        static Foe Kind(string id) => Data.Get(Foe.Topic()).Single(f => f.Id == id);
        static ref Fighter Fighting(Simulation sim, int id) => ref sim.World.Find<Fighter>().Get(id);

        [Test]
        public void GelTakesTheHitsFirstAndGrowsBackWhileTheFightGoesOn()
        {
            var sim = World("", 5000f, out _, out var foe);
            var gel = Kind("oolm_warship").Gel;
            Assert.That((Fighting(sim, foe).Shield, Fighting(sim, foe).ShieldMax), Is.EqualTo((gel, gel)));
            Fighting(sim, foe).Shield = 0f; Fighting(sim, foe).ShieldDown = 1000;
            for (var i = 0; i < 5 * Simulation.TickRate; i++) { Fighting(sim, foe).Quiet = 0; sim.Step(); }   // hit in every tick
            Assert.That(Fighting(sim, foe).Shield, Is.EqualTo(gel / 5f).Within(gel * 0.01f), "a fifth in five seconds, never paused");
            sim.Step(30 * Simulation.TickRate);
            Assert.That(Fighting(sim, foe).Shield, Is.EqualTo(gel), "never more than whole");
        }

        [Test]
        public void RadiationLeavesGelAlone() =>
            Assert.That(Fighting(World("radiation", 5000f, out _, out var foe), foe).Shield, Is.EqualTo(Kind("oolm_warship").Gel));

        [TestCase("", false)]
        [TestCase("dark", true)]
        public void InTheDarkNobodySeesItAndItCannotBeAimedAt(string rule, bool hidden)
        {
            var sim = World(rule, 5000f, out var ship, out var foe);
            Assert.That(Cloaked.Is(sim.World, foe), Is.EqualTo(hidden));
            sim.Send(new Command(Combat.Fire, foe));
            sim.Step(600);
            Assert.That(Fighting(sim, ship).Target, Is.EqualTo(hidden ? 0 : foe));
            Assert.That(Cloaked.Is(sim.World, foe), Is.EqualTo(hidden), "the player's cloak feature does not end it");
        }

        [Test]
        public void ItsFirstShotGivesItAwayAndAfterAQuietWhileItIsGoneAgain()
        {
            var sim = World("dark", 20f, out var ship, out var foe);
            var ticks = 0;
            while (!Fighting(sim, foe).Beaming && ticks++ < 1200) { Assert.That(Cloaked.Is(sim.World, foe), Is.True, "hidden until it fires"); sim.Step(); }
            Assert.That(Fighting(sim, foe).Beaming, Is.True, "it attacks from hiding");
            Assert.That(Cloaked.Is(sim.World, foe), Is.False);
            sim.Send(new Command(Combat.Fire, foe));
            sim.Step(2);
            Assert.That(Fighting(sim, ship).Target, Is.EqualTo(foe), "now it can be fought");
            sim.World.Bodies.Get(foe) = Body.At(new Vec2(9000f, 0f));   // it got away
            sim.Step(3 * Simulation.TickRate);
            Assert.That(Cloaked.Is(sim.World, foe), Is.False, "seen for a few seconds more");
            sim.Step(3 * Simulation.TickRate);
            Assert.That(Cloaked.Is(sim.World, foe), Is.True);
            Assert.That(Fighting(sim, ship).Target, Is.EqualTo(0), "the guns lose it");
        }

        [Test]
        public void AShipHasOneCoverOnly()
        {
            foreach (var f in Data.Get(Foe.Topic())) Assert.That(new[] { f.Shield, f.Silk, f.Gel }.Count(v => v > 0f), Is.LessThanOrEqualTo(1), f.Id);
        }
    }
}
