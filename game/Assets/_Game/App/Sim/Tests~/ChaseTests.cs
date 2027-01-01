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
    /// <summary>An enemy that attacks on sight is seen in time, and who gets away from whom (docs/design/03-universe-zones.md → Enemy states, docs/design/04-combat-death.md → Chases). Flown through commands in the real systems, at the widest zoom,
    /// what is on the screen worked out with the game's own camera (<see cref="CameraRig"/>) on a desktop and on a phone.</summary>
    public class ChaseTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        /// <summary>16:9 and a phone of 19.5:9.</summary>
        static readonly float[] Screens = { 16f / 9f, 19.5f / 9f };
        /// <summary>How long a player takes to see the mark and turn.</summary>
        const float Reaction = 0.7f;
        /// <summary>How long after the mark one that turned round is looked at.</summary>
        const float Away = 12f;

        static LairKit Bare(string ship, int mark) => new LairKit { Ship = ship, Mark = mark, Inner = new[] { ("generator", 1), ("shield", 1) } };

        static LairKit Plan(string system) => HuntPilot.Path.First(p => p.System == system).Kit;

        static bool OnScreen(Vec2 ship, Vec2 at, float aspect)
        {
            var heights = HeightTuning.Of(Data);
            var eye = CameraRig.Eye(ship.X, ship.Y, CameraTuning.Of(Data).ZoomMax, CameraRig.Lift(heights.Player));
            var on = CameraRig.Project(eye, at.X, heights.Npc, at.Y);
            return on.depth > 0f && Math.Abs(on.x) <= aspect && Math.Abs(on.y) <= 1f;
        }

        struct Flight
        {
            public bool Alerted, Shot, Hidden;
            public string Shooter;
            /// <summary>Seconds the first shooter was on each screen before its first shot, and that the mark of its group showed.</summary>
            public float Desktop, Phone, Mark;
            /// <summary>The share of hull and shield left, whether anybody still hunts, and how far the nearest hunter is at the end (cells).</summary>
            public float Left, Nearest;
            public bool Hunted;
        }

        static IEnumerable<int> Enemies(World world) => Enumerable.Range(1, world.NextId - 1).Where(id => world.Find<Fighter>().Has(id) && world.Npcs.Has(id) && world.Bodies.Has(id) && !world.Npcs.Get(id).Friendly && !world.Ships.Has(id));

        /// <summary>Flies at top speed at an enemy of that kind from <paramref name="degrees"/> (the side the ship comes from, from east toward north); with <paramref name="turn"/> it flies back that many seconds after the first mark.
        /// Null when that side is no fair start: another group stands there, or the circle ends.</summary>
        static Flight? Fly(string system, LairKit kit, string foe, float degrees, float turn, float seconds)
        {
            var place = StarSystem.Find(Data, system);
            var sim = kit.Game(Data, 1, place.Start, out var player, system);
            sim.Step(4);
            var world = sim.World;
            var fighters = world.Find<Fighter>();
            var radius = Chart.Radius(Data, place);
            var side = new Vec2(MathF.Cos(degrees * MathF.PI / 180f), MathF.Sin(degrees * MathF.PI / 180f));
            var target = 0;
            const float From = 130f;
            var others = Enemies(world).Select(id => world.Bodies.Get(id).Pos).ToList();
            foreach (var id in Enemies(world).Where(id => world.Npcs.Get(id).FoeId == foe))
            {
                var start = world.Bodies.Get(id).Pos + side * From;
                if ((start - place.Middle).Length > radius - 10f || others.Any(o => (o - start).Length < 70f) || place.Stations.Any(s => (s.At - start).Length < 150f)) continue;
                target = id; break;
            }
            if (target == 0) return null;
            world.Bodies.Get(player) = Body.At(world.Bodies.Get(target).Pos + side * From);
            var r = new Flight { Left = 1f };
            var seen = new Dictionary<int, int[]>();
            int mark = -1, shot = -1;
            for (int tick = 0; tick < seconds * Simulation.TickRate && world.Ships.Get(player).Class == kit.Ship; tick++)
            {
                var me = world.Bodies.Get(player).Pos;
                var back = mark >= 0 && turn >= 0f && tick - mark >= turn * Simulation.TickRate;
                if (back && tick - mark >= Away * Simulation.TickRate) break;
                if (tick % 5 == 0)
                {
                    var to = back ? side * 200f : world.Bodies.Has(target) && shot < 0 && mark < 0 ? world.Bodies.Get(target).Pos - me - side * 60f : side * -60f;
                    sim.Send(new Command(Commands.MoveTo, player, me + to));
                }
                sim.Step();
                me = world.Bodies.Get(player).Pos;
                foreach (var id in Enemies(world))
                {
                    var f = fighters.Get(id);
                    if (!seen.TryGetValue(id, out var since)) seen[id] = since = new[] { -1, -1 };
                    for (int s = 0; s < Screens.Length; s++)
                        if (!OnScreen(me, world.Bodies.Get(id).Pos, Screens[s])) since[s] = -1;
                        else if (since[s] < 0) since[s] = tick;
                    if (f.Alert > 0 && mark < 0) { mark = tick; r.Alerted = true; }
                    if (shot >= 0 || f.Target != player || !(f.Beaming || f.LanceAiming)) continue;
                    shot = tick; r.Shot = true; r.Shooter = world.Npcs.Get(id).FoeId;
                    r.Desktop = since[0] < 0 ? 0f : (tick - since[0]) / (float)Simulation.TickRate; r.Phone = since[1] < 0 ? 0f : (tick - since[1]) / (float)Simulation.TickRate;
                    r.Mark = mark < 0 ? 0f : (tick - mark) / (float)Simulation.TickRate;
                    r.Hidden = Data.Get(Foe.Topic()).Single(x => x.Id == r.Shooter).Hides && world.Conditions.Has(player) && world.Conditions.Get(player).View > 0f;
                }
                if (shot >= 0 && turn < 0f) return r;
                r.Left = Math.Min(r.Left, (fighters.Get(player).Hp + fighters.Get(player).Shield) / (fighters.Get(player).HpMax + fighters.Get(player).ShieldMax));
            }
            if (world.Ships.Get(player).Class != kit.Ship) r.Left = 0f;
            var hunters = Enemies(world).Where(id => fighters.Get(id).Angry && fighters.Get(id).Target == player).ToList();
            r.Hunted = hunters.Count > 0;
            r.Nearest = hunters.Count == 0 ? float.PositiveInfinity : hunters.Min(id => (world.Bodies.Get(id).Pos - world.Bodies.Get(player).Pos).Length);
            return r;
        }

        /// <summary>The systems where enemies attack on sight. The Burn and the Scar are not here: their groups stand side by side and fight each other.</summary>
        static readonly object[][] OnSight =
        {
            new object[] { "sieve", "mili" }, new object[] { "sieve", "bigs" }, new object[] { "breakers", "kiter" }, new object[] { "swallow", "krett_scout" }, new object[] { "swallow", "krett_warship" }, new object[] { "trikk", "krett_warship" }, new object[] { "skarr", "krett_warship" }, new object[] { "kett", "krett_scout" },
            new object[] { "leaving", "oolm_warship" }, new object[] { "lohun", "oolm_scout" }, new object[] { "uloh", "umbra_scout" }, new object[] { "uloh", "umbra_warship" },
        };

        [TestCaseSource(nameof(OnSight))]
        public void AnEnemyIsOnTheScreenForThreeSecondsBeforeItsFirstShotAndMarkedForHalfOfThem(string system, string foe)
        {
            var all = new List<Flight>();
            for (float side = 0f; side < 360f; side += 45f) if (Fly(system, Plan(system), foe, side, -1f, 30f) is { Shot: true } f) all.Add(f);
            Assert.That(all, Is.Not.Empty, "nobody shot");
            TestContext.Out.WriteLine($"WARN {system,-9} {foe,-14} {Plan(system).Ship,-5} {all.Count} sides: on a desktop for at least {all.Min(a => a.Desktop):0.0} s (mean {all.Average(a => a.Desktop):0.0}), on a phone {all.Min(a => a.Phone):0.0} s ({all.Average(a => a.Phone):0.0}), marked {all.Min(a => a.Mark):0.0} s{(all.Any(a => a.Hidden) ? ", hides in the dark" : "")}");
            Assert.That(all.Min(a => a.Desktop), Is.GreaterThanOrEqualTo(3f), "on a 16:9 screen");
            Assert.That(all.Min(a => a.Phone), Is.GreaterThanOrEqualTo(3f), "on a phone");
            Assert.That(all.Min(a => a.Mark), Is.GreaterThanOrEqualTo(1.5f), "its mark");
        }

        /// <summary>Flies straight away from that enemy, which hunts it from 24 cells on, kept whole: the distance (cells) after 10 and after 25 seconds, and the share of the last 10 seconds somebody's beam burned on it.</summary>
        static (float ten, float end, float burnt) Chase(string system, LairKit kit, string foe)
        {
            var place = StarSystem.Find(Data, system);
            var sim = kit.Game(Data, 1, place.Start, out var player, system);
            sim.Step(4);
            var world = sim.World;
            var fighters = world.Find<Fighter>();
            var hunter = Enemies(world).Where(id => world.Npcs.Get(id).FoeId == foe).OrderByDescending(id => (world.Bodies.Get(id).Pos - place.Middle).Length).First();
            var from = world.Bodies.Get(hunter).Pos;
            var way = (place.Middle - from) * (1f / (place.Middle - from).Length);   // through the middle: the longest way without a rim
            foreach (var id in Enemies(world).ToList()) if (id != hunter) world.Destroy(id);
            world.Bodies.Get(player) = Body.At(from + way * 24f);
            var burnt = 0; float ten = 0f, end = 0f;
            for (int tick = 0; tick < 25 * Simulation.TickRate; tick++)
            {
                if (tick % 5 == 0) sim.Send(new Command(Commands.MoveTo, player, world.Bodies.Get(player).Pos + way * 100f));
                sim.Send(new Command(CombatApi.Heal, player));
                if (fighters.Get(hunter).Angry == fighters.Get(player).Firing) sim.Send(new Command(CombatApi.Fire, hunter));   // one shot wakes it, a second press stops the guns
                sim.Step();
                end = (world.Bodies.Get(player).Pos - world.Bodies.Get(hunter).Pos).Length;
                if (tick == 10 * Simulation.TickRate) ten = end;
                if (tick >= 15 * Simulation.TickRate && fighters.Get(hunter).Beaming) burnt++;
            }
            return (ten, end, burnt / (10f * Simulation.TickRate));
        }

        [TestCase("sieve", "nano", 1, "mili", "caught")]
        [TestCase("sieve", "nano", 1, "bigs", "held")]
        [TestCase("sieve", "micro", 1, "mili", "caught")]
        [TestCase("sieve", "micro", 1, "bigs", "held")]
        [TestCase("sieve", "mili", 1, "mili", "held")]
        [TestCase("sieve", "mili", 1, "bigs", "held")]
        [TestCase("sieve", "mids", 1, "bigs", "held")]
        [TestCase("sieve", "mids", 2, "mili", "away")]
        [TestCase("sieve", "mids", 2, "bigs", "away")]
        [TestCase("sieve", "midt", 2, "mili", "caught")]
        [TestCase("swallow", "midt", 2, "krett_scout", "caught")]
        [TestCase("swallow", "midt", 2, "krett_warship", "caught")]
        [TestCase("swallow", "mids", 2, "krett_scout", "away")]
        [TestCase("swallow", "bigs", 2, "krett_warship", "away")]
        [TestCase("senn", "midt", 2, "wenna_scout", "held")]
        [TestCase("senn", "bigs", 2, "wenna_warship", "away")]
        [TestCase("senn", "bigt", 3, "wenna_scout", "held")]
        [TestCase("scar", "bigt", 3, "oolm_scout", "caught")]
        [TestCase("scar", "max", 3, "oolm_warship", "away")]
        [TestCase("scar", "maxs", 3, "oolm_warship", "away")]
        [TestCase("setik", "maxf", 3, "tesk_warship", "away")]
        [TestCase("setik", "maxt", 3, "tesk_scout", "caught")]
        public void TheSlowAreCaughtAndTheSpeedShipsGetAway(string system, string ship, int mark, string foe, string how)
        {
            var (ten, end, burnt) = Chase(system, Bare(ship, mark), foe);
            var c = Ships.Find(Data, ship);
            var mine = 32f * new[] { 1f, 1.2f, 1.4f, 1.7f }[mark - 1] * c.Shape.Engines / c.Mass;
            var its = new ShipSpeeds(Data).Cells(Data.Get(Foe.Topic()).Single(f => f.Id == foe).ClassId) * Data.Get(PilotTuning.Topic()).Single().Chase;
            TestContext.Out.WriteLine($"CHASE {system,-8} {ship,-5} M{mark} {mine,5:0.0} cells/s, {foe,-14} {its,5:0.0}: {ten,4:0} cells behind after 10 s, {end,4:0} after 25, burnt {burnt * 100,3:0} % of the end: {how}");
            if (how == "caught") Assert.That(burnt, Is.GreaterThan(0.5f), "it stays under its guns");
            else if (how == "held") Assert.That((burnt < 0.2f, end < 75f), Is.EqualTo((true, true)), "out of its guns most of the time, never rid of it: " + end);
            else Assert.That((burnt, end > 100f), Is.EqualTo((0f, true)), "gone: " + end);
        }

        [TestCase("sieve", "mili"), TestCase("sieve", "bigs"), TestCase("breakers", "kiter"), TestCase("kett", "krett_scout"), TestCase("skarr", "krett_warship"), TestCase("lohun", "oolm_warship"), TestCase("uloh", "umbra_warship")]
        public void WhoTurnsRoundAtTheMarkInTheShipOfTheRegionGetsAway(string system, string foe)
        {
            var turned = 0;
            for (float side = 0f; side < 360f; side += 45f)
            {
                if (Fly(system, Plan(system), foe, side, Reaction, 30f) is not { Alerted: true } f) continue;
                turned++;
                Assert.That((f.Shot, f.Nearest > CombatTuning.Of(Data).LaserRange / Ships.PixelsPerCell), Is.EqualTo((false, true)), $"from {side:0} degrees: {(f.Hunted ? "still hunted" : "nobody hunts it")}, the nearest {f.Nearest:0} cells away");
            }
            Assert.That(turned, Is.GreaterThan(0));
        }

        /// <summary>The first ships cannot outrun a raider: turning round at the mark must still let them live for the 30 seconds it takes to reach help or to shoot back.</summary>
        [TestCase("sieve", "nano"), TestCase("sieve", "micro"), TestCase("breakers", "nano"), TestCase("breakers", "micro")]
        public void TheFirstShipsThatTurnRoundAtTheMarkAreStillAliveAfterHalfAMinute(string system, string ship)
        {
            var turned = 0;
            for (float side = 0f; side < 360f; side += 45f)
            {
                if (Fly(system, Bare(ship, 1), system == "sieve" ? "mili" : "kiter", side, Reaction, 30f) is not { Alerted: true } f) continue;
                turned++;
                TestContext.Out.WriteLine($"FIRST {system} {ship} from {side:0}: left {f.Left:0.00} shot {f.Shot} nearest {f.Nearest:0}");
                Assert.That(f.Left, Is.GreaterThan(0f), $"from {side:0} degrees");
            }
            Assert.That(turned, Is.GreaterThan(0));
        }
    }
}
