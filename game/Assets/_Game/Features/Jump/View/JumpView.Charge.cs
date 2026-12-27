using GD.Core.Sim;
using GD.Features.Jump.Sim;
using UnityEngine;

namespace GD.Features.Jump.View
{
    /// <summary>The countdown of a charge: the light in the world (<see cref="JumpCharge"/>) and the panel's number, which swells with every second. A black hole's crossing has neither.</summary>
    public sealed partial class JumpView
    {
        JumpCharge charge;
        RectTransform count;
        int chargeJumps;
        bool chargeFar;
        float chargeHeading;

        /// <summary>The charge's light in the world, null before the first charge.</summary>
        public JumpCharge Charge => charge;
        /// <summary>The panel's big number while it counts, else null.</summary>
        public RectTransform Count => count ? count : null;

        void CountDown(in JumpDrive state, JumpSystem jumps, float dt)
        {
            if (state.Charging && !state.Holing)
            {
                float total = jumps.ChargeTicksOf(view.Driver.Sim.World, view.Player), done = Mathf.Max(0f, state.Charge - 1f + view.Driver.Alpha);   // between the last two ticks, as the ship is drawn
                var number = Mathf.CeilToInt((total - state.Charge) / Simulation.TickRate);
                var since = Mathf.Max(0f, number - (total - done) / Simulation.TickRate);
                charge ??= new JumpCharge(transform);
                if (charge.Now != JumpCharge.Phase.Charging) { charge.Begin(ShipLength()); chargeJumps = state.Jumps; }
                chargeFar = state.Far;
                chargeHeading = HeadingOf(state, jumps);
                charge.Grow(done / total, number, since);
                if (count) count.localScale = Vector3.one * (1f + .6f * JumpCharge.Beat(number, since));
            }
            else if (charge != null)
            {
                if (state.Jumps != chargeJumps) charge.Leave(); else charge.Cancel();   // only a charge that still grows hears it
            }
            charge?.Pass(Mathf.Min(dt, JumpFlight.LongestFrame));
        }

        void LateUpdate() => Draw();

        /// <summary>The light where the ship is drawn in this frame, after the features that put it there (tests and pictures call it).</summary>
        public void Draw()
        {
            if (charge == null || charge.Now == JumpCharge.Phase.Off) return;
            var ship = view.Bodies.Of(view.Player);
            if (!ship) { if (charge.Now == JumpCharge.Phase.Charging) charge.Hide(); else charge.Draw(charge.Centre, charge.Way, charge.Way); return; }
            var nose = -ship.forward;   // the models' nose points along -Z (SimSpace.ModelYaw)
            charge.Draw(ship.position, nose, chargeFar ? nose : new Vector3(Mathf.Cos(chargeHeading), 0f, Mathf.Sin(chargeHeading)));
        }
    }
}
