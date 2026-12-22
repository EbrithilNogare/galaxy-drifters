using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A world-space canvas laid on the flat face of a display in a room's 3D model (the Garage's monitors, the Lab's displays): as big as the face, turned as the face is, a hair in front of it.</summary>
    public static class FaceCanvas
    {
        /// <summary>The canvas over <paramref name="face"/> (a flat quad, the object itself turned: its mesh's box is flat), <paramref name="units"/> of its own units wide, as high as the face's shape asks, under
        /// <paramref name="room"/> on <paramref name="layer"/>. Null when the face has no mesh.</summary>
        public static RectTransform Make(string name, Transform room, Transform face, Camera camera, int layer, float units)
        {
            if (!face || face.GetComponentInChildren<MeshFilter>() is not { } mf || !mf.sharedMesh) return null;
            var local = mf.sharedMesh.bounds;   // the bounds, not the vertices: an imported mesh is not readable in a build
            var centre = mf.transform.TransformPoint(local.center);
            var e = local.extents;
            var thin = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;   // the quad is flat across its thinnest axis
            var normal = mf.transform.TransformDirection(thin).normalized;
            if (Vector3.Dot(normal, camera.transform.position - centre) < 0f) normal = -normal;
            var up = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (up.sqrMagnitude < 1e-6f) up = camera.transform.up;
            var rotation = Quaternion.LookRotation(-normal, up.normalized);
            Vector3 right = rotation * Vector3.right, top = rotation * Vector3.up;
            float w0 = float.MaxValue, w1 = float.MinValue, h0 = float.MaxValue, h1 = float.MinValue;
            for (var i = 0; i < 8; i++)
            {
                var corner = local.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var d = mf.transform.TransformPoint(corner) - centre;
                float x = Vector3.Dot(d, right), y = Vector3.Dot(d, top);
                w0 = Mathf.Min(w0, x); w1 = Mathf.Max(w1, x); h0 = Mathf.Min(h0, y); h1 = Mathf.Max(h1, y);
            }
            float width = w1 - w0, height = h1 - h0;
            if (width <= 0f || height <= 0f) return null;
            var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
            go.transform.SetParent(room, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(units, Mathf.Round(units * height / width));
            go.transform.SetPositionAndRotation(centre + right * ((w0 + w1) / 2f) + top * ((h0 + h1) / 2f) + normal * (.01f * room.lossyScale.x), rotation);
            go.transform.localScale = Vector3.one * (width / units / room.lossyScale.x);
            return rt;
        }
    }
}
