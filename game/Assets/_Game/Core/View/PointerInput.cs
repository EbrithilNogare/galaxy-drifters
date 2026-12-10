using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GD.Core.View
{
    /// <summary>Point to move (docs/design/07-ui-controls.md), Input System only: mouse, touch and pen as one pointer.
    /// A press that starts on the GUI belongs to the GUI (the one EventSystem, the Debug menu's, says what is under it);
    /// any other press sends <see cref="Commands.MoveTo"/> for the steered ship at once, again whenever the point moves while held
    /// (at most once per tick), and once more on release: a tap flies to the spot, a hold steers.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PointerInput : MonoBehaviour
    {
        /// <summary>A held pointer that moved less than this (world units) sends nothing new.</summary>
        const float MinMove = 0.05f;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        TickDriver driver;
        GameCamera view;
        bool held;
        int sentTick = -1;
        Vec2 sent;

        /// <summary>The entity the pointer steers (0 = none).</summary>
        public int Entity { get; set; }

        public void Init(TickDriver driver, GameCamera view, int entity)
        {
            this.driver = driver;
            this.view = view;
            Entity = entity;
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || driver == null || driver.Sim == null || Entity == 0) return;
            var press = pointer.press;
            var at = pointer.position.ReadValue();
            var fresh = press.wasPressedThisFrame;
            if (fresh) held = !OverGui(at);
            if (!held) return;
            var up = press.wasReleasedThisFrame || !press.isPressed;
            if (view.ToPlane(at, out var point))
            {
                var moved = (point - sent).Length >= MinMove;
                if (fresh || (up && moved) || (moved && driver.Sim.Tick != sentTick)) Send(point);
            }
            if (up) held = false;
        }

        void Send(Vec2 point)
        {
            driver.Sim.Send(new Command(Commands.MoveTo, Entity, point));
            sent = point;
            sentTick = driver.Sim.Tick;
        }

        bool OverGui(Vector2 at)
        {
            var events = EventSystem.current;
            if (!events) return false;
            hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = at }, hits);
            return hits.Count > 0;
        }
    }
}
