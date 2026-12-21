using GD.Core.View;
using UnityEngine;

namespace GD.Features.Rim.View
{
    /// <summary>Small things both Rim views need: taking a thing out of the scene (at once in the editor's edit mode, whose tests and pictures refuse Destroy; at the end of the frame in play) and how wide a model is.</summary>
    static class Gone
    {
        /// <summary>How many cells across a model is as it stands (the longer side on the plane; 1 for a model with nothing to draw): the stones differ, so a size in cells is divided by this.</summary>
        public static float Width(GameObject model)
        {
            var e = ModelParts.BoundsOf(model).extents;
            var w = 2f * Mathf.Max(e.x, e.z);
            return w > 1e-3f ? w : 1f;
        }

        public static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
