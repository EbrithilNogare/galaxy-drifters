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
        bool waits;   // the ship was lost with keys down: they steer nothing until all are let go, or the new ship would leave its dock

        public static FlightKeys Start(ViewContext view, FlightTuning tuning)
        {
            var self = new GameObject("Flight keys").AddComponent<FlightKeys>();
            self.view = view;
            self.steer = new KeySteer(tuning);
            view.Loss.Happened += _ => self.waits = true;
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
            if (view.Loss.Open) waits = true;   // a key pressed during the explosion only ends it
            if (waits) { waits = view.Loss.Open || x != 0 || y != 0; x = y = 0; }
            var body = sim.World.Bodies.Get(view.Player);
            if (sim.World.Helms.Has(view.Player)) { steer.Forget(); return; }   // the helm is taken: a key still held steers as soon as it is back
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
