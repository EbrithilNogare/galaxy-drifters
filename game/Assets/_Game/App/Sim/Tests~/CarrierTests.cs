using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>The Oolm carrier (docs/design/04-combat-death.md → The carrier): while it lives, the killed ones of its group come out of it again, so it is the one to shoot first. They pay nothing.</summary>
    public class CarrierTests
    {
        const string Where = "lohun";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem System_ => StarSystem.Find(Data, Where);
        static CastMember Carrier => System_.Cast.First(c => c.Buds > 0f);

        /// <summary>A Max of hour 121 in Lohun beside the first group with a carrier; <paramref name="group"/>: its ships, the carrier first.</summary>
        static Simulation Group(out int player, out int[] group)
        {
            var home = System_.Homes.Single(h => h.Id == Carrier.HomeId);
            var kit = HuntPilot.Everyday(HuntPilot.Path.Single(p => p.System == Where).Kit);
            var sim = kit.Game(Data, 1, home.At + new Vec2(-30f, 0f), out player, Where);
            sim.Step(5);
            group = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - home.At).Length < home.Radius + 15f)
                .OrderByDescending(id => sim.World.Npcs.Get(id).FoeId == "oolm_carrier").ThenByDescending(id => sim.World.Npcs.Get(id).FoeId == "oolm_warship").ToArray();
            Assert.That(sim.World.Npcs.Get(group[0]).FoeId, Is.EqualTo("oolm_carrier"));
            Assert.That(group.Length, Is.EqualTo(System_.Cast.Count(c => c.HomeId == home.Id)));
            return sim;
        }

        /// <summary>Kills it at once by the player's hand: what is left of it is shot away.</summary>
        static void Kill(Simulation sim, int player, int id, List<Event> seen = null)
        {
            var fighters = sim.World.Find<Fighter>();
            for (int i = 0; i < 300 && sim.World.Alive(id); i++)
            {
                fighters.Get(id).Hp = Math.Min(fighters.Get(id).Hp, 1f); fighters.Get(id).Shield = 0f;
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(id).Pos + new Vec2(-12f, 0f));
                if (!(fighters.Get(player).Target == id && fighters.Get(player).Firing)) sim.Send(new Command(CombatApi.Fire, id));
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                if (seen != null) seen.AddRange(sim.Events.Items.ToArray());
            }
            Assert.That(sim.World.Alive(id), Is.False);
        }

        static int Am(Simulation sim, int player) => sim.World.Find<Antimatter>() is { } store && store.Has(player) ? store.Get(player).Amount : 0;

        static int Wrecks(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).Count(id => sim.World.Find<Wreck>().Has(id));

        /// <summary>Steps with the ship whole; the ones that came out, with the tick.</summary>
        static List<(int Id, int From, int Tick)> Wait(Simulation sim, int player, float seconds)
        {
            var came = new List<(int, int, int)>();
            for (int i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Budded) came.Add((e.Entity, e.Other, sim.Tick));
            }
            return came;
        }

        [Test]
        public void TheKilledOnesComeOutOfItAgainOneAfterTheOtherAndPayNothing()
        {
            var sim = Group(out var player, out var group);
            Kill(sim, player, group[group.Length - 1]);
            Kill(sim, player, group[group.Length - 2]);
            Assert.That(Wrecks(sim), Is.EqualTo(2), "the first ones pay as ever");
            var came = Wait(sim, player, Carrier.Buds * 2f + 2f);
            Assert.That(came, Has.Count.EqualTo(2));
            Assert.That(came.All(c => c.From == group[0]));
            Assert.That((came[1].Tick - came[0].Tick) / (float)Simulation.TickRate, Is.EqualTo(Carrier.Buds).Within(1.5f), "never two at once");
            var seen = new List<Event>();
            var antimatter = Am(sim, player);
            Kill(sim, player, came[0].Id, seen);
            Assert.That(seen.Any(e => e.Type == CombatApi.EnemyKilled), Is.False, "no XP, no contract");
            Assert.That(Am(sim, player), Is.EqualTo(antimatter));
            Assert.That(Wrecks(sim), Is.EqualTo(2), "no wreck");
        }

        [Test]
        public void WhenItIsGoneNobodyComesOutAnyMore()
        {
            var sim = Group(out var player, out var group);
            Kill(sim, player, group[group.Length - 1]);
            Kill(sim, player, group[0]);
            Assert.That(Wait(sim, player, 30f), Is.Empty);
        }

        /// <summary>Seconds until the group is dead, shot in that order of kinds.</summary>
        static float Clear(params string[] order)
        {
            var sim = Group(out var player, out var group);
            var fighters = sim.World.Find<Fighter>();
            var home = System_.Homes.Single(h => h.Id == Carrier.HomeId).At;
            for (int tick = 0; tick < 240 * Simulation.TickRate; tick++)
            {
                var me = sim.World.Bodies.Get(player).Pos;
                var left = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && fighters.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - home).Length < 90f).ToArray();
                if (left.Length == 0) return tick / (float)Simulation.TickRate;
                var target = left.OrderBy(id => Array.IndexOf(order, sim.World.Npcs.Get(id).FoeId)).ThenBy(id => (sim.World.Bodies.Get(id).Pos - me).Length).First();
                var to = sim.World.Bodies.Get(target).Pos - me;
                if (tick % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, sim.World.Bodies.Get(target).Pos - to * (20f / Math.Max(to.Length, 0.1f))));
                if (to.Length < 30f && !(fighters.Get(player).Target == target && fighters.Get(player).Firing)) sim.Send(new Command(CombatApi.Fire, target));
                sim.Send(new Command(CombatApi.Heal, player));
                sim.Step();
            }
            return 240f;
        }

        [Test]
        public void WhoShootsTheCarrierFirstIsDoneMuchSooner()
        {
            float first = Clear("oolm_carrier", "oolm_warship", "oolm_scout"), last = Clear("oolm_scout", "oolm_warship", "oolm_carrier");
            TestContext.Out.WriteLine($"CARRIER first {first:0.0} s, last {last:0.0} s");
            Assert.That(first, Is.LessThan(last * 0.85f));
        }

        [Test]
        public void EveryCarrierHasOthersInItsHomeAndAWrongNumberIsRefused()
        {
            foreach (var s in Data.Get(StarSystem.Topic()))
                foreach (var c in s.Cast.Where(c => c.Buds > 0f))
                    Assert.That(s.Cast.Count(o => o.HomeId == c.HomeId && o.Buds <= 0f), Is.GreaterThan(1), s.Id + " " + c.HomeId);
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Replace("\"buds\": 6", "\"buds\": 0.5");
            Assert.That(() => DataSet.Load(files, FeatureList.Topics()), Throws.Exception.Message.Contains("buds"));
        }
    }
}
