using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.Features.Sol.Tests
{
    /// <summary>Sol's friendly pilots and traffic (decisions 2026-12-14): names and ranks from data/callsigns.json, green and never fought (Core's Npc.Friendly), ships that come in, dock and leave;
    /// and where the backdrop's planets are today (<see cref="Sky"/>).</summary>
    public class SolTrafficTests
    {
        static List<int> Traffic(Simulation sim)
        {
            var store = sim.World.Find<Pilot>();
            var ids = new List<int>();
            for (int id = 1; id < sim.World.NextId; id++) if (store.Has(id) && store.Get(id).Mode != Pilot.Wander) ids.Add(id);
            return ids;
        }

        [Test]
        public void TheFriendlyPilotsHaveNamesAndRanksAndTheMiningCrewHasNone()
        {
            var data = AppSimTests.RepoData();
            var sim = NewGame.Create(1, data, out _);
            sim.Step(2);
            var calls = Callsigns.Of(data);
            var pilots = sim.World.Find<Pilot>();
            int named = 0;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!pilots.Has(id)) continue;
                var n = sim.World.Npcs.Get(id);
                Assert.That(n.Friendly, Is.EqualTo(pilots.Get(id).Kind != CastKind.Crew), $"pilot {id} ({n.Class}): friendly unless the cast makes it a crew");
                if (!n.Friendly) { Assert.That(n.Name, Is.Null, "the Mining crew is no player"); continue; }
                named++;
                Assert.That(n.Name, Is.Not.Empty);
                Assert.That(n.Level, Is.InRange(calls.LevelMin, calls.LevelMax));
            }
            Assert.That(named, Is.GreaterThanOrEqualTo(8), "the station's traffic and the friendly pilots of its rounds");
        }

        [Test]
        public void TheSameGameNamesTheSameShipsTheSameAndOtherPilotsKeepTheirNumbers()
        {
            var data = AppSimTests.RepoData();
            var a = NewGame.Create(1, data, out _); a.Step(2);
            var b = NewGame.Create(99, data, out _); b.Step(2);
            for (int id = 1; id < a.World.NextId; id++)
                if (a.World.Npcs.Has(id)) Assert.That(b.World.Npcs.Get(id).Name, Is.EqualTo(a.World.Npcs.Get(id).Name), "a name comes from the system and the ship's place, not the game's seed");
            var bare = NewGame.Create(1, data, out _); bare.Step(1);
            Assert.That(Traffic(bare), Is.Empty, "the traffic comes in the second tick: what the first tick makes (station, pilots, the ore field) keeps its numbers");
            Assert.That(Traffic(a), Has.Count.EqualTo(SolFeature.Home(data).TrafficCount));
        }

        [Test]
        public void TrafficComesInDocksLeavesAndANewPilotComes()
        {
            var data = AppSimTests.RepoData();
            var sol = SolFeature.Home(data);
            var sim = NewGame.Create(1, data, out _);
            sim.Step(2);
            var pilots = sim.World.Find<Pilot>();
            var ids = Traffic(sim);
            var first = new Dictionary<int, string>();
            foreach (var id in ids) first[id] = sim.World.Npcs.Get(id).Name;
            var seen = new HashSet<byte>();
            var farthest = 0f;
            var unique = true;
            for (int i = 0; i < 30 * 600; i++)
            {
                sim.Step();
                foreach (var id in ids)
                {
                    var p = pilots.Get(id);
                    seen.Add(p.Mode);
                    var flying = p.Mode == Pilot.Arriving || p.Mode == Pilot.Leaving;
                    Assert.That(sim.World.Bodies.Has(id), Is.EqualTo(flying), "a ship docked or away is not in space");
                    if (flying) farthest = Math.Max(farthest, (sim.World.Bodies.Get(id).Pos - sol.Stations[0].At).Length);
                }
                if (i % 30 == 0)
                {
                    var names = new HashSet<string>();
                    for (int id = 1; id < sim.World.NextId; id++)
                        if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Name != null && !names.Add(sim.World.Npcs.Get(id).Name)) unique = false;
                }
            }
            Assert.That(seen, Is.SupersetOf(new[] { Pilot.Arriving, Pilot.Docked, Pilot.Leaving, Pilot.Away }));
            Assert.That(farthest, Is.LessThanOrEqualTo(sol.TrafficFrom + 1f), "they come from the edge and go no farther");
            var renamed = 0;
            foreach (var id in ids) if (pilots.Get(id).Trip > 0) { renamed++; Assert.That(sim.World.Npcs.Get(id).Level, Is.GreaterThan(0)); }
            Assert.That(renamed, Is.GreaterThan(0), "in ten minutes some ship has left and another came in its place");
            Assert.That(Traffic(sim), Is.EquivalentTo(ids), "the same entities: a ship coming or going makes none");
            Assert.That(unique, Is.True, "no two pilots of the system ever share a call sign");
        }

        [Test]
        public void AtJ2000EachPlanetIsAtItsMeanLongitudeAndAYearLaterEarthIsBack()
        {
            var sol = SolFeature.Home(AppSimTests.RepoData());
            var earth = sol.BodyNamed("Earth");
            Assert.That(Sky.MeanLongitude(earth, 0) * 180 / Math.PI, Is.EqualTo(100.4646).Within(1e-4));
            Assert.That(Sky.MeanLongitude(earth, earth.Period), Is.EqualTo(Sky.MeanLongitude(earth, 0)).Within(1e-9));
            Assert.That(Sky.Longitude(earth, earth.Period), Is.EqualTo(Sky.Longitude(earth, 0)).Within(1e-6), "a whole turn later on its ellipse too");
            Assert.That(Sky.Days(Sky.J2000 + 86400), Is.EqualTo(1.0));
            var mars = sol.BodyNamed("Mars");
            Assert.That(Sky.MeanLongitude(mars, 365.25 * 26.95) * 180 / Math.PI, Is.EqualTo(Mod(355.4466 + 360.0 * 365.25 * 26.95 / 686.98)).Within(1e-2), "float elements: a hundredth of a degree");
        }

        [TestCase(0L), TestCase(1797465600L), TestCase(2000000000L)]
        public void TheSunAndEarthStayPutAndThePlanetsSitOnTheirOrbitsAsSeen(long unix)
        {
            const float Eye = 68f;
            var sol = SolFeature.Home(AppSimTests.RepoData());
            var days = Sky.Days(unix);
            var placed = Sky.Place(sol, days, Eye);
            Backdrop sun = null, earth = null;
            foreach (var b in sol.Backdrop) { if (b.Id == "sun") sun = b; if (b.Id == "earth") earth = b; }
            Assert.That(placed.ContainsKey("sun") || placed.ContainsKey("earth"), Is.False, "the sun and Earth have their fixed points");
            foreach (var b in sol.Backdrop) if (b.Orbits) Assert.That(placed.ContainsKey(b.Id), Is.True, $"{b.Id} is placed");
            Vec2 Seen(Vec2 at, float depth) => at * (Eye / (Eye + depth));
            Vec2 s = Seen(sun.At, sun.Depth), e = Seen(earth.At, earth.Depth);
            var (ex, ey) = Sky.Where(sol.BodyNamed("Earth"), days);
            var turn = Math.Atan2((s - e).Y, (s - e).X) - Math.Atan2(-ey, -ex);   // the sun seen from Earth lands where the picture has it
            foreach (var b in sol.Backdrop)
            {
                if (!b.Orbits || b.Body == "Moon") continue;
                var body = sol.BodyNamed(b.Body);
                var (bx, by) = Sky.Where(body, days);
                double gx = bx - ex, gy = by - ey;
                var at = Seen(placed[b.Id], b.Depth) - e;
                Assert.That(at.Length, Is.EqualTo(sol.SkyReach * (float)Math.Pow(Math.Sqrt(gx * gx + gy * gy), sol.Squeeze)).Within(0.01f), $"{b.Id} as far from Earth as it is today, squeezed");
                Assert.That(Math.Cos(Math.Atan2(at.Y, at.X) - (turn + Math.Atan2(gy, gx))), Is.EqualTo(1.0).Within(1e-4), $"{b.Id} in today's direction from Earth");
            }
            var moon = Array.Find(sol.Backdrop, b => b.Id == "moon");
            var moonAt = Seen(placed["moon"], moon.Depth) - e;
            Assert.That(moonAt.Length, Is.EqualTo(moon.Reach * Eye / (Eye + moon.Depth)).Within(0.01f), "the Moon round Earth");
            Assert.That(Math.Cos(Math.Atan2(moonAt.Y, moonAt.X) - (turn + Sky.Longitude(sol.BodyNamed("Moon"), days))), Is.EqualTo(1.0).Within(1e-4), "in today's direction: its phase is right");
        }

        /// <summary>The real sky of 2026-12-14 12:00 UT (JPL's Keplerian elements, Standish 1800-2050, with the orbits' tilt): Venus a morning star 45.1° west of the Sun (inferior conjunction was in October 2026),
        /// Pluto at heliocentric longitude 304.5°. Circles would put Pluto 20° off; the ellipses must hold to a degree or two.</summary>
        [Test]
        public void OnAKnownDateVenusIsAMorningStarAndPlutoIsWhereItReallyIs()
        {
            var sol = SolFeature.Home(AppSimTests.RepoData());
            var days = Sky.Days(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds());
            var (ex, ey) = Sky.Where(sol.BodyNamed("Earth"), days);
            var (vx, vy) = Sky.Where(sol.BodyNamed("Venus"), days);
            var elongation = (Math.Atan2(vy - ey, vx - ex) - Math.Atan2(-ey, -ex)) * 180 / Math.PI;
            elongation = ((elongation + 540) % 360) - 180;
            Assert.That(elongation, Is.EqualTo(-45.1).Within(1.5), "Venus west of the Sun");
            Assert.That(Sky.Longitude(sol.BodyNamed("Pluto"), days) * 180 / Math.PI, Is.EqualTo(304.5).Within(2.0), "Pluto");
            Assert.That(Sky.Longitude(sol.BodyNamed("Mars"), days) * 180 / Math.PI, Is.EqualTo(120.6).Within(1.0), "Mars");
        }

        static double Mod(double deg) => ((deg % 360) + 360) % 360;
    }
}
