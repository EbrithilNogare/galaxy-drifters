using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The lone enemies' spots (LoneEnemiesTests, the second half): the rules of the picker over many seeds, nobody made near the player (a jump, a save on a spot), the fallback for a seed with no room.</summary>
    public partial class LoneEnemiesTests
    {
        static Pilots Picker(DataSet data) => new Pilots(data, StarSystem.Find(data, Narrows));

        [Test]
        public void TheSpotRulesHoldForSixtySeedsAndEverySeedFitsThreeEnemies()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Narrows);
            var t = data.Get(PilotTuning.Topic()).Single();
            var radius = Chart.Radius(data, system);
            var picker = Picker(data);
            var spotsSeen = new HashSet<Vec2>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var spots = picker.LoneSpotsFor(seed, out var missing);
                Assert.That(missing, Is.EqualTo(0), $"seed {seed}: room for all three");
                for (int i = 0; i < spots.Length; i++)
                {
                    var at = spots[i].Value;
                    spotsSeen.Add(at);
                    Assert.That((at - system.Middle).Length, Is.LessThanOrEqualTo(radius - t.LoneHome), $"seed {seed}: inside the circle");
                    Assert.That((at - system.Start).Length, Is.GreaterThanOrEqualTo(t.LoneStart), $"seed {seed}: away from the start");
                    foreach (var st in system.Stations) Assert.That((at - st.At).Length, Is.GreaterThanOrEqualTo(st.Cells / 2f + t.LoneStation), $"seed {seed}: away from the station");
                    for (int j = 0; j < i; j++) Assert.That((at - spots[j].Value).Length, Is.GreaterThanOrEqualTo(t.LoneApart), $"seed {seed}: alone");
                }
            }
            Assert.That(spotsSeen, Has.Count.EqualTo(180), "every seed has spots of its own");
        }

        /// <summary>A point inside the circle at least that far from every spot.</summary>
        static Vec2 FarFrom(StarSystem system, float radius, Vec2[] spots, float far)
        {
            for (float x = -radius; x <= radius; x += 25f)
                for (float y = -radius; y <= radius; y += 25f)
                {
                    var p = system.Middle + new Vec2(x, y);
                    if ((p - system.Middle).Length < radius - 30f && spots.All(s => (p - s).Length > far)) return p;
                }
            throw new System.InvalidOperationException("no far point");
        }

        /// <summary>The player goes where no lone enemy's spot is within near, and the game runs four seconds: the roster brings in the enemies it kept out.</summary>
        static void Away(Simulation sim, DataSet data, int player)
        {
            var system = StarSystem.Find(data, Narrows);
            var near = data.Get(PilotTuning.Topic()).Single().Near;
            sim.World.Bodies.Get(player) = Body.At(FarFrom(system, Chart.Radius(data, system), PilotsOf(sim).LoneSpots(), near + 60f));
            sim.Step(4 * Simulation.TickRate);
        }

        /// <summary>After the first ticks: no lone enemy within near of the player; then the player goes far away and every slot is filled by the roster.</summary>
        static void NobodyNearThenTheyCome(Simulation sim, DataSet data, int player, ulong seed)
        {
            var system = StarSystem.Find(data, Narrows);
            var near = data.Get(PilotTuning.Topic()).Single().Near;
            var roster = sim.World.Find<Roster>();
            var ships = roster.Get(Enumerable.Range(1, sim.World.NextId - 1).Single(roster.Has)).Ship;
            var lone = ships.Skip(system.Cast.Length).ToArray();
            Assert.That(lone, Has.Length.EqualTo(3));
            Assert.That(lone.Count(id => id == 0), Is.GreaterThan(0), "the spot the player stands near is left empty (the test is about that)");
            foreach (var id in lone.Where(id => id != 0))
                Assert.That((sim.World.Bodies.Get(id).Pos - sim.World.Bodies.Get(player).Pos).Length, Is.GreaterThan(near), "no lone enemy is made within near of the player");
            Away(sim, data, player);
            ships = roster.Get(Enumerable.Range(1, sim.World.NextId - 1).Single(roster.Has)).Ship;
            lone = ships.Skip(system.Cast.Length).ToArray();
            Assert.That(lone, Has.None.EqualTo(0), "once the player is far every lone enemy has come");
            foreach (var id in lone) Assert.That(sim.World.Npcs.Get(id).FoeId, Is.AnyOf("kiter", "bigs"));
        }

        [Test]
        public void ALoneEnemyIsNeverMadeNearThePlayerWhoArrivesByARealJumpAtTheRim()
        {
            var data = Repo();
            var narrows = StarSystem.Find(data, Narrows);
            var sol = StarSystem.Find(data, "sol");
            var back = Travel.Gates(data, Narrows).Single(g => g.Target == "sol");
            var arrival = narrows.Middle + GD.Features.Jump.Sim.JumpFeature.Direction(back.Degrees) * (0.9f * Chart.Radius(data, narrows));
            var near = data.Get(PilotTuning.Topic()).Single().Near;
            var picker = Picker(data);
            ulong seed = 0;
            for (ulong s = 1; s < 400 && seed == 0; s++)
                if (picker.LoneSpotsFor(s, out _).Any(p => (p.Value - arrival).Length < near)) seed = s;
            Assert.That(seed, Is.Not.EqualTo(0UL), "a seed with a spot at the arrival exists");

            var sim = NewGame.Create(seed, data, out var player);
            sim.Step(3);
            var way = GD.Features.Jump.Sim.JumpFeature.Of(sim).Gates[0].Degrees;
            sim.World.Bodies.Set(player, Body.At(sol.Middle + GD.Features.Jump.Sim.JumpFeature.Direction(way) * (0.9f * Chart.Radius(data, sol))));
            sim.Send(new Command(GD.Features.Jump.Sim.JumpFeature.DebugGrant, player));
            sim.World.Find<Cells>().Get(player).Count = 2;
            sim.Step(2);
            sim.Send(new Command(GD.Features.Jump.Sim.JumpFeature.Charge, player));
            Event done = default;
            for (int i = 0; i < 400 && done.Type == null; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == GD.Features.Jump.Sim.JumpFeature.Done) done = e;
            }
            Assert.That(done.Type, Is.EqualTo(GD.Features.Jump.Sim.JumpFeature.Done));
            var save = Travel.After(data, sim, player, null, done, 0);
            Assert.That(save.System, Is.EqualTo(Narrows));
            var next = NewGame.Create(seed, data, out var p2, save, 0);
            next.Step(3);
            Assert.That((next.World.Bodies.Get(p2).Pos - arrival).Length, Is.LessThan(1f), "at the arc facing back");
            NobodyNearThenTheyCome(next, data, p2, seed);
        }

        [Test]
        public void ALoneEnemyIsNeverMadeNearAPlayerWhoseSaveStandsOnItsSpot()
        {
            var data = Repo();
            var spot = Picker(data).LoneSpotsFor(1, out _)[0].Value;
            var sim = NewGame.Create(1, data, out var player, new SaveData { System = Narrows, X = spot.X, Y = spot.Y }, 0);
            sim.Step(3);
            Assert.That((sim.World.Bodies.Get(player).Pos - spot).Length, Is.LessThan(1f), "loaded where it was saved");
            NobodyNearThenTheyCome(sim, data, player, 1);
        }

        [Test]
        public void ASeedThatLeavesNoRoomForAnEnemyLeavesItOutAndTheGameRunsOn()
        {
            var files = AppSimTests.RepoFiles();
            var original = files["pilotflight"];
            for (int apart = 500; apart <= 1100; apart += 50)
            {
                files["pilotflight"] = original.Replace("\"loneApart\": 150", $"\"loneApart\": {apart}");
                DataSet data;
                try { data = DataSet.Load(files, FeatureList.Topics()); Picker(data); }
                catch (DataException) { continue; }   // too tight even for the sixteen seeds tried at the start
                var picker = Picker(data);
                for (ulong seed = 17; seed < 3000; seed++)
                {
                    picker.LoneSpotsFor(seed, out var missing);
                    if (missing == 0) continue;
                    var sim = NewGame.Create(seed, data, out _, new SaveData { System = Narrows }, 0);
                    sim.Step(120);   // no exception in a running game
                    var system = StarSystem.Find(data, Narrows);
                    Away(sim, data, 1);
                    var roster = sim.World.Find<Roster>();
                    var lone = roster.Get(Enumerable.Range(1, sim.World.NextId - 1).Single(roster.Has)).Ship.Skip(system.Cast.Length).ToArray();
                    Assert.That(lone.Count(id => id == 0), Is.EqualTo(missing), "the enemies with no room are left out, the others fly");
                    return;
                }
            }
            Assert.Fail("no loneApart made a seed too tight after the first sixteen");
        }
    }
}
