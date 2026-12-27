using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The ship's helm is taken from its pilot (a component of a ship, set and taken off by whoever takes it: a jump's drive while it charges). Flight takes no move order, brings the ship to rest at <see cref="Rest"/>
    /// and turns its nose to <see cref="Heading"/>; the walk-up to a thing (<see cref="Errands"/>) is dropped. A ship without it is steered by its pilot.</summary>
    public struct Helm
    {
        /// <summary>Where the ship comes to rest.</summary>
        public Vec2 Rest;
        /// <summary>How hard it brakes, a rate per second: the speed is the way left to <see cref="Rest"/> times this.</summary>
        public float Brake;
        /// <summary>Where the nose turns (radians from east toward north), when <see cref="Turns"/>; else it stays with the flight.</summary>
        public float Heading;
        public bool Turns;

        public static ulong Hash(ulong h, in Helm m)
        {
            h = SimHash.Mix(SimHash.Mix(h, SimHash.Bits(m.Rest)), (SimHash.Bits(m.Brake) << 32) | SimHash.Bits(m.Heading));
            return SimHash.Mix(h, m.Turns ? 1UL : 0UL);
        }

        public static void State(in Helm m, Json e) => e.Add("helm", Json.Obj().Add("rest", SimHash.ToJson(m.Rest)).Add("brake", SimHash.ToJson(m.Brake)).Add("heading", m.Turns ? SimHash.ToJson(m.Heading) : Json.Null()));
    }
}
