using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Rim.Sim
{
    /// <summary>The rim feature (docs/design/03-universe-zones.md → Built → The rim): the edge of a system is a soft border. Nothing stops a ship at the circle of its system (Core's <see cref="Place"/>); beyond it
    /// stray asteroids fall on it, harder the longer it stays out and the further from the star it is (<see cref="RimTuning"/>). A rock is a hit through Core's <see cref="ShipEvents.Struck"/>, which whoever keeps the ship's shield
    /// and hull takes off like any other damage; a game without it has no storm and no clamp: flight goes on. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is RimView.</summary>
    public static class RimFeature
    {
        public static Topic[] Topics() => new Topic[] { RimTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new RimSystem(data) };

        /// <summary>A ship came back alive from far out in the storm (data/rim.json farCells): entity = the ship, value = how far it was, in cells.</summary>
        public const string Survived = "rim.survived";
    }

    /// <summary>A rock in the air: ticks left before it lands (and ticks it flies in all), where it comes from (radians from east toward north, seen from the ship) and how much it does.</summary>
    public struct Falling
    {
        public int Left, Total;
        public float Angle, Damage;
    }

    /// <summary>A ship's storm: ticks it has been outside the rim (<see cref="Outside"/>, kept through a short grace spent back inside, <see cref="Away"/> ticks so far), how far beyond the rim it is now as a fraction of the radius
    /// (<see cref="Beyond"/>, 0 inside), ticks until the next rock is thrown, the rocks in the air (<see cref="Rocks"/>, a fixed array: the View draws them from it) and how many have landed (<see cref="Landed"/>, with the direction
    /// and damage of the last, for the View's burst: state, not events, so a frame that ran several ticks misses nothing).</summary>
    public struct Storm
    {
        public int Outside, Away, Wait, Landed;
        public float Beyond, LastAngle, LastDamage;
        /// <summary>The farthest this flight into the storm went, in cells past the rim; 0 again once it is over.</summary>
        public float Deepest;
        /// <summary>Where the ship was a tick ago (the body's own place, so not in the hash).</summary>
        public Vec2 Was;
        public Falling[] Rocks;

        internal static ulong Hash(ulong h, in Storm s)
        {
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)s.Outside << 32) | (uint)s.Away), ((ulong)(uint)s.Wait << 32) | (uint)s.Landed);
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(s.Beyond) << 32) | SimHash.Bits(s.LastAngle)), SimHash.Bits(s.LastDamage));
            if (s.Deepest > 0f) h = SimHash.Mix(h, SimHash.Bits(s.Deepest));
            if (s.Rocks != null)
                foreach (var r in s.Rocks)
                    if (r.Left > 0) h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)r.Left << 32) | (uint)r.Total), (SimHash.Bits(r.Angle) << 32) | SimHash.Bits(r.Damage));
            return h;
        }

        internal static void State(in Storm s, Json e) =>
            e.Add("outside", Json.Of(s.Outside)).Add("beyond", SimHash.ToJson(s.Beyond)).Add("landed", Json.Of(s.Landed));
    }
}
