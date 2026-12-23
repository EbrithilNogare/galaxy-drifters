using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Travellers (docs/design/03-universe-zones.md → Travellers): friendly pilots on routes between the station, the jump arcs and the far sectors, so a player on the way to a jump arc meets somebody.</summary>
    public class TravellersTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly string[] Calm = { "sol", "narrows", "fence", "shallows", "greyfield" };

        static Simulation Game(string system, out int player)
        {
            var kit = StartKit.Of(Data);
            var start = StarSystem.Find(Data, system).Start;
            var save = new SaveData { System = system, Flying = kit.Ship, X = start.X, Y = start.Y };
            save.Ships[0].Id = kit.Ship;
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(2);
            return sim;
        }

        static List<int> Travellers(Simulation sim)
        {
            var pilots = sim.World.Find<Pilot>();
            return Enumerable.Range(1, sim.World.NextId - 1).Where(id => pilots.Has(id) && pilots.Get(id).Kind == CastKind.Traveller).ToList();
        }

        [TestCaseSource(nameof(Calm))]
        public void EveryHomeOfARouteToAJumpArcLiesInAnArcOfItsOwn(string id)
        {
            var s = StarSystem.Find(Data, id);
            var place = new Place { Middle = s.Middle, Radius = Chart.Radius(Data, s) };
            var gates = Travel.Gates(Data, id);
            var homes = s.Homes.Where(h => h.Id.StartsWith("arc-")).ToArray();
            Assert.That(homes, Is.Not.Empty);
            var taken = new HashSet<int>();
            foreach (var h in homes)
            {
                var gate = JumpFeature.GateAt(JumpTuning.Of(Data), gates, place, h.At);
                Assert.That(gate, Is.GreaterThanOrEqualTo(0), h.Id + " lies in a jump arc");
                Assert.That(taken.Add(gate), Is.True, h.Id + " has the arc for itself");
                Assert.That(s.Cast.Count(c => c.Kind == CastKind.Traveller && c.HomeId == h.Id && c.Stops.SequenceEqual(new[] { "inner" })), Is.GreaterThanOrEqualTo(2));
            }
        }

        [Test]
        public void TheyStartSpreadAlongTheirRouteAndVisitEveryStopWithoutEverLeavingTheSystem()
        {
            var sim = Game("sol", out _);
            var sol = StarSystem.Find(Data, "sol");
            var ids = Travellers(sim);
            var pilots = sim.World.Find<Pilot>();
            Assert.That(ids, Has.Count.EqualTo(sol.Cast.Count(c => c.Kind == CastKind.Traveller)));
            for (int i = 0; i < ids.Count; i++)
                for (int j = 0; j < i; j++)
                    Assert.That((sim.World.Bodies.Get(ids[i]).Pos - sim.World.Bodies.Get(ids[j]).Pos).Length, Is.GreaterThan(30f), "no two start together");
            var names = ids.Select(id => sim.World.Npcs.Get(id).Name).ToArray();
            Assert.That(names, Is.All.Not.Empty);
            Assert.That(names, Is.Unique);
            var seen = ids.ToDictionary(id => id, _ => new HashSet<string>());
            for (int t = 0; t < 30 * 60 * 28; t++)
            {
                sim.Step();
                if (t % 30 != 0) continue;
                foreach (var id in ids)
                {
                    Assert.That(sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).Friendly, Is.True);
                    if (pilots.Get(id).Wait == 0) continue;
                    var m = sol.Cast[pilots.Get(id).Member];
                    foreach (var stop in m.Stops.Append(m.HomeId)) if (sol.HomeNamed(stop).Holds(sim.World.Bodies.Get(id).Pos)) seen[id].Add(stop);
                }
            }
            foreach (var id in ids) Assert.That(seen[id], Has.Count.EqualTo(sol.Cast[pilots.Get(id).Member].Stops.Length + 1), $"traveller {id} rested at every stop in 28 minutes (the loop takes the slowest about 18)");
        }

        [TestCaseSource(nameof(Calm))]
        public void ThePilotOnTheWayToAJumpArcMeetsATraveller(string system)
        {
            var s = StarSystem.Find(Data, system);
            var way = s.Homes.First(h => h.Id.StartsWith("arc-")).At;
            var sim = Game(system, out var player);
            var met = new HashSet<int>();
            var ids = Travellers(sim);
            for (int t = 0; t < 30 * 60 * 6; t++)
            {
                if (t % 300 == 0) sim.Send(new Command(Commands.MoveTo, player, way));
                sim.Step();
                var me = sim.World.Bodies.Get(player).Pos;
                foreach (var id in ids) if ((sim.World.Bodies.Get(id).Pos - me).Length < 40f) met.Add(id);
            }
            Assert.That(met, Is.Not.Empty, "somebody came within 40 cells, on the screen");
        }

        [Test]
        public void AKilledTravellerSetsOutAgainFromItsHome()
        {
            var sim = Game("sol", out _);
            var sol = StarSystem.Find(Data, "sol");
            var pilots = sim.World.Find<Pilot>();
            var victim = Travellers(sim)[0];
            var member = pilots.Get(victim).Member;
            sim.World.Destroy(victim);
            for (int t = 0; t < 30 * 200; t++)
            {
                sim.Step();
                var back = Travellers(sim).Where(id => pilots.Get(id).Member == member).ToArray();
                if (back.Length == 0) continue;
                Assert.That((sim.World.Bodies.Get(back[0]).Pos - sol.HomeNamed(sol.Cast[member].HomeId).At).Length, Is.LessThan(42f));
                return;
            }
            Assert.Fail("it never came back");
        }

        [TestCase("\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": [\"inner\"]", "\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": [\"nowhere\"]", "nowhere")]
        [TestCase("\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": [\"inner\"]", "\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": []", "1 to 8")]
        [TestCase("\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": [\"inner\"]", "\"kind\": \"traveller\", \"home\": \"arc-east\", \"stops\": [\"arc-east\"]", "twice in a row")]
        [TestCase("\"kind\": \"traveller\", \"home\": \"arc-east\"", "\"kind\": \"pilot\", \"home\": \"arc-east\"", "only a traveller")]
        public void ABadRouteIsRefused(string from, string to, string why)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["systems"], Does.Contain(from));
            files["systems"] = files["systems"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(why));
        }
    }
}
