using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Where a beam meets a ship's hull: the line from the gun toward the ship's middle is cast against the boxes of the model's own meshes (each mesh's bounds in its own
    /// frame, so a long hull turned on the plane is met at its real side, not at a circle round it). The web build has no physics, so no colliders: the boxes are read once when
    /// the model is first fought, and a cast allocates nothing. Effect meshes (our own GD/ shaders: the engine fire; not the models' GD/Model) are left out.</summary>
    public sealed class HullHit
    {
        readonly Transform[] parts;
        readonly Bounds[] boxes;

        HullHit(Transform[] parts, Bounds[] boxes) { this.parts = parts; this.boxes = boxes; }

        public int Boxes => boxes.Length;

        public static HullHit Of(GameObject model)
        {
            var parts = new List<Transform>();
            var boxes = new List<Bounds>();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(false))
            {
                var r = f.GetComponent<MeshRenderer>();
                if (!f.sharedMesh || !r || !r.enabled || (r.sharedMaterial && r.sharedMaterial.shader && r.sharedMaterial.shader.name.StartsWith("GD/", System.StringComparison.Ordinal) && r.sharedMaterial.shader.name != WorldLook.ModelShader)) continue;
                parts.Add(f.transform);
                boxes.Add(f.sharedMesh.bounds);
            }
            return new HullHit(parts.ToArray(), boxes.ToArray());
        }

        /// <summary>The first point on the hull along the line from <paramref name="from"/> to <paramref name="to"/>; false when the line misses every box (a part was destroyed, a model without meshes).</summary>
        public bool Cast(Vector3 from, Vector3 to, out Vector3 hit)
        {
            var best = float.MaxValue;
            for (int i = 0; i < parts.Length; i++)
            {
                var t = parts[i];
                if (!t) continue;
                var o = t.InverseTransformPoint(from);
                var d = t.InverseTransformVector(to - from);   // with the part's scale, so the line's parameter stays the world's
                if (Slab(o, d, boxes[i], out var enter) && enter < best) best = enter;
            }
            hit = best <= 1f ? from + (to - from) * best : to;
            return best <= 1f;
        }

        /// <summary>True when a click on the plane at <paramref name="at"/> (x, z) lands on the hull, or within <paramref name="slack"/> of it: straight lines down through the boxes, at the point and four points round it.</summary>
        public bool Over(Vector3 at, float slack)
        {
            for (int k = 0; k < 5; k++)
            {
                var p = at + (k == 0 ? Vector3.zero : new Vector3(k == 1 ? slack : k == 2 ? -slack : 0f, 0f, k == 3 ? slack : k == 4 ? -slack : 0f));
                if (Cast(p + Vector3.up * 50f, p - Vector3.up * 50f, out _)) return true;
            }
            return false;
        }

        /// <summary>Where a line <c>o + d·s</c> (s from 0 to 1) enters the box; false when it does not.</summary>
        static bool Slab(Vector3 o, Vector3 d, Bounds b, out float enter)
        {
            float near = 0f, far = 1f;
            Vector3 lo = b.min, hi = b.max;
            for (int a = 0; a < 3; a++)
            {
                float oa = o[a], da = d[a];
                if (Mathf.Abs(da) < 1e-6f)
                {
                    if (oa < lo[a] || oa > hi[a]) { enter = 0f; return false; }
                    continue;
                }
                float t1 = (lo[a] - oa) / da, t2 = (hi[a] - oa) / da;
                if (t1 > t2) (t1, t2) = (t2, t1);
                if (t1 > near) near = t1;
                if (t2 < far) far = t2;
                if (near > far) { enter = 0f; return false; }
            }
            enter = near;
            return true;
        }
    }
}
