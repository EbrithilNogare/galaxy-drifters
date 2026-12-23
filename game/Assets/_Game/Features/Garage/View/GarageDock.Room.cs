using GD.Core.View;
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
            if (monitors.TryGetValue(key, out var old) && old) Scrap.OffAndKill(old);
            monitors.Remove(key);
            dirty = 2;
            var rt = FaceCanvas.Make("Monitor " + key, room, Node("garage_screen_" + key), picture.Camera, picture.Layer, units);
            if (rt) monitors[key] = rt.gameObject;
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
