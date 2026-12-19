using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Steps the Sim at its fixed 30 Hz from Unity's frame loop and says how far the frame is between the last two
    /// ticks (<see cref="Alpha"/>), so views draw between <see cref="Body.Prev"/> and <see cref="Body.Pos"/>.
    /// Runs after the input (which queues commands for the next tick) and before the views (LateUpdate).
    /// <see cref="Freeze"/> stops the clock: then only <see cref="Step"/> moves the Sim (the TestBridge, tests).</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TickDriver : MonoBehaviour
    {
        /// <summary>A slow frame catches up at most this many ticks; the rest of the backlog is dropped (the game slows down
        /// rather than freezing in a spiral of ever longer frames).</summary>
        public const int MaxTicksPerFrame = 5;

        float carry;

        public Simulation Sim { get; private set; }
        /// <summary>0 = draw the previous tick's state, 1 = the last tick's.</summary>
        public float Alpha { get; private set; } = 1f;
        public bool Frozen { get; private set; }

        public void Run(Simulation sim)
        {
            Sim = sim;
            carry = 0f;
            Alpha = 1f;
        }

        /// <summary>Stops the clock for good: time moves only by <see cref="Step"/>, and views draw the last tick. A freeze from inside a tick (a <see cref="Ticked"/> listener: a jump is done) also ends the frame's catching up.</summary>
        public void Freeze()
        {
            Frozen = true;
            Alpha = 1f;
        }

        /// <summary>Starts the clock again after a <see cref="Freeze"/> that led nowhere (a jump whose next system could not be built), from now: the time it stood still is not caught up.</summary>
        public void Thaw()
        {
            Frozen = false;
            carry = 0f;
        }

        /// <summary>After each tick this driver runs, with the Sim that ran it: a View that shows a Sim event (a pickup refused) catches it here, as events last one tick and a frame may run several.</summary>
        public event System.Action<Simulation> Ticked;

        /// <summary>Once every frame, after the ticks that frame ran (none while frozen), with the Sim: a View that must see a Sim stepped by hand (a scenario run jumps many ticks at once and fires no <see cref="Ticked"/>) reads the last tick's events here.</summary>
        public event System.Action<Simulation> Framed;

        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++) { Sim.Step(); Ticked?.Invoke(Sim); }
            Alpha = 1f;
        }

        void Update()
        {
            Advance(Time.deltaTime);
            if (Sim != null) Framed?.Invoke(Sim);
        }

        /// <summary>Lets <paramref name="seconds"/> of time pass: runs the ticks that are due (at most <see cref="MaxTicksPerFrame"/>),
        /// keeps the rest for the next frame and sets <see cref="Alpha"/>. Returns the ticks run (none while frozen).</summary>
        public int Advance(float seconds)
        {
            if (Sim == null || Frozen) return 0;
            carry += seconds;
            var ticks = 0;
            while (!Frozen && carry >= Simulation.Dt && ticks < MaxTicksPerFrame)
            {
                Sim.Step();
                Ticked?.Invoke(Sim);
                carry -= Simulation.Dt;
                ticks++;
            }
            if (Frozen) { Alpha = 1f; return ticks; }   // frozen by a tick's listener: the views draw that tick
            if (carry >= Simulation.Dt) carry %= Simulation.Dt;
            Alpha = Mathf.Clamp(carry / Simulation.Dt, 0f, 0.9999f);
            return ticks;
        }
    }
}
