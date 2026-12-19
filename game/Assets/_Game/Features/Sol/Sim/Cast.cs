using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>What a member of the cast does (docs/design/03-universe-zones.md → A living system): a friendly pilot patrols its sector, traffic docks at the station and leaves again,
    /// a crew (an enemy of data/foes.json, fought by Combat) mines its part of the field and fights back when hit.</summary>
    public enum CastKind : byte { Pilot, Traffic, Crew }

    /// <summary>A place where some of the cast live, one entry of a system's <c>homes</c>: a circle on the play plane (cells). A sector of pilots, a part of the ore field where a crew mines, a den.</summary>
    public sealed class Home
    {
        public string Id { get; }
        public Vec2 At { get; }
        public float Radius { get; }

        internal Home(Fields f)
        {
            Id = f.String("id");
            if (Id.Length == 0) throw f.Bad("id", $"is empty");
            At = StarSystem.Point(f, "x", "y");
            Radius = f.Float("radius");
            if (!(Radius >= 10 && Radius <= 500)) throw f.Bad("radius", $"is {Radius}, must be 10 to 500 cells");
        }

        public bool Holds(Vec2 p) => (p - At).Length <= Radius;
    }

    /// <summary>One ship of a system's cast, one entry of its <c>cast</c>: its ship class (an id of data/ships.json: speed, size, and its look in data/crews.json), its kind and its home:
    /// a home of the system for pilots and crews, the station's name for traffic (it docks there). Friendly (decisions 2026-12-14: green, named, never fought) unless it is a crew.</summary>
    public sealed class CastMember
    {
        public const int Most = 64, MostTraffic = 16;

        public string Class { get; }
        public CastKind Kind { get; }
        public string HomeId { get; }
        public bool Friendly => Kind != CastKind.Crew;

        internal CastMember(Fields f)
        {
            Class = f.String("class");
            var kind = f.String("kind");
            Kind = kind == "pilot" ? CastKind.Pilot : kind == "traffic" ? CastKind.Traffic : kind == "crew" ? CastKind.Crew : throw f.Bad("kind", $"is \"{kind}\": must be pilot, traffic or crew");
            HomeId = f.String("home");
        }

        /// <summary>The cast's rules: at most <see cref="Most"/> ships (<see cref="MostTraffic"/> of them traffic), unique home ids, every home named exists (traffic: the station). That every home lies inside the
        /// system's circle, and the traffic's edge beyond the near radius, needs other topics (data/ships.json, data/pilotflight.json): the Pilots constructor checks it.</summary>
        internal static void Check(Fields f, StarSystem s)
        {
            if (s.Cast.Length > Most) throw f.Bad("cast", $"has {s.Cast.Length}: at most {Most} ships");
            if (s.TrafficCount > MostTraffic) throw f.Bad("cast", $"has {s.TrafficCount} traffic ships: at most {MostTraffic}");
            for (int i = 0; i < s.Homes.Length; i++)
                for (int j = i + 1; j < s.Homes.Length; j++)
                    if (s.Homes[i].Id == s.Homes[j].Id) throw f.Bad("homes", $"has the id \"{s.Homes[i].Id}\" twice");
            foreach (var c in s.Cast)
            {
                if (c.Kind == CastKind.Traffic)
                {
                    if (Array.Find(s.Stations, st => st.Name == c.HomeId) == null) throw f.Bad("cast", $"a traffic ship's home \"{c.HomeId}\" is no station of the system (traffic docks at its home)");
                }
                else if (s.HomeNamed(c.HomeId) == null) throw f.Bad("cast", $"names the home \"{c.HomeId}\", which is not in homes");
            }
        }
    }
}
