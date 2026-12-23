using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Last Light (data/systems.json, orefield.json, rocks.json, starmap.json; task system-lastlight): the Wakeful sleep here, in their ships (cast entries with "asleep", Pilots.Sleep): a sleeper lies still and sees nothing until it is shot or a ship
    /// comes within pilotflight.json wakeRange, then its whole berth wakes for good and attacks like any Badlands Wakeful. The berths lie far apart in a ring round an empty middle, clear of where a jump arrives.
    /// The Breakers and Last Light have an arc to each other. Its clue is the card line on the star map.</summary>
    public class LastLightTests
    {
        const string Id = "lastlight";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, Vec2 at, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = at.X, Y = at.Y }, 0);
            sim.Step(ticks);
            return sim;
        }

        static Vec2 Arrival(DataSet data)
        {
            var s = StarSystem.Find(data, Id);
            var arc = Travel.Gates(data, "breakers").Single(g => g.Target == Id).Degrees;
            return JumpFeature.Arrival(JumpTuning.Of(data), s.Middle, Chart.Radius(data, s), arc);
        }

        static List<int> Wakeful(Simulation sim) =>
            Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id)).ToList();

        [Test]
        public void LastLightIsAStationlessBadlandsSystemOfADimRedSunADeadMoonAndADriftOfWreckage()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless, s.Stations.Length), Is.EqualTo(("Last Light", "red dwarf", "badlands", true, 0)));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("red-dwarf"));
            Assert.That(s.Backdrop.Single(b => b.Body == "Lull").Model, Is.EqualTo("planet_moon"), "the cold dead moon");
            Assert.That(s.Backdrop.Count(b => b.Id.StartsWith("wreck-", System.StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(8), "the drift of wreckage");
            Assert.That(s.Backdrop.Where(b => b.Model != null).Select(b => b.Model).Distinct().OrderBy(m => m), Is.EqualTo(new[] { "planet_moon", "planet_rocky" }), "existing models only");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(s.Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsIronAndCobaltAsPoorAsTheShallows()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "iron", "cobalt" }));
            Assert.That((field.RichMin, field.RichMax), Is.EqualTo((1.0f, 1.25f)), "richness 1 on the map");
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "iron" }));
        }

        [Test]
        public void TheSleepersAreTwelveWakefulInFiveBerthsWithAnEmptyMiddleAndNoOneElse()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            Assert.That(s.Cast.Length, Is.EqualTo(12));
            Assert.That(s.Cast.All(c => c.Kind == CastKind.Crew && c.Asleep), Is.True, "no pilot, no traffic: only sleeping Wakeful");
            Assert.That(s.LoneCount, Is.EqualTo(0), "none wanders alone: they all sleep in a berth");
            Assert.That(s.AllCast().Select(c => c.FoeId).Distinct().OrderBy(f => f), Is.EqualTo(new[] { "bigs", "kiter", "mili" }), "existing foes only");
            Assert.That(s.Homes.Length, Is.EqualTo(5));
            Assert.That(s.Homes.All(h => h.Radius == 24f), Is.True, "a berth is 24 cells: three ships huddle without their labels overlapping");
            Assert.That(s.Cast.Select(c => c.HomeId).Distinct().Count(), Is.EqualTo(5));
            foreach (var h in s.Homes)
                Assert.That((h.At - s.Middle).Length, Is.InRange(380f, 480f), $"{h.Id} lies on the ring round the middle");
            Assert.That(s.Homes.Min(h => (h.At - s.Middle).Length), Is.GreaterThan(CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell * 8f), "the middle is empty");
        }

        [Test]
        public void ASleepingBerthIsApartFromTheOthersAndClearOfWhereAJumpArrives()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var sight = CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell;
            var arrival = Arrival(data);
            foreach (var h in s.Homes)
            {
                Assert.That((h.At - arrival).Length, Is.GreaterThan(sight + h.Radius + 40f), $"{h.Id} is clear of the arrival");
                foreach (var o in s.Homes.Where(o => o.Id != h.Id))
                    Assert.That((h.At - o.At).Length, Is.GreaterThan(2f * sight), $"{h.Id} and {o.Id} cannot see each other's sleepers: waking one wakes only its own berth");
            }
        }

        [Test]
        public void ArrivingByJumpWakesNobodyAndEveryoneStaysInItsBerth()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, Arrival(data), 20);
            var fighters = sim.World.Find<Fighter>();
            var sleepers = Wakeful(sim);
            Assert.That(sleepers.Count, Is.EqualTo(12), "all twelve are out");
            sim.Step(20 * 40);
            foreach (var id in sleepers)
            {
                Assert.That((fighters.Get(id).Angry, fighters.Get(id).Alert), Is.EqualTo((false, 0)), "asleep: no alert, no attack");
                var pos = sim.World.Bodies.Get(id).Pos;
                Assert.That(s.Homes.Any(h => (pos - h.At).Length <= h.Radius + 4f), Is.True, "still in its berth");
            }
        }

        static List<int> Berth(Simulation sim, StarSystem s, string home)
        {
            var h = s.HomeNamed(home);
            return Wakeful(sim).Where(id => (sim.World.Bodies.Get(id).Pos - h.At).Length <= h.Radius + 4f).ToList();
        }

        /// <summary>A spot <paramref name="distance"/> cells from one ship of the berth and at least <paramref name="others"/> from every other of it, and that ship.</summary>
        static (int target, Vec2 spot) Standoff(Simulation sim, List<int> berth, float distance, float others)
        {
            foreach (var id in berth)
                for (int k = 0; k < 8; k++)
                {
                    var at = sim.World.Bodies.Get(id).Pos;
                    var spot = at + new Vec2((float)System.Math.Cos(k * System.Math.PI / 4), (float)System.Math.Sin(k * System.Math.PI / 4)) * distance;
                    if (berth.All(o => o == id || (sim.World.Bodies.Get(o).Pos - spot).Length >= others)) return (id, spot);
                }
            throw new AssertionException("no spot");
        }

        static void Put(Simulation sim, int player, Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        [Test]
        public void ASleeperAtTwentyCellsStaysPutAndSilentThoughTheBadlandsSensorsReachIt()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var wake = data.Get(PilotTuning.Topic()).Single().WakeRange;
            var sight = CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell;
            Assert.That((wake, sight), Is.EqualTo((12f, 48f)), "the wake range is well under the Badlands' sensors");
            var sim = Run(data, out var player, Arrival(data), 60);
            var fighters = sim.World.Find<Fighter>();
            var berth = Berth(sim, s, "berth-c");
            Assert.That(berth.Count, Is.EqualTo(3));
            foreach (var a in berth) foreach (var b in berth.Where(b => b > a))
                Assert.That((sim.World.Bodies.Get(a).Pos - sim.World.Bodies.Get(b).Pos).Length, Is.GreaterThan(20f), "huddled sleepers are spread on a ring: their labels do not overlap");
            var (target, spot) = Standoff(sim, berth, 20f, wake + 2f);
            Put(sim, player, spot);
            sim.Step(2);
            var was = Wakeful(sim).ToDictionary(id => id, id => sim.World.Bodies.Get(id).Pos);
            sim.Step(40 * 30);
            Assert.That(Wakeful(sim).Count, Is.EqualTo(12));
            foreach (var id in Wakeful(sim))
            {
                Assert.That(sim.World.Npcs.Get(id).Asleep, Is.True, "still asleep");
                Assert.That((fighters.Get(id).Angry, fighters.Get(id).Alert, fighters.Get(id).Firing), Is.EqualTo((false, 0, false)), "no alert, no chase, no shot");
                Assert.That((sim.World.Bodies.Get(id).Pos - was[id]).Length, Is.LessThan(0.5f), "it did not leave its place");
            }
            Assert.That((sim.World.Bodies.Get(target).Pos - spot).Length, Is.EqualTo(20f).Within(0.5f));
            Assert.That(sim.World.Find<Fighter>().Get(player).Hp, Is.EqualTo(sim.World.Find<Fighter>().Get(player).HpMax), "nobody shot at the player");
        }

        [Test]
        public void ABerthWakesTogetherForGoodWhenAShipComesWithinTheWakeRangeThenItAttacks()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var t = CombatTuning.Of(data);
            var wake = data.Get(PilotTuning.Topic()).Single().WakeRange;
            var sim = Run(data, out var player, Arrival(data), 60);
            var fighters = sim.World.Find<Fighter>();
            var berth = Berth(sim, s, "berth-c");
            var (_, spotOut) = Standoff(sim, berth, wake + 1f, wake + 0.5f);
            Put(sim, player, spotOut);
            sim.Step(60);
            Assert.That(Wakeful(sim).All(id => sim.World.Npcs.Get(id).Asleep), Is.True, "just outside the wake range: all asleep");
            var (_, spotIn) = Standoff(sim, berth, wake - 1f, 0f);
            Put(sim, player, spotIn);
            sim.Step(2);
            Assert.That(berth.All(id => !sim.World.Npcs.Get(id).Asleep), Is.True, "inside it: the whole berth is awake");
            Assert.That(Wakeful(sim).Count(id => sim.World.Npcs.Get(id).Asleep), Is.EqualTo(9), "the other four berths sleep on");
            sim.Step((int)(t.AlertSeconds * Simulation.TickRate + 0.5f) + 20);
            var sees = berth.Where(id => (sim.World.Bodies.Get(id).Pos - spotIn).Length < t.SensorRange / Ships.PixelsPerCell - 2f).ToList();
            Assert.That(sees, Is.Not.Empty);
            foreach (var id in sees) Assert.That((fighters.Get(id).Angry, fighters.Get(id).Target), Is.EqualTo((true, player)), "Badlands: the ones whose sensors see you attack");
            Put(sim, player, s.Middle);
            sim.Step(40 * 30);
            Assert.That(berth.All(id => !sim.World.Npcs.Get(id).Asleep && sim.World.Alive(id)), Is.True, "a woken ship never sleeps again");
        }

        [Test]
        public void ASleeperThatIsShotWakesItsBerthMatesToo()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var wake = data.Get(PilotTuning.Topic()).Single().WakeRange;
            var sim = Run(data, out var player, Arrival(data), 60);
            var fighters = sim.World.Find<Fighter>();
            var berth = Berth(sim, s, "berth-c");
            var (target, spot) = Standoff(sim, berth, 20f, wake + 2f);
            Put(sim, player, spot);
            sim.Step(2);
            sim.Send(new Command(Combat.Focus, target));
            sim.Send(new Command(Combat.Fire, target));
            for (int i = 0; i < 90 && fighters.Get(target).Hits == 0; i++) sim.Step(1);
            Assert.That(fighters.Get(target).Hits, Is.GreaterThan(0), "the player's beam reached it");
            sim.Step(2);
            Assert.That(berth.All(id => !sim.World.Npcs.Get(id).Asleep), Is.True, "it woke, and its mates with it");
            Assert.That(berth.Where(id => id != target).All(id => fighters.Get(id).Hits == 0), Is.True, "the mates were never hit");
            Assert.That(Wakeful(sim).Count(id => sim.World.Npcs.Get(id).Asleep), Is.EqualTo(9), "the other berths sleep on");
        }

        [Test]
        public void OnlyLastLightHasSleepersAndTheKeyIsForCrewOnly()
        {
            var data = Repo();
            foreach (var s in data.Get(StarSystem.Topic()).Where(s => s.Id != Id))
                Assert.That(s.AllCast().Any(c => c.Asleep), Is.False, $"{s.Id} has no sleeper");
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Replace("{ \"class\": \"mili\", \"kind\": \"crew\", \"asleep\": true, \"home\": \"berth-a\" }", "{ \"class\": \"mili\", \"kind\": \"pilot\", \"asleep\": true, \"home\": \"berth-a\" }");
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Is.Not.Empty, "a pilot cannot sleep");
        }

        [Test]
        public void TheBreakersAndLastLightHaveAnArcToEachOtherThatFaceOppositeWays()
        {
            var data = Repo();
            var toLast = Travel.Gates(data, "breakers").Single(g => g.Target == Id);
            var toBreakers = Travel.Gates(data, Id).Single(g => g.Target == "breakers");
            Assert.That(JumpFeature.Between(toLast.Degrees, toBreakers.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EqualTo(new[] { "breakers" }), "the Breakers is its one neighbour on the map: the end of the arm");
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
            Assert.That(Travel.Uncharted(data, "breakers"), Is.Empty);
            Assert.That(Travel.Gates(data, "breakers").Select(g => g.Target), Is.EquivalentTo(new[] { "greyfield", Id }));
        }

        [Test]
        public void ItsClueIsTheCardLineOnTheStarMapAndHintsAtSomethingOlderThanEarth()
        {
            var node = Repo().Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id);
            Assert.That(node.Only, Does.Contain("Wakeful").And.Contain("sleep").And.Contain("No station").And.Contain("older than Earth"));
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutLastLightInTheData()
        {
            var with = AppSimTests.RepoData();
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Substring(0, files["systems"].LastIndexOf(",\n  {\n    \"id\": \"lastlight\"")) + "\n]\n";
            foreach (var topic in new[] { "orefield", "rocks" })
                files[topic] = string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("\"lastlight\""))).Replace(",\n]", "\n]");
            Assert.That(files["systems"], Does.Not.Contain("lastlight"));
            var a = NewGame.Create(1, with, out _, null, 0); a.Step(600);
            var b = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _, null, 0); b.Step(600);
            Assert.That(a.Hash(), Is.Not.Zero);
            Assert.That(a.Hash(), Is.EqualTo(b.Hash()));
        }
    }
}
