using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Combat.View
{
    /// <summary>The explosion of the player's lost ship (docs/design/04-combat-death.md → Ship loss). The Sim has put the free ship at the station in the very tick of the loss; the View keeps the camera at the place for
    /// <see cref="CombatTuning.ExplosionSeconds"/> (data/combat.json, 0: none) while a copy of the lost ship's model (<see cref="ShipBreakup"/>) comes apart in a flash, sparks and chips (<see cref="Effects.Explode"/>). It listens to
    /// <see cref="ShipLoss.Happened"/> and holds the loss until it is over, then lets the camera go back to the ship: whoever goes on from the loss (the Garage opens) listens to <see cref="ShipLoss.Settled"/> and
    /// is not named here. Timed by the Sim's ticks like every effect here (a stopped clock stops it; a Sim that is replaced ends it). A press on the world or a key ends it (a press in its first <see cref="SkipAfter"/> seconds is only taken: the player was
    /// pressing already), and the press moves nothing.</summary>
    public sealed partial class CombatView
    {
        /// <summary>A press this many seconds into the explosion or later ends it.</summary>
        public const float SkipAfter = 0.5f;
        /// <summary>The small bursts inside the ship, as shares of the explosion's length.</summary>
        static readonly float[] Pops = { 0.08f, 0.2f, 0.34f, 0.5f };

        ShipBreakup breakup;
        Simulation breakSim;
        float breakStart, explosionSeconds;   // the loss tick (ticks), the explosion's length (seconds)
        int pops;
        bool holding;

        /// <summary>The explosion is on (the tests read it).</summary>
        public bool Exploding => breakup != null;
        public ShipBreakup Breakup => breakup;

        void StartBreakup()
        {
            explosionSeconds = CombatTuning.Of(view.Data).ExplosionSeconds;
            view.Loss.Happened += Explain;
            view.Loss.Happened += Explode;
            view.Loss.Cancelled += Abandon;
        }

        void OnDestroy()
        {
            if (view == null) return;
            if (view.Driver) { view.Driver.Ticked -= Looted; view.Driver.Ticked -= LanceBurnt; view.Driver.Ticked -= Burst; }
            view.Loss.Happened -= Explain;
            view.Loss.Happened -= Explode;
            view.Loss.Cancelled -= Abandon;
            breakup?.Destroy();
            StopBlasts();
            if (holding && view.Camera) view.Camera.Release();
        }

        void Explode(LostShip lost)
        {
            if (explosionSeconds <= 0f || !lost.Model) return;   // no explosion: the loss settles at once
            breakup?.Destroy();   // a second loss during the first: it bursts again, from where it is
            breakup = ShipBreakup.Of(lost.Model, transform);
            breakSim = view.Driver.Sim; breakStart = lost.Tick; pops = 0;
            view.Camera.Hold(SimSpace.ToWorld(lost.At));
            effects.Explode(breakup.Middle, breakup.Radius, lost.Tick / (float)Simulation.TickRate);
            if (!holding) { holding = true; view.Loss.Hold(); }
        }

        /// <summary>One frame of the explosion: the pieces, the small bursts, and its end.</summary>
        void PlayBreakup(Simulation sim, float now)
        {
            if (breakup == null) return;
            var age = (now - breakStart) / Simulation.TickRate;
            if (sim != breakSim || age < 0f) { view.Loss.Cancel(); if (breakup != null) Abandon(); return; }   // the game under it was replaced or went back: no loss to settle
            if (age >= explosionSeconds) { End(); return; }
            var u = age / explosionSeconds;
            breakup.Pose(u);
            while (pops < Pops.Length && u >= Pops[pops])
            {
                effects.Pop(breakup.PopAt(pops), breakup.Radius, breakStart / Simulation.TickRate + Pops[pops] * explosionSeconds);
                pops++;
            }
        }

        /// <summary>The explosion is over, or ended by a press: the pieces go, the camera goes back to the ship, and the loss is no longer held.</summary>
        void End()
        {
            breakup?.Destroy();
            breakup = null;
            view.Camera.Release();
            var ship = view.Bodies.Of(view.Player);
            if (ship) view.Camera.LookAt(ship.position);
            if (!holding) return;
            holding = false;
            view.Loss.Release();
        }

        /// <summary>The Sim was replaced under the show (a reload): it ends where it stands, and nobody is told the loss settled.</summary>
        void Abandon()
        {
            holding = false;
            End();
        }

        /// <summary>A press on the world while it explodes is taken (it moves nothing); one after <see cref="SkipAfter"/> seconds ends it.</summary>
        bool Press()
        {
            var sim = view.Driver.Sim;
            if (sim != null && (sim.Tick + view.Driver.Alpha - breakStart) / Simulation.TickRate >= SkipAfter) End();
            return true;
        }

        /// <summary>A key pressed this frame ends the explosion like a press does (<see cref="Press"/>).</summary>
        void Update()
        {
            if (breakup != null && Keyboard.current is { } keys && keys.anyKey.wasPressedThisFrame) Press();
        }
    }
}
