using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>One body of a system on its chart (<see cref="Chart.Bodies"/>): how far from the star it is drawn on the play plane (cells) and at what angle (radians from east toward north; NaN for a belt, which is a ring).</summary>
    public readonly struct ChartBody
    {
        public readonly SystemBody Body;
        public readonly float Orbit, Angle;
        public readonly bool Station;

        public ChartBody(SystemBody body, float orbit, float angle, bool station) { Body = body; Orbit = orbit; Angle = angle; Station = station; }
    }

    /// <summary>The system as one flat circle on the play plane (decisions 2026-12-15, docs/design/03-universe-zones.md → System size): its star in the middle (<see cref="StarSystem.Middle"/>) and a radius
    /// that the slowest ship class crosses from rim to rim in <see cref="StarSystem.CrossSeconds"/> (<see cref="Radius"/>). The planets are pictures far below the plane (the backdrop), so on the chart they are
    /// marks round the star: each on its real orbit today (<see cref="Sky.Longitude"/>), the whole turned so the station's planet lies under its station, and the distances squeezed (a power of the au) so that planet
    /// sits as far from the star as the station does and the outermost orbit at <see cref="StarSystem.OrbitsTo"/> of the radius. A system without a station keeps the real angles and takes the square root of the distance.</summary>
    public static class Chart
    {
        /// <summary>The system's radius in cells: the slowest class's top speed (data/ships.json speed, Full HD pixels a second, ÷ <see cref="Ships.PixelsPerCell"/>) × <see cref="StarSystem.CrossSeconds"/>, halved.</summary>
        public static float Radius(DataSet data, StarSystem system)
        {
            var slowest = float.MaxValue;
            foreach (var s in data.Get(Ships.Topic())) slowest = Math.Min(slowest, s.Speed);
            if (slowest == float.MaxValue || slowest <= 0f) throw new DataException(new[] { "ships.json: no ship class with a speed, so no system has a size" });
            return slowest / Ships.PixelsPerCell * system.CrossSeconds / 2f;
        }

        /// <summary>Every body of the design's list (<see cref="StarSystem.Bodies"/>) on the chart <paramref name="days"/> after J2000 (<see cref="Sky.Days"/>), for a system of <paramref name="radius"/> cells.</summary>
        public static ChartBody[] Bodies(StarSystem system, float radius, double days)
        {
            var maxAu = 0f;
            foreach (var b in system.Bodies) maxAu = Math.Max(maxAu, b.Au);
            var station = system.Stations.Length > 0 ? system.Stations[0] : null;
            var home = station == null ? null : system.BodyNamed(station.Body);
            var edge = system.OrbitsTo * radius;
            double reach = edge, power = 0.5, frame = 0, homeAu = maxAu;
            if (home != null)
            {
                var off = station.At - system.Middle;
                var d = off.Length;
                if (d > 1f && d < edge && home.Au < maxAu)
                {
                    reach = d; homeAu = home.Au;
                    power = Math.Log(edge / d) / Math.Log(maxAu / home.Au);
                    frame = Math.Atan2(off.Y, off.X) - Sky.Longitude(home, days);
                }
            }
            var bodies = new ChartBody[system.Bodies.Length];
            for (var i = 0; i < bodies.Length; i++)
            {
                var b = system.Bodies[i];
                var orbit = (float)(reach * Math.Pow(b.Au / homeAu, power));
                var angle = b.Type == "belt" ? float.NaN : (float)Wrap(Sky.Longitude(b, days) + frame);
                bodies[i] = new ChartBody(b, orbit, angle, station != null && station.Body == b.Name);
            }
            return bodies;
        }

        static double Wrap(double a)
        {
            a %= 2 * Math.PI;
            return a < 0 ? a + 2 * Math.PI : a;
        }
    }
}
