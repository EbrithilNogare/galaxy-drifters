using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Flight.Sim;
using GD.Features.Map.Sim;
using GD.Features.SystemRules.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The rules of whole systems (data/systemrules.json, the system's "rule" in data/starmap.json; docs/design/03-universe-zones.md → Zone rules): heat slows the player's ship, radiation drains its shield, dark makes
    /// enemies see it and follow it less far. A system without a rule has none of it.</summary>
    public class SystemRulesTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        /// <summary>A rule of the data on a bare world: the rule's system, then the systems of the feature under test.</summary>
        static Simulation World(string rule, out int ship, params ISystem[] then)
        {
            var sim = new Simulation(1, SystemRulesFeature.Systems(Data, rule).Concat(then).ToArray());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            return sim;
        }

        static Fighter Fighting(Simulation sim, int id) => sim.World.Find<Fighter>().Get(id);

        [Test]
        public void EveryRuleOfTheStarMapHasItsNumbers()
        {
            var rules = Data.Get(StarNode.Topic()).Where(n => n.Rule != "").Select(n => n.Rule).Distinct().ToList();
            Assert.That(rules, Is.Not.Empty);
            foreach (var r in rules) Assert.That(SystemRulesFeature.Systems(Data, r), Has.Length.EqualTo(1), r);
            Assert.That(Travel.Rule(Data, "kilns"), Is.EqualTo("heat"));
            Assert.That(Travel.Rule(Data, "sol"), Is.EqualTo(""));
            Assert.That(SystemRulesFeature.Systems(Data, ""), Is.Empty);
            Assert.Throws<DataException>(() => SystemRulesFeature.Systems(Data, "odd"));
        }

        [Test]
        public void AGameInASystemWithoutARuleHasNoConditionsAndOneInTheKilnsHasHeat()
        {
            var sol = NewGame.In("sol", 1, Data, out var a);
            sol.Step(2);
            Assert.That(sol.World.Conditions.Has(a), Is.False);
            var kilns = NewGame.In("kilns", 1, Data, out var b);
            kilns.Step(3);
            Assert.That(kilns.World.Conditions.Get(b).Speed, Is.EqualTo(0.7f));
            var ships = Enumerable.Range(1, kilns.World.NextId - 1).Where(kilns.World.Npcs.Has).ToList();
            Assert.That(ships, Is.Not.Empty);
            Assert.That(ships.All(i => kilns.World.Conditions.Get(i).Speed == 0.7f), Is.True, "enemies, crews and pilots too");
        }

        static float TopReached(string rule)
        {
            var sim = World(rule, out var ship, Flight.Systems(Data).Concat(new ISystem[] { new Motion() }).ToArray());
            sim.Send(new Command(Commands.MoveTo, ship, new Vec2(100000f, 0f)));
            sim.Step(600);
            return sim.World.Bodies.Get(ship).Vel.Length;
        }

        [Test]
        public void HeatSlowsTheTopSpeed()
        {
            var normal = TopReached("");
            Assert.That(normal, Is.GreaterThan(1f));
            Assert.That(TopReached("heat"), Is.EqualTo(normal * 0.7f).Within(normal * 0.01f));
        }

        [Test]
        public void RadiationDrainsTheShieldNeverTheHullAndTheShieldDoesNotRecharge()
        {
            var sim = World("radiation", out var ship, Combat.Systems(Data));
            sim.Step();
            var max = Fighting(sim, ship).ShieldMax;
            var hull = Fighting(sim, ship).Hp;
            Assert.That(max, Is.GreaterThan(0f));
            sim.Step(10 * Simulation.TickRate);
            Assert.That(Fighting(sim, ship).Shield, Is.EqualTo(max * 0.8f).Within(max * 0.01f), "2% of the full shield a second");
            sim.Step(60 * Simulation.TickRate);
            Assert.That(Fighting(sim, ship).Shield, Is.EqualTo(0f));
            Assert.That(Fighting(sim, ship).Hp, Is.EqualTo(hull), "never the hull");
        }

        /// <summary>One enemy in a system of that rule, a second after it came.</summary>
        static Fighter Enemy(string rule, string foe)
        {
            var sim = World(rule, out _, Combat.Systems(Data));
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(new Vec2(5000f, 0f)));
            sim.World.Npcs.Set(id, new Npc { Class = Data.Get(Foe.Topic()).Single(f => f.Id == foe).ClassId, Foe = foe });
            sim.Step(Simulation.TickRate);
            return Fighting(sim, id);
        }

        [Test]
        public void AnEnemyInRadiationHasNoShieldButKeepsItsHullAndSilk()
        {
            var normal = Enemy("", "bigs");
            Assert.That(normal.ShieldMax, Is.GreaterThan(0f));
            var burnt = Enemy("radiation", "bigs");
            Assert.That((burnt.Shield, burnt.ShieldMax, burnt.Hp), Is.EqualTo((0f, 0f, normal.Hp)));
            var silk = Enemy("radiation", "wenna_warship");
            Assert.That(silk.Shield, Is.EqualTo(Data.Get(Foe.Topic()).Single(f => f.Id == "wenna_warship").Silk), "silk is no shield");
            Assert.That(Enemy("dark", "bigs").Shield, Is.EqualTo(normal.Shield));
        }

        [Test]
        public void HeatSlowsTheOthersAsMuchAsThePlayer()
        {
            float Fastest(bool cool)
            {
                var sim = NewGame.In("kilns", 1, Data, out _);
                var top = 0f;
                for (var tick = 0; tick < 20 * Simulation.TickRate; tick++)
                {
                    sim.Step();
                    for (var i = 1; i < sim.World.NextId; i++)
                    {
                        if (!sim.World.Npcs.Has(i) || !sim.World.Bodies.Has(i)) continue;
                        if (cool && sim.World.Conditions.Has(i)) sim.World.Conditions.Get(i).Speed = 1f;
                        top = System.Math.Max(top, sim.World.Bodies.Get(i).Vel.Length);
                    }
                }
                return top;
            }
            var cooled = Fastest(true);
            Assert.That(cooled, Is.GreaterThan(1f));
            Assert.That(Fastest(false), Is.EqualTo(cooled * 0.7f).Within(cooled * 0.05f));
        }

        /// <summary>A Wakeful beside a ship in a hostile place, at a share of its sensors' range.</summary>
        static Simulation Watched(string rule, float share, out int ship, out int foe)
        {
            var sim = World(rule, out ship, Combat.Systems(Data));
            sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Hostile = true, Radius = 100000f });
            var mili = Data.Get(Foe.Topic()).Single(f => f.Id == "mili");
            var sensors = (mili.Sensors > 0 ? mili.Sensors : Data.Get(CombatTuning.Topic())[0].SensorRange) / Ships.PixelsPerCell;
            foe = sim.World.Create();
            sim.World.Bodies.Set(foe, Body.At(new Vec2(sensors * share, 0f)));
            sim.World.Npcs.Set(foe, new Npc { Class = "mili" });
            return sim;
        }

        [Test]
        public void InTheDarkAnEnemySeesTheShipFromHalfAsFar()
        {
            var lit = Watched("", 0.75f, out var a, out var f);
            lit.Step(5 * Simulation.TickRate);
            Assert.That(lit.World.Npcs.Get(f).Follow, Is.EqualTo(a));
            var dark = Watched("dark", 0.75f, out _, out f);
            dark.Step(5 * Simulation.TickRate);
            Assert.That(dark.World.Npcs.Get(f).Follow, Is.EqualTo(0));
            var near = Watched("dark", 0.4f, out var b, out f);
            near.Step(5 * Simulation.TickRate);
            Assert.That(near.World.Npcs.Get(f).Follow, Is.EqualTo(b));
        }

        [TestCase("", true)]
        [TestCase("dark", false)]
        public void InTheDarkAnEnemyGivesUpSooner(string rule, bool stillHunts)
        {
            var sim = Watched(rule, 0.4f, out var ship, out var foe);
            sim.Step(5 * Simulation.TickRate);
            Assert.That(sim.World.Npcs.Get(foe).Follow, Is.EqualTo(ship));
            var t = Data.Get(CombatTuning.Topic())[0];
            ref var b = ref sim.World.Bodies.Get(foe);
            b = Body.At(new Vec2(t.EnemyForgets * 0.75f / Ships.PixelsPerCell, 0f));
            sim.Step((int)((t.ForgetSeconds + 2f) * Simulation.TickRate));
            Assert.That(sim.World.Npcs.Get(foe).Follow != 0, Is.EqualTo(stillHunts));
        }

        [Test]
        public void ASaveWithNothingAboutRulesLoadsIntoAHotSystem()
        {
            var at = GD.Features.Sol.Sim.SolFeature.Entry(Data, "kilns").Start;
            var sim = NewGame.Create(1, Data, out var player, new SaveData { System = "kilns", X = at.X, Y = at.Y }, 0);
            sim.Step(2);
            Assert.That(sim.World.Conditions.Has(player), Is.True);
            Assert.That(GameSave.Capture(sim, player, null, 0).System, Is.EqualTo("kilns"));
        }
    }
}
