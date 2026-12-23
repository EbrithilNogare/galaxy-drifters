using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Jump.Sim;
using UnityEngine.InputSystem;

namespace GD.Features.Jump.View
{
    /// <summary>What the jump View tells the rest of the GUI (the Map draws it without knowing this feature), and the keyboard's J.</summary>
    public sealed partial class JumpView
    {
        void Tell(HudSlots hud)
        {
            hud.JumpNote = (sim, player, system) => JumpFeature.Of(sim) is { } j ? j.WhyNot(sim.World, player, system) : tuning.NoDrive;
            hud.JumpCourse = (sim, player, system) => JumpFeature.Of(sim)?.CourseTo(sim.World, player, system);
            hud.JumpArcs = sim => JumpFeature.Of(sim) is { } j ? Array.ConvertAll(j.Gates, g => new ArcSketch(g.Name, g.Degrees, j.Tuning.ArcDegrees, j.Tuning.RingStart)) : null;
            hud.FarJump = (sim, player) => JumpFeature.Of(sim)?.FarTarget(sim.World, player);
            hud.FarPress = () => view.Driver.Sim?.Send(new Command(JumpFeature.Earth, view.Player));
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.jKey.wasPressedThisFrame) PressKey();
            Refresh();
        }

        /// <summary>The keyboard's J: a press of the Jump key (start the charge, or stop it), while that key shows and no screen or flight is over it.</summary>
        public void PressKey()
        {
            if (Key && view.Hud.HeaderBand == null && Flight == null) Key.Button.onClick.Invoke();
        }
    }
}
