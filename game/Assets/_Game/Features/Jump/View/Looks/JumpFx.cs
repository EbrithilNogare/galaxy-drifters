using GD.UI;
using UnityEngine;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>The colours of a look: the hologram's cyan and white for a jump, violet and amber for a crossing (<c>strength</c> 0 to 1 slides from one to the other).</summary>
    public readonly struct Tint
    {
        public readonly Color32 Main, Hot, Dark, Cover, Accent;

        public Tint(float strength)
        {
            Main = Color32.Lerp(Palette.Holo, Palette.Lode, strength);
            Hot = Color32.Lerp(Palette.White, Palette.AmberInk, strength);
            Accent = Color32.Lerp(Palette.Ink, Palette.Amber, strength);
            Dark = Color32.Lerp(new Color32(5, 18, 28, 255), new Color32(16, 6, 30, 255), strength);
            Cover = Color32.Lerp(new Color32(232, 251, 255, 255), new Color32(244, 232, 255, 255), strength);
        }
    }

    /// <summary>One look of the jump: a picture that is a pure function of how far the jump has come (<c>p</c>, 0 to 1), drawn into a <see cref="JumpBuffer"/> over the world. Nothing shows at p = 0 and the whole screen is covered at p = 1
    /// (<see cref="Cover"/>), so the next system is built under it; the arrival then fades from covered to clear (<c>arrive</c>, 0 to 1). <c>strength</c> (0 a jump, 1 a crossing) makes it heavier, warmer and violet.
    /// Random parts come from the seed alone, so the same p draws the same picture. Looks live in this folder; one is added by a class here and a line in <see cref="JumpLooks.Make"/>.</summary>
    public abstract class JumpFx
    {
        /// <summary>The way the ship flies, in radians (0 = to the right, up is positive): the looks that run along it use it.</summary>
        public float Heading;
        protected readonly uint Seed;

        protected JumpFx(uint seed) { Seed = seed == 0 ? 1u : seed; }

        public abstract string Name { get; }

        /// <summary>Whether the screen is fully covered at this progress (nothing of the old system shows).</summary>
        public virtual bool Cover(float p) => p >= 1f;

        /// <summary>True when the look draws its own arrival (else the covered picture fades out).</summary>
        protected virtual bool OwnArrival => false;

        /// <summary>The picture at progress <paramref name="p"/> (nothing at 0, covered at 1); while <paramref name="arrive"/> is above 0 the arrival: p is 1 then.</summary>
        public void Draw(JumpBuffer b, float p, float arrive, float strength)
        {
            b.Clear();
            p = Mathf.Clamp01(p); arrive = Mathf.Clamp01(arrive); strength = Mathf.Clamp01(strength);
            if (p <= 0f) return;
            Paint(b, p, arrive, strength, new Tint(strength));
            if (arrive > 0f && !OwnArrival) b.Fade(1f - Smooth(arrive));
        }

        protected abstract void Paint(JumpBuffer b, float p, float arrive, float strength, Tint tint);

        public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        public static float Frac(float x) => x - Mathf.Floor(x);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>The next number of a seeded run, 0 up to 1 (xorshift).</summary>
        protected static float Next(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / 16777216f;
        }

        /// <summary>The same number for the same key, 0 up to 1.</summary>
        protected static float Hash(uint key, uint seed)
        {
            var h = key * 747796405u + seed * 2891336453u + 1u;
            h = ((h >> (int)((h >> 28) + 4u)) ^ h) * 277803737u;
            h = (h >> 22) ^ h;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    /// <summary>The looks to choose from (data/jump.json: <c>lookJump</c>, <c>lookCross</c>); "flash" is the plain white-out the game has (no <see cref="JumpFx"/>).</summary>
    public static class JumpLooks
    {
        public const string Flash = "flash";
        public static readonly string[] Names = { "streaks", "rings", "fold", "lane", "pixels", "pulse" };

        /// <summary>Whether the game has a look of that name ("flash" and unknown names: no).</summary>
        public static bool Has(string name) => System.Array.IndexOf(Names, name) >= 0;

        /// <summary>The look of that name, or null for "flash" (and any name the game does not know).</summary>
        public static JumpFx Make(string name, uint seed = 7u) => name switch
        {
            "streaks" => new StreaksFx(seed),
            "rings" => new RingsFx(seed),
            "fold" => new FoldFx(seed),
            "lane" => new LaneFx(seed),
            "pixels" => new PixelsFx(seed),
            "pulse" => new PulseFx(seed),
            _ => null,
        };
    }
}
