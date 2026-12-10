using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Flight.Sim;
using UnityEngine;

namespace GD.Features.Flight.View
{
    /// <summary>Flight's View: turns every flying ship's model to its heading (between the last two ticks, like BodyViews moves it) and
    /// keeps the camera on the player's ship (docs/design/05-energy-flight.md: fixed north-up, the ship turns freely and stays centred).
    /// The flight itself is never drawn: no destination marker, no course line (docs/design/07-ui-controls.md). Runs after BodyViews.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class FlightView : MonoBehaviour
    {
        /// <summary>The models' nose points along -Z in Unity (glTFast turns the Blender kit's export round), so a heading of north needs
        /// half a turn; Editor/Tests/FlightViewTests proves the stern ends up south.</summary>
        public const float ModelYaw = 180f;

        ViewContext view;

        public static FlightView Start(ViewContext view)
        {
            var self = new GameObject("Flight").AddComponent<FlightView>();
            self.view = view;
            self.LateUpdate();
            return self;
        }

        void LateUpdate()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            var flying = sim.World.Find<Flying>();
            for (int id = 1; flying != null && id < sim.World.NextId; id++)
            {
                if (!flying.Has(id)) continue;
                var model = view.Bodies.Of(id);
                if (!model) continue;
                ref var f = ref flying.Get(id);
                model.rotation = Facing(f.PrevHeading + Steering.Wrap(f.Heading - f.PrevHeading) * view.Driver.Alpha);
            }
            var player = view.Bodies.Of(view.Player);
            if (!player) return;
            if (flying == null || !flying.Has(view.Player)) player.rotation = Facing(Flight.Sim.Flight.North);
            view.Camera.LookAt(player.position);
        }

        /// <summary>The rotation of a model whose nose points at <paramref name="heading"/> (radians from east toward north, the Sim's).</summary>
        public static Quaternion Facing(float heading) => Quaternion.Euler(0f, 90f - heading * Mathf.Rad2Deg + ModelYaw, 0f);
    }
}
