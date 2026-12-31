using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.Features.Missions.Tests
{
    /// <summary>The Hunt contracts (data/contracts.json "hunt"; docs/design/08-progress.md → Contracts): enemies of one kind in a system the pilot has reached, offered after the collect and Deliver jobs; only the player's own kills count,
    /// and with all of them down the contract is handed in at Earth Station, which pays kills x hit points x rate. The real kills and the data against the systems: App/Sim/Tests~/HuntKillTests.</summary>
    public class HuntContractTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly ContractTuning Tuning = ContractTuning.Of(Data);
        static readonly HuntTuning Hunt = Tuning.Hunt;

        /// <summary>A game in <paramref name="system"/> (a new pilot unless <paramref name="save"/>), over its first dock when <paramref name="docked"/>.</summary>
        static Simulation Game(string system, out int player, SaveData save = null, bool docked = false, DataSet data = null)
        {
            save = save ?? new SaveData();
            save.System = system; save.Home = system;
            var sim = NewGame.Create(1, data ?? Data, out player, save, 0);
            sim.Step(3);
            if (docked) Dock(sim, player);
            return sim;
        }

        static void Dock(Simulation sim, int player)
        {
            for (int id = 1; id < sim.World.NextId; id++)
                if (sim.World.Docks.Has(id) && sim.World.Bodies.Has(id)) { sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(id).Pos); return; }
            Assert.Fail("no dock");
        }

        static ref Orders Orders(Simulation sim, int player) => ref sim.World.Find<Orders>().Get(player);
        static int Lode(Simulation sim, int player) => sim.World.Find<Wallet>().Get(player).Lode;

        static List<Event> Do(Simulation sim, int player, string type)
        {
            var seen = new List<Event>();
            sim.Send(new Command(type, player));
            for (int i = 0; i < 3; i++)
            {
                sim.Step();
                for (int k = 0; k < sim.Events.Count; k++) seen.Add(sim.Events.Items[k]);
            }
            return seen;
        }

        static void Take(Simulation sim, int player, string foe, string system, int n = 3, int done = 0, int pay = 600)
        {
            ref var o = ref Orders(sim, player);
            o.Active.Add(new Job { Foe = foe, FoeSystem = system, N = n, Done = done, Pay = pay });
            o.Version++;
        }

        /// <summary>Says first in the tick that the player's ship destroyed one enemy of each id (the fight's event).</summary>
        sealed class Kills : ISystem
        {
            public readonly List<(int ship, string foe)> Next = new List<(int, string)>();
            public void Tick(Simulation sim)
            {
                foreach (var (ship, foe) in Next) sim.Emit(new Event(MissionsFeature.Killed + foe, ship, 99));
                Next.Clear();
            }
        }

        static Simulation Made(string system, out int player, out Kills kills)
        {
            kills = new Kills();
            var sim = new Simulation(1, new ISystem[] { kills }.Concat(FeatureList.Systems(Data, true, system)).ToArray());
            player = NewGame.Start(sim, Data, new SaveData { System = system, Home = system }, 0);
            sim.Step(3);
            return sim;
        }

        static void Kill(Simulation sim, Kills kills, int ship, string foe, int times = 1)
        {
            for (int i = 0; i < times; i++) kills.Next.Add((ship, foe));
            sim.Step();
        }

        // ---- the offer

        static SaveData Reached(params string[] missions) => new SaveData { Missions = new MissionsSave { Done = missions.ToList() } };

        [Test]
        public void NoHuntIsOfferedBeforeThePilotHasReachedASystemWithPrey()
        {
            var sim = Game("sol", out var p);
            Assert.That(Orders(sim, p).Offers.Count(j => j.Hunts), Is.Zero, "Sol has too few");
        }

        [Test]
        public void OneHuntIsOfferedAfterTheOtherJobsOnlyForReachedSystemsAndPaysTheWayAndEachEnemy()
        {
            var sim = Game("sol", out var p, Reached("night-shift", "past-mars", "copper"));   // Copper led to the Narrows
            var seen = new HashSet<(string, int)>();
            for (int refresh = 0; refresh < 30; refresh++)
            {
                var offers = Orders(sim, p).Offers;
                Assert.That(offers.Count(j => j.Hunts), Is.EqualTo(Hunt.Offers));
                var j = offers[offers.Count - 1];
                Assert.That(j.Hunts, Is.True, "after the collect and Deliver offers");
                Assert.That((j.Foe, j.FoeSystem, j.Resource, j.To, j.Done), Is.EqualTo(("kiter", "narrows", (string)null, (string)null, 0)));
                Assert.That(Hunt.Counts, Does.Contain(j.N));
                Assert.That(j.Pay, Is.EqualTo(1700 + j.N * 500), "the way to the Narrows and back, and each kiter");
                Assert.That(MissionsFeature.JobName(Data, j), Is.EqualTo("Destroy " + j.N + " Wakeful kiters"));
                var line = MissionsFeature.Line(Data, Tuning, j);
                Assert.That(line, Does.Contain("Wakeful kiters").And.Contain("The Narrows").And.Not.Contain("{"));
                seen.Add((j.Foe, j.N));
                sim.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
            }
            Assert.That(seen.Count, Is.EqualTo(Hunt.Counts.Length), "every count comes up");
        }

        [Test]
        public void TheSystemTheShipIsInCountsAsReachedAndAFartherOnePaysMore()
        {
            var sim = Game("leaving", out var p);
            var j = Orders(sim, p).Offers.Single(x => x.Hunts);
            Assert.That((j.Foe, j.FoeSystem), Is.EqualTo(("oolm_scout", "leaving")));
            Assert.That(j.Pay, Is.EqualTo(45000 + j.N * 2100));
        }

        /// <summary>A load or a jump makes the Sim anew and its first table at the same tick: without the pilot's own numbers in the seed it was the same job every time.</summary>
        [Test]
        public void TheFirstHuntAfterALoadChangesWithTheContractsDoneAndTakenAndAReloadBringsNoOther()
        {
            string First(int done, int taken)
            {
                var save = Reached("night-shift", "past-mars", "copper");
                save.Missions.ContractsDone = done;
                for (int i = 0; i < taken; i++) save.Missions.Contracts.Add(new SavedJob("iron", 150, 0, 180, 0));
                var sim = Game("sol", out var p, save);
                var j = Orders(sim, p).Offers.Single(x => x.Hunts);
                return j.Foe + " " + j.FoeSystem + " " + j.N;
            }
            string Others(int done)
            {
                var save = Reached("night-shift", "past-mars", "copper");
                save.Missions.ContractsDone = done;
                var sim = Game("sol", out var p, save);
                return string.Join(",", Orders(sim, p).Offers.Where(x => !x.Hunts).Select(x => x.Resource + x.N + x.To));
            }
            Assert.That(Enumerable.Range(0, 8).Select(Others).Distinct().Count(), Is.GreaterThan(5), "the Collect and Deliver offers change too");
            Assert.That(Enumerable.Range(0, 12).Select(n => First(n, 0)).Distinct().Count(), Is.EqualTo(Hunt.Counts.Length), "every size comes up from one contract to the next");
            Assert.That(Enumerable.Range(0, 12).Any(n => First(n, 0) != First(n, 1)), Is.True, "taking one changes the next");
            Assert.That(First(5, 0), Is.EqualTo(First(5, 0)), "a reload cannot choose");
        }

        [Test]
        public void ThePaySkillRaisesAHuntsPay()
        {
            var sim = Game("trikk", out var p);
            var percent = new int[Perks.Ids().Length];
            percent[(int)Perk.Pay] = 10;
            sim.World.Perks.Set(p, new Perks { Percent = percent });
            Orders(sim, p).OffersAt = 0;
            sim.Step();
            var j = Orders(sim, p).Offers.Single(x => x.Hunts);
            Assert.That(j.Pay, Is.EqualTo(Perks.Whole(sim.World, p, Perk.Pay, 16200 + j.N * 900)).And.GreaterThan(16200 + j.N * 900));
        }

        [Test]
        public void TheCollectAndDeliverOffersAreTheSameWithOrWithoutTheHuntOnes()
        {
            var plain = new Dictionary<string, string>(AppSimTests.RepoFiles());
            var text = plain["contracts"];
            var cut = text.IndexOf(",\n    \"hunt\"");
            if (cut < 0) cut = text.IndexOf(",\r\n    \"hunt\"");
            Assert.That(cut, Is.GreaterThan(0));
            plain["contracts"] = text.Substring(0, cut) + " }\n]\n";
            var without = DataSet.Load(plain, FeatureList.Topics());
            SaveData Far() => Reached("night-shift", "past-mars", "copper", "impossible-star", "sieve");
            var a = Game("sol", out var pa, Far(), data: without);
            var b = Game("sol", out var pb, Far());
            for (int refresh = 0; refresh < 4; refresh++)
            {
                var other = Orders(b, pb).Offers.Where(j => !j.Hunts).Select(j => (j.Resource, j.N, j.Pay, j.Line, j.To)).ToArray();
                Assert.That(Orders(b, pb).Offers.Count(j => j.Hunts), Is.EqualTo(1));
                Assert.That(other, Is.EqualTo(Orders(a, pa).Offers.Select(j => (j.Resource, j.N, j.Pay, j.Line, j.To))));
                a.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
                b.Step(Simulation.Ticks(Tuning.RefreshMinutes * 60f) + 1);
            }
        }

        // ---- counting

        [Test]
        public void OnlyThatEnemyInThatSystemCountsOnceForTheFirstOpenJobItFitsAndNeverPastTheNumber()
        {
            var sim = Made("trikk", out var p, out var kills);
            Take(sim, p, "krett_scout", "trikk", 3);
            Take(sim, p, "krett_scout", "trikk", 5);
            Take(sim, p, "krett_scout", "kett", 3);
            int Done(int i) => Orders(sim, p).Active[i].Done;

            Kill(sim, kills, p, "krett_warship");
            Kill(sim, kills, p, "krett_scoutx");
            Kill(sim, kills, p + 1000, "krett_scout");
            Assert.That((Done(0), Done(1), Done(2)), Is.EqualTo((0, 0, 0)), "another enemy, nobody's ship");
            Kill(sim, kills, p, "krett_scout", 2);
            Assert.That((Done(0), Done(1), Done(2)), Is.EqualTo((2, 0, 0)), "one kill, one job: the first that is open; not the one of another system");
            Kill(sim, kills, p, "krett_scout", 4);
            Assert.That((Done(0), Done(1), Done(2)), Is.EqualTo((3, 3, 0)), "the first is full, the rest goes to the next");
            Kill(sim, kills, p, "krett_scout", 4);
            Assert.That((Done(0), Done(1), Done(2)), Is.EqualTo((3, 5, 0)));
            Assert.That(Orders(sim, p).Active.Count, Is.EqualTo(3), "all down: they wait for the hand-in");
        }

        [Test]
        public void AKillBeforeTheJobWasTakenNeverCountsNotEvenOfTheSameTick()
        {
            var sim = Made("trikk", out var p, out var kills);
            Kill(sim, kills, p, "krett_scout", 2);
            var offer = Orders(sim, p).Offers.FindIndex(j => j.Hunts);
            sim.Send(new Command(MissionsFeature.AcceptOf(offer), p));
            Kill(sim, kills, p, "krett_scout", 2);
            Assert.That((Orders(sim, p).Active.Single().Foe, Orders(sim, p).Active.Single().Done), Is.EqualTo(("krett_scout", 0)));
            Kill(sim, kills, p, "krett_scout");
            Assert.That(Orders(sim, p).Active.Single().Done, Is.EqualTo(1));
        }

        // ---- the hand-in

        [Test]
        public void TheContractIsHandedInAtEarthStationWithAllOfThemDownAndThenPays()
        {
            var sim = Game("sol", out var p, docked: true);
            Take(sim, p, "krett_scout", "trikk", 3, 1, 600);
            var lode = Lode(sim, p);
            var xp = GameSave.Capture(sim, p, null, 0).Xp;
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Message, Lode(sim, p)), Is.EqualTo(("Destroy 2 more Krett scouts in Trikk first.", lode)));

            ref var o = ref Orders(sim, p);
            var job = o.Active[0]; job.Done = 3; o.Active[0] = job;
            sim.World.Bodies.Get(p) = Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(500, 0));
            Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That(Orders(sim, p).Message, Is.EqualTo("Hand it in at Earth Station."));

            Dock(sim, p);
            var seen = Do(sim, p, MissionsFeature.GiveOf("c0"));
            Assert.That((Orders(sim, p).Active.Count, Orders(sim, p).ContractsDone, Orders(sim, p).Message), Is.EqualTo((0, 1, (string)null)));
            Assert.That(Lode(sim, p), Is.EqualTo(lode + 600));
            Assert.That(seen.Exists(e => e.Type == MissionsFeature.ContractDone && e.Entity == p && e.Other == 600), Is.True);
            Assert.That(GameSave.Capture(sim, p, null, 0).Xp, Is.EqualTo(xp + Tuning.Xp));
        }

        [Test]
        public void DroppingLosesTheCountOnly()
        {
            var sim = Game("sol", out var p);
            Take(sim, p, "krett_scout", "trikk", 3, 2);
            var lode = Lode(sim, p);
            Do(sim, p, MissionsFeature.DropOf(0));
            Assert.That((Orders(sim, p).Active.Count, Lode(sim, p)), Is.EqualTo((0, lode)));
        }

        [Test]
        public void TheMapFlagLeadsToTheEnemiesFirstThenHome()
        {
            var o = new Orders { MainDone = new List<string>(), Active = new List<Job>(), Offers = new List<Job>() };
            o.Active.Add(new Job { Foe = "krett_scout", FoeSystem = "trikk", N = 3, Done = 1 });
            o.Active.Add(new Job { Foe = "krett_scout", FoeSystem = "trikk", N = 3, Done = 3 });
            var flags = new List<OrderFlag>();
            var ship = new Bearings("sol", "trikk", _ => 0);
            OrderFlags.Of(Data, o, ship, flags);
            var c = flags.Where(f => f.Order.StartsWith("c", System.StringComparison.Ordinal)).ToList();
            Assert.That(c.Select(f => (f.System, f.Kind)), Is.EqualTo(new[] { ("trikk", FlagKinds.Hunt), ("sol", FlagKinds.Hunt) }));
            Assert.That(PickedUp.Of(null, o, "c0", _ => 9), Is.Zero, "nothing is picked up for a hunt");

            var chart = TableChart.Read(AppSimTests.RepoFiles());
            TableStops.Of(Data, chart, o, "c0", ship, out var next, out var final);
            Assert.That((next.Kind, next.System, next.Name, next.Words), Is.EqualTo((TableKind.Foe, "trikk", "Krett scouts", "Destroy 2")));
            Assert.That((final.Kind, final.System, final.Name), Is.EqualTo((TableKind.Station, "sol", "Earth Station")));
            TableStops.Of(Data, chart, o, "c1", ship, out next, out final);
            Assert.That((next.Kind, next.Name, next.Words), Is.EqualTo((TableKind.Station, "Earth Station", "Report")));
            Assert.That(TablePlan.Sign(Data, chart, o, "c0", "sol").Model, Is.EqualTo("krett_scout"), "its picture is the enemy");
            var scene = TablePlan.Build(Data, chart, o, "c0", "sol", "sol", null, _ => 0);
            Assert.That((scene.System, scene.Things[scene.Next].Kind, scene.Things[scene.Next].Model), Is.EqualTo(("trikk", TableKind.Foe, "krett_scout")));
        }

        [Test]
        public void EveryPreyHasAModelOnTheHoloTable()
        {
            var chart = TableChart.Read(AppSimTests.RepoFiles());
            foreach (var prey in Hunt.Prey)
                foreach (var p in prey.Foes)
                    Assert.That(TableChart.Find(chart, prey.System).FoeOf(p.Foe)?.Model, Is.Not.Null, prey.System + " " + p.Foe);
        }
    }
}
