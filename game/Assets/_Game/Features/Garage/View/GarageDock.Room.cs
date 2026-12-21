using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>The Dry dock's fixed parts the game moves or writes on: the crane out of the monitors' way, and the world-space canvases over the monitor faces (see <see cref="GarageDock"/>).</summary>
    sealed partial class GarageDock
    {
        /// <summary>The crane rides to the back of its rails, just in front of the monitors and above them, its trolley over the gap between the main monitor and the right one: from the camera nothing of it covers a monitor.</summary>
        void Crane()
        {
            if (Node("garage_crane") is not { } crane || Node("garage_screen_main") is not { } main) return;
            var back = Back();
            var move = back * (Vector3.Dot(main.position - crane.position, back) - CraneGap * room.lossyScale.x);
            crane.position += move;
            var right = Right();
            float gap = 0f;
            if (main.GetComponentInChildren<Renderer>() is { } m && Node("garage_screen_right") is { } r && r.GetComponentInChildren<Renderer>() is { } rr)
                gap = (Reach(m.bounds, right, true) + Reach(rr.bounds, right, false)) / 2f;
            var trolley = Node("garage_trolley");
            var slide = gap != 0f && trolley ? right * (gap - Vector3.Dot(trolley.position - Centre(), right)) : Vector3.zero;
            foreach (var t in new[] { trolley, Node("garage_hook") })
            {
                if (!t || t != trolley && trolley && t.IsChildOf(trolley)) continue;   // the hook hangs from the trolley: it moves with it
                t.position += (t.IsChildOf(crane) ? Vector3.zero : move) + slide;
            }
        }

        /// <summary>How far a box reaches along <paramref name="axis"/> from the dock's centre: its far end (<paramref name="far"/>) or its near one.</summary>
        float Reach(Bounds b, Vector3 axis, bool far)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var c in Corners(b)) { var d = Vector3.Dot(c - Centre(), axis); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); }
            return far ? hi : lo;
        }

        // ---- the monitors

        /// <summary>A world-space canvas over the face of monitor <paramref name="key"/> ("main", "left", "right"), <paramref name="units"/> wide and as high as the face's shape, a hair in front of it, facing the camera, on the
        /// picture's layer; the one made before for that monitor goes. Null when the room has no such face.</summary>
        public RectTransform Monitor(string key, float units)
        {
            if (monitors.TryGetValue(key, out var old) && old) Kill(old);
            monitors.Remove(key);
            dirty = 2;
            if (Node("garage_screen_" + key) is not { } face || face.GetComponentInChildren<MeshFilter>() is not { } mf || !mf.sharedMesh) return null;
            var local = mf.sharedMesh.bounds;   // the bounds, not the vertices: an imported mesh is not readable in a build
            var world = Corners(local);
            for (var i = 0; i < world.Length; i++) world[i] = mf.transform.TransformPoint(world[i]);
            var centre = mf.transform.TransformPoint(local.center);
            var e = local.extents;
            var thin = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;   // the quad is flat across its thinnest axis
            var normal = mf.transform.TransformDirection(thin).normalized;
            if (Vector3.Dot(normal, picture.Camera.transform.position - centre) < 0f) normal = -normal;
            var up = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (up.sqrMagnitude < 1e-6f) up = picture.Camera.transform.up;
            var rotation = Quaternion.LookRotation(-normal, up.normalized);
            Vector3 right = rotation * Vector3.right, top = rotation * Vector3.up;
            float w0 = float.MaxValue, w1 = float.MinValue, h0 = float.MaxValue, h1 = float.MinValue;
            foreach (var p in world) { var d = p - centre; w0 = Mathf.Min(w0, Vector3.Dot(d, right)); w1 = Mathf.Max(w1, Vector3.Dot(d, right)); h0 = Mathf.Min(h0, Vector3.Dot(d, top)); h1 = Mathf.Max(h1, Vector3.Dot(d, top)); }
            float width = w1 - w0, height = h1 - h0;
            if (width <= 0f || height <= 0f) return null;
            var go = new GameObject("Monitor " + key, typeof(RectTransform)) { layer = picture.Layer };
            go.transform.SetParent(room, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(units, Mathf.Round(units * height / width));
            go.transform.SetPositionAndRotation(centre + right * ((w0 + w1) / 2f) + top * ((h0 + h1) / 2f) + normal * (.01f * room.lossyScale.x), rotation);
            go.transform.localScale = Vector3.one * (width / units / room.lossyScale.x);
            monitors[key] = go;
            return rt;
        }

        /// <summary>Puts everything written on the monitors on the picture's layer (call after drawing into them).</summary>
        public void Layer()
        {
            foreach (var go in monitors.Values) if (go) foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            dirty = 2;
        }
    }
}
