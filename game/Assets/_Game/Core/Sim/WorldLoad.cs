using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The Debug menu's performance test (Settings → Debug → Load test): a command that asks every feature that fills the world (Mining's ore field, Sol's pilots and traffic) to make it
    /// <see cref="Command.Point"/>.X times as full as the normal world, with its own spawners, and the search that finds how much the game can carry. Core owns only the shared name, the numbers
    /// and the search; each feature scales what it spawns and knows nothing of the others. What is spawned is debug-only: it is never saved and gives no XP, loot or achievement.</summary>
    public static class WorldLoad
    {
        /// <summary>Debug tool: <see cref="Command.Point"/>.X = how many times the normal world (1 = the normal world, nothing extra; more makes extra of everything, less than 1 counts as 1). Entity = the ship.</summary>
        public const string Name = "debug.load";

        /// <summary>The factor a <see cref="Command"/> asks for (never below 1).</summary>
        public static float Factor(in Command c) => c.Point.X > 1f ? c.Point.X : 1f;

        /// <summary>How many things a feature makes or removes in one tick while it catches up with the factor (the load builds up over a few seconds instead of one long frame).</summary>
        public const int PerTick = 24;
    }

    /// <summary>The numbers of the load test, data/loadtest.json (one entry, "default"). Every <see cref="IntervalSeconds"/> the test judges the frame rate (measured over the last part of the interval, after <see cref="WarmupSeconds"/> in which the new load is still being made): at or above <see cref="TargetFps"/> × <see cref="Tolerance"/> it multiplies the load by the step, below it divides;
    /// the step starts at <see cref="StartStep"/> and becomes its square root each time the direction turns, and the test settles once it is under <see cref="MinStep"/>. The load never goes over <see cref="MaxFactor"/>.</summary>
    public sealed class LoadTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float IntervalSeconds { get; }
        public float WarmupSeconds { get; }
        public float TargetFps { get; }
        /// <summary>The share of the target that still counts as holding it: a browser caps the frame rate at the display's, so a screen at 60 Hz measures 59.9 or 58 and "above 60" would be noise.</summary>
        public float Tolerance { get; }
        public float MaxFactor { get; }
        public float StartStep { get; }
        public float MinStep { get; }

        public LoadTuning(Fields f)
        {
            Id = f.String("id"); IntervalSeconds = f.Float("intervalSeconds"); WarmupSeconds = f.Float("warmupSeconds"); TargetFps = f.Float("targetFps"); Tolerance = f.Float("tolerance"); MaxFactor = f.Float("maxFactor"); StartStep = f.Float("startStep"); MinStep = f.Float("minStep");
            if (!(IntervalSeconds >= 1 && IntervalSeconds <= 30)) throw f.Bad("intervalSeconds", $"is {IntervalSeconds}, must be 1 to 30");
            if (!(WarmupSeconds >= 0 && WarmupSeconds <= IntervalSeconds - 0.5f)) throw f.Bad("warmupSeconds", $"is {WarmupSeconds}, must be 0 to the interval less half a second");
            if (!(TargetFps >= 10 && TargetFps <= 240)) throw f.Bad("targetFps", $"is {TargetFps}, must be 10 to 240");
            if (!(Tolerance >= 0.5f && Tolerance <= 1f)) throw f.Bad("tolerance", $"is {Tolerance}, must be 0.5 to 1");
            if (!(MaxFactor >= 2 && MaxFactor <= 1000)) throw f.Bad("maxFactor", $"is {MaxFactor}, must be 2 to 1000");
            if (!(StartStep > 1 && StartStep <= 4)) throw f.Bad("startStep", $"is {StartStep}, must be above 1 and at most 4");
            if (!(MinStep > 1 && MinStep < StartStep)) throw f.Bad("minStep", $"is {MinStep}, must be above 1 and below startStep");
        }

        public static Topic<LoadTuning> Topic() => new Topic<LoadTuning>("loadtest", f => new LoadTuning(f));

        public static LoadTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "loadtest.json: no entry \"default\"" });
        }
    }

    /// <summary>The search of the load test, plain C# so it is tested without the engine: start at the normal world (1), judge the frame rate now and then (<see cref="Judge"/>), multiply the load while it holds the target
    /// and divide it while it does not, narrowing the step whenever the direction turns, until the step is under the minimum: then it <see cref="Settled"/> on the largest factor that held the target.
    /// It also stops at the maximum (the game held it all) and at 1 (even the normal world is below the target).</summary>
    public sealed class LoadSearch
    {
        readonly float target, max, minStep;   // target: the lowest frame rate that holds (the data's target × tolerance)
        float step, best = 1f;
        int last;

        public LoadSearch(LoadTuning t) { target = t.TargetFps * t.Tolerance; max = t.MaxFactor; minStep = t.MinStep; step = t.StartStep; Factor = 1f; }

        /// <summary>How many times the normal world the test asks for now.</summary>
        public float Factor { get; private set; }
        public bool Settled { get; private set; }
        /// <summary>The largest factor that has held the target so far (1 when none yet).</summary>
        public float Best => best;
        public float Step => step;

        /// <summary>True when this frame rate holds the target (at least the target times the tolerance).</summary>
        public bool Holds(float fps) => fps >= target;

        /// <summary>The frame rate measured over the last interval, with <see cref="Factor"/> in place: returns the factor to ask for next.</summary>
        public float Judge(float fps)
        {
            if (Settled) return Factor;
            var up = Holds(fps);
            if (up && Factor > best) best = Factor;
            var dir = up ? 1 : -1;
            if (last != 0 && dir != last) step = (float)System.Math.Sqrt(step);
            last = dir;
            if (step < minStep) { Settled = true; Factor = best; return Factor; }
            if (up && Factor >= max) { Settled = true; Factor = max; return Factor; }
            if (!up && Factor <= 1f) { Settled = true; Factor = 1f; return Factor; }
            Factor = up ? System.Math.Min(max, Factor * step) : System.Math.Max(1f, Factor / step);
            return Factor;
        }
    }
}
