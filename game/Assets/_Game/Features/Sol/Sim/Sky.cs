using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>Where the planets of a system are today (decisions 2026-12-14): each body's mean longitude from its elements in data/systems.json (circular orbits: the angle at J2000 plus
    /// the turns since), worked out once for a moment the caller gives (the View passes the clock when the world is first drawn after loading; the Sim reads no clock), then still.
    /// The backdrop is the sky seen from the station's planet, and its frame follows that planet: the sun and the planet stay where the data puts them, and every other planet is drawn in the direction
    /// it has from that planet today, turned so the sun's direction is the one the picture shows (a moon round its planet the same way). Distances are squeezed (<see cref="StarSystem.SkyReach"/>,
    /// <see cref="StarSystem.Squeeze"/>) and measured on the screen, so a planet drawn deeper (smaller, farther) still sits in its direction as seen.</summary>
    public static class Sky
    {
        /// <summary>J2000, 2000-01-01 12:00 UT, in unix seconds.</summary>
        public const long J2000 = 946728000L;

        /// <summary>Days since J2000 at that unix time.</summary>
        public static double Days(long unixSeconds) => (unixSeconds - J2000) / 86400.0;

        /// <summary>The body's mean longitude that day, radians in 0 to 2π (round the star, or round the body it circles).</summary>
        public static double MeanLongitude(SystemBody body, double days)
        {
            var deg = (body.L0 + 360.0 * days / body.Period) % 360.0;
            if (deg < 0) deg += 360.0;
            return deg * Math.PI / 180.0;
        }

        /// <summary>Where the body is that day on its ellipse, in au from what it circles (x toward longitude 0, y toward 90°): the mean anomaly (mean longitude − longitude of perihelion) through
        /// Kepler's equation E − e sin E = M (Newton's method), then the true anomaly and the distance a(1 − e cos E). The orbit's tilt is left out: on the flat plane it moves a planet by at most a degree (Pluto, 17°: about 0.7°).</summary>
        public static (double x, double y) Where(SystemBody body, double days)
        {
            var peri = body.Peri * Math.PI / 180.0;
            var m = MeanLongitude(body, days) - peri;
            var e = body.E;
            var big = m;
            for (var i = 0; i < 12; i++) big -= (big - e * Math.Sin(big) - m) / (1 - e * Math.Cos(big));
            var trueAnomaly = 2 * Math.Atan2(Math.Sqrt(1 + e) * Math.Sin(big / 2), Math.Sqrt(1 - e) * Math.Cos(big / 2));
            var r = body.Au * (1 - e * Math.Cos(big));
            return (r * Math.Cos(trueAnomaly + peri), r * Math.Sin(trueAnomaly + peri));
        }

        /// <summary>The body's true longitude that day (where it really is), radians in 0 to 2π.</summary>
        public static double Longitude(SystemBody body, double days)
        {
            var (x, y) = Where(body, days);
            var a = Math.Atan2(y, x);
            return a < 0 ? a + 2 * Math.PI : a;
        }

        /// <summary>Every body's angle that day (radians), by name: what the Map screen draws its planets at.</summary>
        public static Dictionary<string, float> Angles(StarSystem system, double days)
        {
            var angles = new Dictionary<string, float>();
            foreach (var b in system.Bodies) angles[b.Name] = (float)Longitude(b, days);
            return angles;
        }

        /// <summary>Where each backdrop entry without x and y (<see cref="Backdrop.Orbits"/>) is drawn that day, by id, on the plane's grid at its own depth. <paramref name="eye"/> is how high the camera is
        /// above the play plane (cells): a thing <c>d</c> below the plane looks <c>eye / (eye + d)</c> as far from the middle of the screen, which is how the orbits are kept true on the screen.</summary>
        public static Dictionary<string, Vec2> Place(StarSystem system, double days, float eye)
        {
            var placed = new Dictionary<string, Vec2>();
            Backdrop sun = null, home = null;
            foreach (var b in system.Backdrop)
            {
                if (b.Orbits) continue;
                if (b.Sun != null && sun == null) sun = b;
                if (b.Body != null && system.IsHome(b.Body) && home == null) home = b;
            }
            if (sun == null || home == null) return placed;
            var homeBody = system.BodyNamed(home.Body);
            Vec2 s = Seen(sun.At, sun.Depth, eye), e = Seen(home.At, home.Depth, eye), es = s - e;
            var (hx, hy) = Where(homeBody, days);
            var frame = Math.Atan2(es.Y, es.X) - Math.Atan2(-hy, -hx);   // turns a direction seen from the station's planet into the screen's: the sun lands where the data puts it
            var screen = new Dictionary<string, Vec2>();   // where each body is seen, the planets first, then the moons round them
            screen[home.Body] = e;
            foreach (var b in system.Backdrop)
            {
                if (!b.Orbits) { if (b.Body != null) screen[b.Body] = Seen(b.At, b.Depth, eye); continue; }
                var body = system.BodyNamed(b.Body);
                if (body.Around != null) continue;
                var (px, py) = Where(body, days);
                double gx = px - hx, gy = py - hy;   // from the station's planet to this one, au
                var r = system.SkyReach * Math.Pow(Math.Sqrt(gx * gx + gy * gy), system.Squeeze);
                var at = e + Dir(frame + Math.Atan2(gy, gx)) * (float)r;
                screen[b.Body] = at;
                placed[b.Id] = at * (1f / Scale(b.Depth, eye));
            }
            foreach (var b in system.Backdrop)
            {
                if (!b.Orbits) continue;
                var body = system.BodyNamed(b.Body);
                if (body.Around == null || !screen.TryGetValue(body.Around, out var parent)) continue;
                var at = parent + Dir(frame + Longitude(body, days)) * (b.Reach * Scale(b.Depth, eye));
                placed[b.Id] = at * (1f / Scale(b.Depth, eye));
            }
            return placed;
        }

        static float Scale(float depth, float eye) => eye / (eye + depth);

        static Vec2 Seen(Vec2 at, float depth, float eye) => at * Scale(depth, eye);

        static Vec2 Dir(double angle) => new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle));
    }
}
