using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>What a member of the cast does (docs/design/03-universe-zones.md → A living system): a friendly pilot patrols its sector, traffic docks at the station and leaves again,
    /// a crew (an enemy of data/foes.json, fought by Combat) mines its part of the field and fights back when hit, a traveller (friendly) flies a route between homes far apart (Pilots.Travellers).</summary>
    public enum CastKind : byte { Pilot, Traffic, Crew, Traveller }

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

        /// <summary>A home made while the game runs (a lone enemy's patrol round its spot, <see cref="Pilots"/>).</summary>
        internal Home(string id, Vec2 at, float radius) { Id = id; At = at; Radius = radius; }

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
        /// <summary>The enemy of data/foes.json a crew is, when it is not the one named like its class (the key "foe", only for a crew; null: its class's foe). Which foe may fly which class is checked against foes.json when the Sim is made (App/Sim/CastChecks).</summary>
        public string Foe { get; }
        /// <summary>The key "asleep" (only for a crew): it starts asleep, lies still and sees nothing until it is shot or the player comes within <see cref="PilotTuning.WakeRange"/>; then its whole home wakes, for good (Pilots.Sleep).</summary>
        public bool Asleep { get; }
        /// <summary>The key "stops" (only for a traveller, which needs it): the homes it flies to after its own, one after the other, then back to its own and round again.</summary>
        public string[] Stops { get; } = Array.Empty<string>();
        /// <summary>The key "near" (only for a crew; 0: <see cref="PilotTuning.Near"/>): killed, it comes back once the player is this many cells from its spot, for an enemy a mission needs close to a station.</summary>
        public float Near { get; }
        /// <summary>The key "buds" (only for a crew; 0: none): a carrier. While it lives, the killed ones of its home come out of it again, one after this many seconds (<see cref="Npc.Bud"/>).</summary>
        public float Buds { get; }
        public bool Friendly => Kind != CastKind.Crew;
        /// <summary>The foe's id: <see cref="Foe"/>, else the class.</summary>
        public string FoeId => Foe ?? Class;

        /// <summary>A lone enemy of an <see cref="Encounter"/>: a crew whose home is made when the game starts.</summary>
        internal CastMember(string cls, string foe, int number)
        {
            Class = cls; Foe = foe; Kind = CastKind.Crew; HomeId = "lone-" + number;
        }

        internal CastMember(Fields f)
        {
            Class = f.String("class");
            var kind = f.String("kind");
            Kind = kind == "pilot" ? CastKind.Pilot : kind == "traffic" ? CastKind.Traffic : kind == "crew" ? CastKind.Crew : kind == "traveller" ? CastKind.Traveller : throw f.Bad("kind", $"is \"{kind}\": must be pilot, traffic, crew or traveller");
            HomeId = f.String("home");
            if (f.Has("foe"))
            {
                var foe = f.String("foe");
                if (Kind != CastKind.Crew) throw f.Bad("foe", $"is on a {kind}: only a crew is an enemy");
                if (foe.Length == 0 || foe.Length > 32) throw f.Bad("foe", $"is \"{foe}\", must be 1 to 32 characters");
                Foe = foe == Class ? null : foe;   // the foe of the class is the default: the same enemy, the same hash
            }
            if (f.Has("asleep"))
            {
                Asleep = f.Bool("asleep");
                if (Asleep && Kind != CastKind.Crew) throw f.Bad("asleep", $"is on a {kind}: only a crew sleeps");
            }
            if (f.Has("buds"))
            {
                Buds = f.Float("buds");
                if (Kind != CastKind.Crew) throw f.Bad("buds", $"is on a {kind}: only a crew has it");
                if (!(Buds >= 2 && Buds <= 120)) throw f.Bad("buds", $"is {Buds}, must be 2 to 120 seconds");
            }
            if (f.Has("near"))
            {
                Near = f.Float("near");
                if (Kind != CastKind.Crew) throw f.Bad("near", $"is on a {kind}: only a crew has it");
                if (!(Near >= 100 && Near <= 1000)) throw f.Bad("near", $"is {Near}, must be 100 to 1000: nobody appears on the screen");
            }
            if (Kind == CastKind.Traveller || f.Has("stops"))
            {
                Stops = f.Strings("stops");
                if (Kind != CastKind.Traveller) throw f.Bad("stops", $"is on a {kind}: only a traveller has stops");
                if (Stops.Length == 0 || Stops.Length > 8) throw f.Bad("stops", $"has {Stops.Length} homes, must have 1 to 8");
                for (int i = 0; i < Stops.Length; i++)
                    if (Stops[i] == (i == 0 ? HomeId : Stops[i - 1])) throw f.Bad("stops", $"names \"{Stops[i]}\" twice in a row");
            }
        }

        /// <summary>The cast's rules: at most <see cref="Most"/> ships (<see cref="MostTraffic"/> of them traffic), unique home ids, every home named exists (traffic: the station). That every home lies inside the
        /// system's circle, and the traffic's edge beyond the near radius, needs other topics (data/ships.json, data/pilotflight.json): the Pilots constructor checks it.</summary>
        internal static void Check(Fields f, StarSystem s)
        {
            if (s.Cast.Length + s.LoneCount > Most) throw f.Bad("cast", $"has {s.Cast.Length} ships and its encounters {s.LoneCount} more: at most {Most} ships");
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
                foreach (var stop in c.Stops) if (s.HomeNamed(stop) == null) throw f.Bad("cast", $"names the stop \"{stop}\", which is not in homes");
            }
        }
    }

    /// <summary>Lone enemies of a system, one entry of its <c>encounters</c>: <see cref="Count"/> ships of that ship class (<see cref="Class"/>, the foe's class in data/foes.json) and foe (<see cref="Foe"/>, null: the foe named like the class),
    /// each alone at a spot the game's seed picks (<see cref="Pilots"/>, docs/design/03-universe-zones.md → Lone enemies). Each is a crew of its own home, a small circle round its spot.</summary>
    public sealed class Encounter
    {
        public const int MostEach = 8;

        public string Class { get; }
        public string Foe { get; }
        public int Count { get; }
        public string FoeId => Foe ?? Class;

        internal Encounter(Fields f)
        {
            Class = f.String("class");
            Foe = f.Has("foe") ? f.String("foe") : null;
            if (Foe != null && (Foe.Length == 0 || Foe.Length > 32)) throw f.Bad("foe", $"is \"{Foe}\", must be 1 to 32 characters");
            if (Foe == Class) Foe = null;
            Count = f.Int("count");
            if (Count < 1 || Count > MostEach) throw f.Bad("count", $"is {Count}, must be 1 to {MostEach}");
        }
    }
}
