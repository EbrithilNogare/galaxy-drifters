using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What a click or a tap lands on. A thing that can be picked up: the nearest whose edge is within <see cref="Slack"/>. A ship: its own shape (<see cref="TapShape"/>), a small one a little wider for a finger (<see cref="Finger"/>).</summary>
    public static class ClickPick
    {
        /// <summary>A click this far (cells) outside a thing still hits it: fingers are not exact.</summary>
        public const float Slack = 1.5f;

        /// <summary>Whether the click at <paramref name="at"/> takes the thing at <paramref name="pos"/> over the best so far: its edge is within <see cref="Slack"/> and nearer than <paramref name="best"/>. <paramref name="edge"/> is the distance to its edge.</summary>
        public static bool Nearer(Vec2 at, Vec2 pos, float radius, float best, out float edge)
        {
            edge = (pos - at).Length - radius;
            return edge <= Slack && edge < best;
        }

        /// <summary>A finger takes a ship that looks at least this wide, as a share of the screen's height (24 of a phone's 390 points): the shape of a smaller one is widened to it.</summary>
        public const float FingerShare = 0.06f;

        /// <summary>How far (cells) a finger may miss the sides of a ship <paramref name="narrow"/> cells wide that <paramref name="camera"/> sees at <paramref name="at"/>.</summary>
        public static float Finger(Camera camera, Vector3 at, float narrow)
        {
            var depth = Vector3.Dot(at - camera.transform.position, camera.transform.forward);
            return Mathf.Max(0f, (FingerShare * 2f * depth * Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) - narrow) * .5f);
        }

        /// <summary>A ship's size on the plane for Combat's shields: half its widest side and a tenth, at least 2 cells. How far its label stands is another size (<see cref="ShipLabels.RadiusOf"/>).</summary>
        public static float RadiusOf(Transform model)
        {
            var e = ModelParts.BoundsOf(model.gameObject).extents;
            return Mathf.Max(2f, Mathf.Max(e.x, e.z) * 1.1f);
        }
    }
}
