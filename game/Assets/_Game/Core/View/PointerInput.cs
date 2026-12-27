using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Core.View
{
    /// <summary>Point to move (docs/design/07-ui-controls.md), Input System only: mouse, touch and pen as one pointer.
    /// A press that starts on the GUI belongs to the GUI (the one EventSystem, the Debug menu's, says what is under it);
    /// any other press sends <see cref="Commands.MoveTo"/> for the steered ship at once, again whenever the point moves while held
    /// (at most once per tick), and once more on release: a tap flies to the spot, a hold steers.
    /// First a press is offered to the features' <see cref="IPointerClaim"/>s, then to the things that can be picked up (Core's <see cref="Pickup"/>: a click on an ore
    /// rock or a wreck sends <see cref="Pickups.Take"/>); a press they use moves nothing.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PointerInput : MonoBehaviour
    {
        /// <summary>A held pointer that moved less than this (world units) sends nothing new.</summary>
        const float MinMove = 0.05f;
        /// <summary>A second press within this long (seconds) and this close (pixels) of the first is a double tap.</summary>
        const float DoubleTapTime = 0.33f, DoubleTapDistance = 40f;

        TickDriver driver;
        GameCamera view;
        bool held;
        int sentTick = -1, taps;
        float lastPress = -10f;
        Vector2 lastAt;
        readonly List<IPointerClaim> claims = new List<IPointerClaim>();
        Vec2 sent;

        /// <summary>The entity the pointer steers (0 = none).</summary>
        public int Entity { get; set; }

        /// <summary>True when the last press was a finger's, not a mouse's or a pen's: small ships are easier to hit then (<see cref="ClickPick.Finger"/>).</summary>
        public bool Finger { get; private set; }

        /// <summary>A feature's View asks to be offered presses first.</summary>
        public void AddClaim(IPointerClaim claim) => claims.Add(claim);

        /// <summary>The press that is down steers nothing more (the ship it steered was lost: the new one must stay in its dock); the next press does.</summary>
        public void LetGo() => held = owed = false;

        /// <summary>How high things are drawn (data/heights.json): a press lands on the plane of what it points at, so a ship drawn above the rocks is steered and picked where it looks to be.</summary>
        HeightTuning heights;

        public void Init(TickDriver driver, GameCamera view, int entity, HeightTuning heights = null)
        {
            this.heights = heights;
            this.driver = driver;
            this.view = view;
            Entity = entity;
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || driver == null || driver.Sim == null || Entity == 0) return;
            if (view.Zoomer != null && view.Zoomer.Pinching) { held = false; return; }   // two fingers zoom, they steer nothing
            var press = pointer.press;
            var at = pointer.position.ReadValue();
            var fresh = press.wasPressedThisFrame;
            if (fresh) Finger = pointer is Touchscreen;
            if (fresh) held = !OverGui(at) && !Claimed(at);
            if (!held) return;
            var up = press.wasReleasedThisFrame || !press.isPressed;
            if (view.ToPlane(at, out var point, heights?.Player ?? 0f)) Steer(point, fresh, up);
            if (up) held = false;
        }

        bool owed;   // the pointer was held while the ship's helm was taken: it steers as soon as the helm is back

        /// <summary>One look at a held press that lands on <paramref name="point"/> of the plane: a fresh one and a moved one send the move order. While the ship's helm is taken (Core's <see cref="Helm"/>) nothing is sent.</summary>
        public void Steer(Vec2 point, bool fresh, bool up)
        {
            if (driver.Sim.World.Helms.Has(Entity)) { owed = !up; return; }
            var moved = (point - sent).Length >= MinMove;
            if (fresh || (owed && !up) || (up && moved) || (moved && driver.Sim.Tick != sentTick)) Send(point);
            owed = false;
        }

        /// <summary>A new press: counts the taps, then offers it to the claims and the pickups.</summary>
        bool Claimed(Vector2 at)
        {
            taps = Time.unscaledTime - lastPress <= DoubleTapTime && (at - lastAt).magnitude <= DoubleTapDistance ? taps + 1 : 1;
            lastPress = Time.unscaledTime; lastAt = at;
            if (!view.ToPlane(at, out var plane, heights?.Npc ?? 0f)) return false;   // the claims are about ships: the pilots fly at their own height
            foreach (var claim in claims) if (claim.Claim(at, plane, taps)) return true;
            return view.ToPlane(at, out var ground, heights?.Rock ?? 0f) && PickUp(ground);
        }

        bool PickUp(Vec2 plane)
        {
            var world = driver.Sim.World;
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Pickups.Has(id) || !world.Bodies.Has(id) || world.Pickups.Get(id).Taken != 0) continue;
                if (ClickPick.Nearer(plane, world.Bodies.Get(id).Pos, world.Pickups.Get(id).Radius, bestDistance, out var d)) { best = id; bestDistance = d; }
            }
            if (best == 0) return false;
            driver.Sim.Send(new Command(Pickups.Take, best));
            return true;
        }

        void Send(Vec2 point)
        {
            driver.Sim.Send(new Command(Commands.MoveTo, Entity, point));
            sent = point;
            sentTick = driver.Sim.Tick;
        }

        static bool OverGui(Vector2 at) => GuiHits.Over(at);
    }
}
