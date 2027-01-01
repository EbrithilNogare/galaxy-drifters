using System;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The lode in a wreck (docs/design/02-resources.md): by what the ship could take, paid to who loots it and not for the kill.</summary>
    public class WreckLodeTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly CombatTuning Tuning = CombatTuning.Of(Data);

        static int WreckOf(Simulation sim)
        {
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Find<Wreck>().Has(id)) return id;
            return 0;
        }

        [Test]
        public void EveryEnemysWreckHoldsLodeForWhatItCouldTakeAndOnlyLootingPaysIt()
        {
            foreach (var foe in Data.Get(Foe.Topic()).Where(f => f.Mends <= 0f))
            {
                var sim = LanceTests.Game("max", foe.Id, 1, out var player, out var enemy, "laser");
                ref var f = ref sim.World.Find<Fighter>().Get(enemy);
                var could = f.HpMax + f.ShieldMax;
                f.Hp = 1f; f.Shield = 0f;
                sim.World.Bodies.Get(enemy) = Body.At(sim.World.Bodies.Get(player).Pos + new Vec2(8f, 0f));
                for (var i = 0; i < 400 && WreckOf(sim) == 0; i++)
                {
                    sim.Send(new Command(GD.Features.Combat.Sim.Combat.Heal, player));
                    if (sim.World.Alive(enemy)) { ref var e = ref sim.World.Find<Fighter>().Get(enemy); e.Hp = Math.Min(e.Hp, 1f); e.Shield = 0f; }
                    if (sim.World.Alive(enemy) && !sim.World.Find<Fighter>().Get(player).Firing) sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, enemy));   // a second press would stop it
                    sim.Step();
                }
                var wreck = WreckOf(sim);
                Assert.That(wreck, Is.Not.EqualTo(0), foe.Id + " was destroyed");
                var lode = sim.World.Find<Wreck>().Get(wreck).Lode;
                var wanted = foe.Boss ? 0 : foe.Lode >= 0 ? foe.Lode : (int)Math.Round(Tuning.LodeBase + could * Tuning.LodePerPoint);
                Assert.That(lode, Is.EqualTo(wanted), foe.Id);
                if (!foe.Boss) Assert.That(lode, Is.GreaterThan(0), foe.Id);
                var before = sim.World.Find<Wallet>().Get(player);
                sim.Step(30);
                Assert.That(sim.World.Find<Wallet>().Get(player).Lode, Is.EqualTo(before.Lode), foe.Id + ": nothing for the kill alone");
                sim.Send(new Command(Pickups.Take, wreck));
                for (var i = 0; i < 900 && sim.World.Pickups.Has(wreck) && sim.World.Pickups.Get(wreck).Taken == 0; i++) sim.Step();
                sim.Step(5);
                var after = sim.World.Find<Wallet>().Get(player);
                Assert.That(after.Lode - before.Lode, Is.EqualTo(lode), foe.Id + ": looted once");
            }
        }

        [Test]
        public void HarmlessMinersHoldLessThanTheWeakestEnemy()
        {
            var foes = Data.Get(Foe.Topic());
            var tuning = CombatTuning.Of(Data);
            var raider = tuning.LodeBase + (Ships.Find(Data, "mili").Hull + foes.Single(f => f.Id == "mili").Shield) * tuning.LodePerPoint;
            Assert.That((float)foes.Single(f => f.Id == "midt").Lode, Is.GreaterThanOrEqualTo(tuning.LodeBase).And.LessThan(raider), "worth a fight, but a raider is worth more");
            Assert.That(foes.Where(f => f.Id != "midt").All(f => f.Lode < 0), "every other enemy by what it can take");
        }

        [TestCase("-5")]
        [TestCase("200000")]
        public void AWrongLodeIsRefused(string lode)
        {
            var files = AppSimTests.RepoFiles();
            var wrong = System.Text.RegularExpressions.Regex.Replace(files["foes"], "\"lode\": [0-9]+", "\"lode\": " + lode);
            Assert.That(wrong, Is.Not.EqualTo(files["foes"]));
            files["foes"] = wrong;
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.Exception.Message.Contains("lode"));
        }
    }
}
