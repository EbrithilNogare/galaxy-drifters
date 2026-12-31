using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Hunt contracts where they meet Combat and the systems (docs/design/08-progress.md → Contracts): the prey of data/contracts.json against data/foes.json, systems.json and lairs.json, and real kills: the player's own
    /// counts, one another side shoots down does not.</summary>
    public class HuntKillTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly ContractTuning Tuning = ContractTuning.Of(Data);
        static readonly HuntTuning Hunt = Tuning.Hunt;

        // ---- the data

        [Test]
        public void EveryPreyIsAnOrdinaryEnemyThatLivesThereAndTheLargestCountCanBeMet()
        {
            var files = AppSimTests.RepoFiles();
            var systems = Json.Parse(files["systems"]).Items.ToDictionary(s => s["id"].AsString());
            var lairs = new HashSet<string>();   // what a lair makes (its boss, spires and drones); an escort is an ordinary ship of its foe
            foreach (var l in Json.Parse(files["lairs"]).Items)
            {
                lairs.Add(l["boss"]["foe"].AsString());
                if (l.Has("spires")) lairs.Add(l["spires"]["ship"]["foe"].AsString());
                if (l.Has("drones")) lairs.Add(l["drones"]["ship"]["foe"].AsString());
            }
            var foes = Data.Get(Foe.Topic()).ToDictionary(f => f.Id);
            var respawn = Json.Parse(files["pilotflight"]).Items[0]["respawnMinutes"].AsFloat();
            Assert.That(respawn, Is.GreaterThan(0f), "who is killed comes back, so more can be destroyed than live there");
            Assert.That(Hunt.Counts, Is.EqualTo(new[] { 3, 5, 8 }));
            foreach (var prey in Hunt.Prey)
            {
                Assert.That(systems.ContainsKey(prey.System), Is.True, prey.System);
                Assert.That(Tuning.OresOf(prey.System), Is.Not.Null, "the exchange knows a system by its ores entry: its name, zone and whether the pilot reached it");
                Assert.That(prey.Way, Is.GreaterThan(0), prey.System + ": the flight there and back is paid");
                var there = systems[prey.System];
                foreach (var p in prey.Foes)
                {
                    var living = 0;
                    if (there.Has("cast"))
                        foreach (var c in there["cast"].Items)
                            if (c["kind"].AsString() == "crew" && (c.Has("foe") ? c["foe"] : c["class"]).AsString() == p.Foe) living++;
                    if (there.Has("encounters"))
                        foreach (var e in there["encounters"].Items)
                            if ((e.Has("foe") ? e["foe"] : e["class"]).AsString() == p.Foe) living += e["count"].AsInt();
                    var foe = foes[p.Foe];
                    var what = prey.System + " " + p.Foe;
                    Assert.That(living, Is.GreaterThanOrEqualTo(Hunt.Counts.Min()), what + ": the smallest job needs no wait");
                    Assert.That(living * 3, Is.GreaterThanOrEqualTo(Hunt.Counts.Max()), what + ": the largest job is met within three waves");
                    Assert.That((foe.Boss, foe.Mends, p.Foe == "midt", lairs.Contains(p.Foe)), Is.EqualTo((false, 0f, false, false)), what + ": no boss, nobody that cannot die, no human crew, no lair helper");
                    Assert.That(p.Name, Is.EqualTo(foe.Name + "s"), what);
                }
            }
        }

        /// <summary>The first ship of that foe in the system.</summary>
        static int First(Simulation sim, string foe)
        {
            for (int id = 1; id < sim.World.NextId; id++)
                if (sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly && sim.World.Npcs.Get(id).FoeId == foe && sim.World.Find<Fighter>().Has(id)) return id;
            Assert.Fail("no " + foe);
            return 0;
        }

        [Test]
        public void TheShipYouShootDownCountsAndTheOneAnotherSideShootsDownDoesNot()
        {
            var shape = Ships.Find(Data, "mili").Shape;   // a Mili with one laser: the start ship's numbers are written by the fitting every tick
            var save = new SaveData { Flying = "mili", Level = 40, Xp = 220000 };
            save.Ships[0].Id = "mili";
            save.Stock.Add(new Stocked("laser", 3, 1));
            var setup = new ShipSetup { Ship = "mili" };
            setup.Fitting.Add(new Placed("laser", 3, shape.Inner + shape.Engines));
            save.Setups.Add(setup);
            save.System = save.Home = "burn";
            var sim = NewGame.Create(1, Data, out var p, save, 0);
            sim.Step(3);
            ref var o = ref sim.World.Find<Orders>().Get(p);
            o.Active.Add(new Job { Foe = "krett_scout", FoeSystem = "burn", N = 3 });
            var victim = First(sim, "krett_scout");
            var other = First(sim, "wenna_scout");
            // the other side alone: a sniper beside a scout with almost nothing left, the player far away
            var spot = sim.World.Bodies.Get(victim).Pos;
            sim.World.Bodies.Get(p) = Body.At(spot + new Vec2(200, 0));
            sim.World.Bodies.Get(other) = Body.At(spot + new Vec2(4, 0));
            ref var hunter = ref sim.World.Find<Fighter>().Get(other);
            hunter.Angry = true; hunter.Target = victim; hunter.Firing = true;
            sim.World.Npcs.Get(other).Follow = victim;
            sim.World.Find<Fighter>().Get(victim).Hp = 0.001f;
            var fell = false;
            for (int i = 0; i < 120 && !fell; i++) { sim.Step(); fell = !sim.World.Alive(victim); }
            Assert.That((fell, sim.World.Find<Orders>().Get(p).Active[0].Done), Is.EqualTo((true, 0)), "it fell to the other side");

            victim = First(sim, "krett_scout");
            sim.World.Bodies.Get(p) = Body.At(sim.World.Bodies.Get(victim).Pos + new Vec2(6, 0));
            sim.World.Find<Fighter>().Get(victim).Hp = 0.001f;
            sim.Send(new Command(Combat.Fire, victim));
            fell = false;
            for (int i = 0; i < 120 && !fell; i++) { sim.Step(); fell = !sim.World.Alive(victim); }
            Assert.That((fell, sim.World.Find<Orders>().Get(p).Active[0].Done), Is.EqualTo((true, 1)), "yours counts");
        }
    }
}
