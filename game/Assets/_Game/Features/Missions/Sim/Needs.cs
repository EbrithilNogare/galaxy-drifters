using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>What an order asks of the ship and the pilot besides the work itself (docs/design/08-progress.md → Contracts, the Fit Check chips): the optional "needs" of an entry of data/missions.json, or of data/contracts.json for every contract.
    /// All parts are optional and 0 / null / false mean "nothing asked": <see cref="Level"/> the pilot's level, <see cref="Mission"/> a main mission (an id) that must be done, <see cref="Cargo"/> pieces of room in the hold,
    /// <see cref="Fuel"/> jump cells (one cell a jump: the round trip of a place in another system), <see cref="Weapons"/> a laser fitted. A collect order asks room for the pieces it still needs and a hunt asks weapons
    /// without saying so: <see cref="Readiness.Of"/> adds them. Warning only: no need ever blocks an order.</summary>
    public readonly struct Needs
    {
        /// <summary>Nothing asked (also the default).</summary>
        public static Needs None => default;

        public int Level { get; }
        public string Mission { get; }
        public int Cargo { get; }
        public int Fuel { get; }
        public bool Weapons { get; }

        public Needs(int level, string mission, int cargo, int fuel, bool weapons)
        {
            Level = level; Mission = mission; Cargo = cargo; Fuel = fuel; Weapons = weapons;
        }

        /// <summary>The same with more asked: room for at least <paramref name="cargo"/> pieces, at least <paramref name="fuel"/> cells and, when <paramref name="weapons"/>, a laser.</summary>
        public Needs With(int cargo, bool weapons, int fuel = 0) => new Needs(Level, Mission, System.Math.Max(Cargo, cargo), System.Math.Max(Fuel, fuel), Weapons || weapons);

        /// <summary>The same without the fuel: the ship is where the order leads and it finishes there.</summary>
        public Needs There() => new Needs(Level, Mission, Cargo, 0, Weapons);

        internal static Needs Read(Fields f) => f.Has("needs") ? f.Object("needs", Parse) : None;

        static Needs Parse(Fields g)
        {
            int level = g.Has("level") ? g.Int("level") : 0, cargo = g.Has("cargo") ? g.Int("cargo") : 0, fuel = g.Has("fuel") ? g.Int("fuel") : 0;
            var mission = g.Has("mission") ? g.String("mission") : null;
            var weapons = g.Has("weapons") && g.Bool("weapons");
            if (level < 0 || level > 500) throw g.Bad("level", $"is {level}, must be 0 to 500");
            if (cargo < 0 || cargo > 400000) throw g.Bad("cargo", $"is {cargo}, must be 0 to 400000");
            if (fuel < 0 || fuel > 100) throw g.Bad("fuel", $"is {fuel}, must be 0 to 100");
            if (mission != null && (mission.Length == 0 || mission.Length > 32)) throw g.Bad("mission", $"has {mission.Length} characters, must be 1 to 32");
            return new Needs(level, mission, cargo, fuel, weapons);
        }
    }
}
