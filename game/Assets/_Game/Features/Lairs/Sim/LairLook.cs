using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>The look of every lair, <c>look</c> of data/lairtuning.json: only the View reads it. Lengths are cells, times seconds, colours #rrggbb. How big a mine's warning and blast are drawn is not here: that is what hurts (<see cref="MineField.Blast"/>), as the storm's edge is <see cref="LairPlan.Storm"/>.</summary>
    public sealed class LairLook
    {
        /// <summary>Mines and storms further than this from the camera's middle (from their edge) are not drawn.</summary>
        public float Reach { get; }
        /// <summary>How high above the plane a mine hangs, and how many times its model's size it is drawn.</summary>
        public float MineHeight { get; }
        public float MineSize { get; }
        /// <summary>The lamp's glow (times the model's own) while the mine lies there, and in a blink; the blinks a second when it is armed and at the end of the fuse; the colour of the warning; how long a dead mine takes to go.</summary>
        public float LampDim { get; }
        public float LampLit { get; }
        public float BlinkHz { get; }
        public float BlinkEndHz { get; }
        public string Warn { get; }
        public float FadeSeconds { get; }
        /// <summary>The storm's two sheets: the dark lies this far below the plane, under everything; the thin veil this far above it, just under the ships.</summary>
        public float StormDeep { get; }
        public float StormVeil { get; }
        /// <summary>The storm's deepest dark, its cloud, the lit lip at its edge, the veins that run to its middle.</summary>
        public string StormDark { get; }
        public string StormBody { get; }
        public string StormEdge { get; }
        public string StormVein { get; }
        /// <summary>Cells a second the cloud creeps inward, the seconds from one slow beat to the next, how long it takes to clear when the boss is dead.</summary>
        public float StormDrift { get; }
        public float StormBeat { get; }
        public float StormFade { get; }
        /// <summary>How long a silent boss's glow takes to light when it is hit, and how long the line at the top stays.</summary>
        public float WakeSeconds { get; }
        public float LineSeconds { get; }

        internal LairLook(Fields f)
        {
            Reach = LairPlan.Range(f, "reach", 20f, 1000f);
            MineHeight = LairPlan.Range(f, "mineHeight", 0f, 6f); MineSize = LairPlan.Range(f, "mineSize", 0.2f, 5f);
            LampDim = LairPlan.Range(f, "lampDim", 0f, 5f); LampLit = LairPlan.Range(f, "lampLit", 0f, 20f);
            BlinkHz = LairPlan.Range(f, "blinkHz", 0.5f, 15f); BlinkEndHz = LairPlan.Range(f, "blinkEndHz", 0.5f, 15f);
            Warn = Colour(f, "warn"); FadeSeconds = LairPlan.Range(f, "fadeSeconds", 0f, 20f);
            StormDeep = LairPlan.Range(f, "stormDeep", 0f, 60f); StormVeil = LairPlan.Range(f, "stormVeil", 0f, 6f);
            StormDark = Colour(f, "stormDark"); StormBody = Colour(f, "stormBody"); StormEdge = Colour(f, "stormEdge"); StormVein = Colour(f, "stormVein");
            StormDrift = LairPlan.Range(f, "stormDrift", 0f, 50f); StormBeat = LairPlan.Range(f, "stormBeat", 0.5f, 120f); StormFade = LairPlan.Range(f, "stormFade", 0f, 60f);
            WakeSeconds = LairPlan.Range(f, "wakeSeconds", 0f, 20f); LineSeconds = LairPlan.Range(f, "lineSeconds", 0f, 60f);
        }

        internal static string Colour(Fields f, string name)
        {
            var c = f.String(name);
            return c.Length == 7 && c[0] == '#' && uint.TryParse(c.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out _) ? c : throw f.Bad(name, $"is \"{c}\", must be #rrggbb");
        }
    }
}
