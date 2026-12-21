using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Where a gun's barrel ends (a beam starts there, decisions 2026-12-15). The gun models have no muzzle node, but every barrel is capped by a disc of the <c>laser_glow</c> material
    /// (art/shipkit.py), so the middle of that material's part of the mesh is the barrel's end. Found once, when the gun is mounted, as a point in the gun's own frame (the gun turns).
    /// Reads only the sub-mesh's bounds, never the vertices (a mesh need not be readable). A model without that material falls back to the middle of the front of its box.</summary>
    public static class Muzzle
    {
        public const string Glow = "laser_glow";

        /// <summary>The barrel end of <paramref name="gun"/> in its own frame.</summary>
        public static Vector3 Of(Transform gun)
        {
            var fallback = Vector3.zero;
            var found = false;
            foreach (var r in gun.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = r.GetComponent<MeshFilter>();
                var mesh = filter ? filter.sharedMesh : null;
                if (!mesh) continue;
                var materials = r.sharedMaterials;
                for (var i = 0; i < materials.Length && i < mesh.subMeshCount; i++)
                    if (materials[i] && materials[i].name == Glow)
                        return gun.InverseTransformPoint(r.transform.TransformPoint(mesh.GetSubMesh(i).bounds.center));
                if (found) continue;
                var b = mesh.bounds;   // the nose of the models is -Z
                fallback = gun.InverseTransformPoint(r.transform.TransformPoint(new Vector3(b.center.x, b.center.y, b.min.z)));
                found = true;
            }
            return fallback;
        }
    }
}
