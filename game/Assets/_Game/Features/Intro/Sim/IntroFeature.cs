using GD.Data;

namespace GD.Features.Intro.Sim
{
    /// <summary>The intro film (docs/design/09-world.md; decisions 2026-12-21: the safety film of Earth's Mining Office): data/intro.json holds its shots, in order; its View plays them once on a device's first new game.
    /// Rules and a View only: no system and no component. Its lines in the feature lists are <see cref="Topics"/> (App/Sim) and IntroView.Start (App/View); <see cref="IntroPlan"/> says when it plays, <see cref="FilmClock"/> which shot is on.</summary>
    public static class IntroFeature
    {
        public static Topic[] Topics() => new Topic[] { FilmShot.Topic() };

        /// <summary>A model name of a thing that starts with this is built by the View from boxes, not loaded (<see cref="Props"/> says which).</summary>
        public const string PropPrefix = "prop:";

        /// <summary>The props the View knows: the belly doors with the light inside, the ship's grid of module places, the blinking marker of a tap.</summary>
        public const string Props = "prop:bay prop:grid prop:marker";
    }

    /// <summary>When the film plays, and nothing else: once on a device, on a new game with no save; never for an automatic run (the editor, tests, pictures, a driven browser) unless it asks.</summary>
    public static class IntroPlan
    {
        /// <param name="device">The game keeps its save on this device (not the editor or a test).</param>
        /// <param name="hasSave">There is a save on the device: the game is not new.</param>
        /// <param name="seen">The film has played on this device before.</param>
        /// <param name="automated">A tool drives the game (the editor, batch mode, an automated browser).</param>
        /// <param name="asked">The run asks for the film (the page's address): then it plays whatever the rest says.</param>
        public static bool Plays(bool device, bool hasSave, bool seen, bool automated, bool asked) => asked || (device && !hasSave && !seen && !automated);
    }

    /// <summary>Which shot is on and how far into it, by the seconds that have passed. A skip ends the whole film at once.</summary>
    public sealed class FilmClock
    {
        readonly float[] seconds;

        /// <summary>The shot on now, 0 for the first; the last one once the film is over.</summary>
        public int Shot { get; private set; }
        /// <summary>Seconds since that shot began.</summary>
        public float Time { get; private set; }
        public bool Done { get; private set; }
        public int Shots => seconds.Length;

        public FilmClock(float[] seconds)
        {
            this.seconds = (float[])seconds.Clone();
            Done = seconds.Length == 0;
        }

        public void Advance(float dt)
        {
            if (Done || !(dt > 0f)) return;
            Time += dt;
            while (Time >= seconds[Shot])
            {
                if (Shot == seconds.Length - 1) { Time = seconds[Shot]; Done = true; return; }
                Time -= seconds[Shot];
                Shot++;
            }
        }

        public void Skip() => Done = true;

        /// <summary>A moment of a shot (the editor's pictures).</summary>
        public void Seek(int shot, float time)
        {
            if (seconds.Length == 0) return;
            Shot = shot < 0 ? 0 : shot >= seconds.Length ? seconds.Length - 1 : shot;
            Time = time < 0f ? 0f : time > seconds[Shot] ? seconds[Shot] : time;
            Done = false;
        }
    }
}
