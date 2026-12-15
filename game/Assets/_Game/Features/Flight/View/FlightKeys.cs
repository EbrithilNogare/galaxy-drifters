using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Flight.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GD.Features.Flight.View
{
    /// <summary>WASD flying on a desktop (decisions 2026-12-15; docs/design/07-ui-controls.md): W flies up the screen, A left, S down, D right, two keys a diagonal. It only reads the keyboard and sends what <see cref="KeySteer"/>
    /// says, which is Core's move command, the one point to move sends (so the Sim has no idea where a move came from, and any key replaces a tap's target). Let go of every key and the ship coasts to a stop. Ignored while a text
    /// field has the keys (the account forms), which counts as letting go. Part of the Flight feature: <see cref="FlightView.Start"/> makes it, so removing Flight removes it. Runs before the tick driver so the command is the next tick's.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class FlightKeys : MonoBehaviour
    {
        ViewContext view;
        KeySteer steer;

        public static FlightKeys Start(ViewContext view, FlightTuning tuning)
        {
            var self = new GameObject("Flight keys").AddComponent<FlightKeys>();
            self.view = view;
            self.steer = new KeySteer(tuning);
            return self;
        }

        void Update()
        {
            var sim = view.Driver.Sim;
            var keys = Keyboard.current;
            if (sim == null || keys == null || !sim.World.Bodies.Has(view.Player)) return;
            int x = 0, y = 0;
            if (!Typing())
            {
                if (keys.dKey.isPressed) x++;
                if (keys.aKey.isPressed) x--;
                if (keys.wKey.isPressed) y++;
                if (keys.sKey.isPressed) y--;
            }
            var body = sim.World.Bodies.Get(view.Player);
            if (steer.Step(x, y, body.Pos, body.Vel, out var point)) sim.Send(new Command(Commands.MoveTo, view.Player, point));
        }

        /// <summary>True while a text field of the GUI has the keyboard (typing a nickname must not fly the ship).</summary>
        static bool Typing()
        {
            var events = EventSystem.current;
            var selected = events ? events.currentSelectedGameObject : null;
            return selected && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }
    }
}
