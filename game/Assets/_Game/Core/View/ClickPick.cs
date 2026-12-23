using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What a click or a tap lands on, for everything that can be picked (ships, and the things that can be picked up): the nearest whose edge is within <see cref="Slack"/>.</summary>
    public static class ClickPick
    {
        /// <summary>A click this far (cells) outside a ship or a thing still hits it: fingers are not exact.</summary>
        public const float Slack = 1.5f;

        /// <summary>Whether the click at <paramref name="at"/> takes the thing at <paramref name="pos"/> over the best so far: its edge is within <see cref="Slack"/> and nearer than <paramref name="best"/>. <paramref name="edge"/> is the distance to its edge.</summary>
        public static bool Nearer(Vec2 at, Vec2 pos, float radius, float best, out float edge)
        {
            edge = (pos - at).Length - radius;
            return edge <= Slack && edge < best;
        }

        /// <summary>A ship's size on the plane for clicks (Combat's shields too): half its widest side and a tenth, at least 2 cells. How far its label stands is another size (<see cref="ShipLabels.RadiusOf"/>).</summary>
        public static float RadiusOf(Transform model)
        {
            var e = ModelParts.BoundsOf(model.gameObject).extents;
            return Mathf.Max(2f, Mathf.Max(e.x, e.z) * 1.1f);
        }
    }
}
