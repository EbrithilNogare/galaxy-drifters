using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A ship that flies with its lights off: enemies see it only from <see cref="Seen"/> of the distance they would (1 or no component: its lights are on). Missions writes it for the order that asks for it; Combat obeys it, and the Views draw no engine fire.</summary>
    public struct LightsOut
    {
        public float Seen;

        public static bool Is(World world, int id) => Of(world, id) < 1f;

        /// <summary>The share of their sensors' range from which enemies see that ship.</summary>
        public static float Of(World world, int id) => world.Find<LightsOut>() is { } dark && dark.Has(id) && dark.Get(id).Seen > 0f ? dark.Get(id).Seen : 1f;

        public static ulong Hash(ulong h, in LightsOut l) => l.Seen > 0f ? SimHash.Mix(h, SimHash.Bits(l.Seen)) : h;   // a game with its lights on hashes as before
        public static void State(in LightsOut l, Json e) { if (l.Seen > 0f) e.Add("lightsOut", SimHash.ToJson(l.Seen)); }
    }
}
