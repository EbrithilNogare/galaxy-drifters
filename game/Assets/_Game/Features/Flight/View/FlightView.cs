using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Flight.Sim;
using UnityEngine;

namespace GD.Features.Flight.View
{
    /// <summary>Flight's View: turns every flying ship's model to its heading (between the last two ticks, like BodyViews moves it) and
    /// keeps the camera on the player's ship (docs/design/05-energy-flight.md: fixed north-up, the ship turns freely and stays centred).
    /// The flight itself is never drawn in the flight view: no destination marker, no course line (docs/design/07-ui-controls.md); it tells the HUD where the player flies (HudSlots.Course), for the Map. Runs after BodyViews.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class FlightView : MonoBehaviour
    {
        /// <summary>Half a turn: <see cref="SimSpace.ModelYaw"/>; this feature's tests prove the stern ends up south.</summary>
        public const float ModelYaw = SimSpace.ModelYaw;

        /// <summary>How fast the fire grows and shrinks, in thrust per second (from nothing to flat out in a quarter of a second).</summary>
        const float FireRate = 4f;

        ViewContext view;
        float approach = 1f;
        ShipSpeeds speeds;
        NoEngineLine line;
        /// <summary>The player's refused move orders seen so far, and the tick until which the "no engine" line shows (data/flight.json noticeSeconds).</summary>
        int seenRefused;
        long noticeUntil;
        float noticeTicks;

        /// <summary>Whether the "No engine fitted" line shows (the tests read it).</summary>
        public bool NoticeShown => line != null && line.Shown;
        public int NoticeTicks => (int)noticeTicks;

        public static FlightView Start(ViewContext view)
        {
            var self = new GameObject("Flight").AddComponent<FlightView>();
            self.view = view;
            self.speeds = new ShipSpeeds(view.Data);
            self.line = NoEngineLine.Create(view.Hud, self.transform);
            FlightTuning tuning = null;
            foreach (var t in view.Data.Get(FlightTuning.Topic()))
                if (t.Id == FlightTuning.Default) { self.approach = t.Approach; tuning = t; self.noticeTicks = t.NoticeSeconds * Simulation.TickRate; }
            if (tuning != null) FlightKeys.Start(view, tuning).transform.SetParent(self.transform, false);
            view.Hud.Course = (sim, id) => sim.World.Find<Flying>() is { } f && f.Has(id) && f.Get(id).Going ? f.Get(id).Dest : (Vec2?)null;   // the Map draws the course
            self.LateUpdate();
            return self;
        }

        /// <summary>The fire for a ship <paramref name="distance"/> from where it flies: the speed its engines want, with the top speed times <paramref name="factor"/> (<see cref="Steering.SpeedFactor"/>),
        /// over the top speed of a normal place, 0 to 1: where a system slows the ship, its fire is smaller too.</summary>
        public static float Fire(float top, float factor, float distance, float approach) =>
            top > 0f ? Mathf.Clamp01(Steering.WantedSpeed(top * factor, distance, approach) / top) : 0f;

        /// <summary>How hard the engines work, 0 to 1 (<see cref="Fire"/>),
        /// and 0 when the ship has nowhere to go. The fire of <see cref="Exhaust"/> follows it.</summary>
        float Wanted(World world, int id, in Flying f)
        {
            if (!f.Going || !world.Bodies.Has(id) || !world.Ships.Has(id)) return 0f;
            var speed = world.Stats.Has(id) ? world.Stats.Get(id).Speed : speeds.Pixels(world.Ships.Get(id).Class);
            var top = Ships.Cells(speed);
            var distance = (f.Dest - world.Bodies.Get(id).Pos).Length;
            return Fire(top, Steering.SpeedFactor(world, id), distance, approach);
        }

        /// <summary>The pictures of the editor run no LateUpdate: they call this.</summary>
        public void Draw() => LateUpdate();

        void LateUpdate()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var flying = sim.World.Find<Flying>();
            var refused = flying != null && flying.Has(view.Player) ? flying.Get(view.Player).Refused : 0;
            if (refused > seenRefused) noticeUntil = sim.Tick + (long)noticeTicks;
            seenRefused = refused;
            line.Show(sim.Tick < noticeUntil);
            for (int id = 1; flying != null && id < sim.World.NextId; id++)
            {
                if (!flying.Has(id)) continue;
                var model = view.Bodies.Of(id);
                if (!model) continue;
                ref var f = ref flying.Get(id);
                model.rotation = SimSpace.Facing(f.PrevHeading, f.Heading, view.Driver.Alpha);
                if (model.TryGetComponent<Exhaust>(out var fire)) fire.Thrust = Mathf.MoveTowards(fire.Thrust, Wanted(sim.World, id, f), FireRate * Time.deltaTime);
            }
            var player = view.Bodies.Of(view.Player);
            if (!player) return;
            if (flying == null || !flying.Has(view.Player)) player.rotation = Facing(Heading.North);
            view.Camera.LookAt(player.position);
        }

        /// <summary>The rotation of a model whose nose points at <paramref name="heading"/> (radians from east toward north, the Sim's).</summary>
        public static Quaternion Facing(float heading) => SimSpace.Facing(heading);
    }
}
