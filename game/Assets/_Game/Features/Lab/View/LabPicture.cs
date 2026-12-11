using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Lab.Sim;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The 3D picture behind the Lab screen (the user's design, design/gdd-data.js → ui.screens → lab): a copy of the player's own ship, floor 1 only (the deck with the lab, no hull), drawn from above by its own
    /// camera into a render texture. <see cref="Pose"/> moves the camera between the whole-ship framing of the Fit screen (0) and the lab (1): it zooms in and tilts from straight down to the tilt of data/labview.json
    /// while it goes. <see cref="Where"/> says where a point of the model is in the picture, so the plates follow the moving camera. The copy and the camera are made far away on a layer of their own (the game's camera never
    /// sees them), like the Fit picture's. A model without a deck or without the lab anchor just never zooms; a missing plate anchor is a plate that does not show.</summary>
    sealed class LabPicture : System.IDisposable
    {
        const int Layer = 29;
        /// <summary>The names of the machines' plate anchors in a ship's model (art/specs/lab.md): "plate_" + one of these.</summary>
        public static readonly string[] Machines = { "collector_hydrogen", "collector_helium", "collector_neon", "collector_xenon", "crafter", "desk", "store", "rack", "specimen" };

        readonly GameObject copy;
        readonly Camera camera;
        readonly LabLook look;
        readonly Dictionary<string, Transform> anchors = new Dictionary<string, Transform>();
        readonly Dictionary<string, Transform> found = new Dictionary<string, Transform>();   // by kind, so a frame does not search the model
        readonly Vector3 wholeCenter, labCenter;
        readonly float wholeSize, labSize;
        float shown = -1f;

        public RenderTexture Texture { get; }
        public float Aspect => (float)Texture.width / Texture.height;
        /// <summary>True when the model has the lab's anchor, so there is something to zoom onto.</summary>
        public bool HasLab { get; }

        /// <summary>Null when the ship has no model to copy.</summary>
        public static LabPicture Make(ViewContext view, int pixelsW, int pixelsH)
        {
            var live = view.Bodies.Of(view.Player);
            return live ? new LabPicture(view, live, pixelsW, pixelsH) : null;
        }

        LabPicture(ViewContext view, Transform live, int w, int h)
        {
            look = LabLook.Of(view.Data);
            view.Camera.Camera.cullingMask &= ~(1 << Layer);   // the game's camera never draws the copy
            copy = Object.Instantiate(live.gameObject);
            copy.name = "Lab picture ship";
            copy.transform.SetParent(null, false);
            copy.transform.SetPositionAndRotation(new Vector3(40000f, 0f, 40000f), SimSpace.Facing(Mathf.PI / 2f));
            SetLayer(copy.transform, Layer);
            Texture = new RenderTexture(Mathf.Clamp(w, 64, 2048), Mathf.Clamp(h, 64, 2048), 24) { name = "Lab picture", filterMode = FilterMode.Bilinear };
            var go = new GameObject("Lab picture camera");
            camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(11, 16, 32, 255);
            camera.cullingMask = 1 << Layer;
            camera.targetTexture = Texture;
            camera.nearClipPlane = 0.1f; camera.farClipPlane = 200f;
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) anchors[t.name] = t;
            ModelParts.Show(copy, Side.Outside, true);
            var bounds = ModelParts.BoundsOf(copy);
            ModelParts.Show(copy, Side.Inside);
            OnlyFirstFloor();
            bounds.Encapsulate(ModelParts.BoundsOf(copy));
            wholeCenter = bounds.center;
            wholeSize = Mathf.Max(bounds.size.z / 2f, bounds.size.x / 2f / Aspect) / 0.88f;   // the whole ship fills 88% of the picture, as in Fit
            HasLab = Find("lab", out var lab);
            labCenter = wholeCenter; labSize = wholeSize;
            if (HasLab)
            {
                var s = lab.lossyScale.x;
                float across = look.LabCells[0] * s, along = look.LabCells[1] * s, high = look.LabCells[2] * s, tilt = look.Tilt * Mathf.Deg2Rad;
                labCenter = lab.position + Vector3.up * high * 0.5f;
                labSize = Mathf.Max(across / (2f * Aspect * look.Fill), (along * Mathf.Cos(tilt) + high * Mathf.Sin(tilt)) / (2f * look.Fill));
            }
            Pose(0f);
        }

        /// <summary>The lab is on floor 1 (the model's "_floor_0"): the other decks, which would hang over it under a tilted camera, are not drawn.</summary>
        void OnlyFirstFloor()
        {
            foreach (Transform layer in copy.transform)
            {
                if (!layer.name.Contains("_floor_") || layer.name.EndsWith("_floor_0")) continue;
                foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }

        /// <summary>Where the camera is at <paramref name="progress"/> (0 = the whole ship from straight above, 1 = the lab at the tilt of the data), with the zoom eased at both ends. Draws the picture again when it moved.</summary>
        public void Pose(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (Mathf.Abs(progress - shown) < 0.0005f) return;
            shown = progress;
            var e = progress * progress * (3f - 2f * progress);
            var rotation = Quaternion.Euler(90f - look.Tilt * e, 0f, 0f);   // 90 = straight down, the screen's up = north; a smaller number looks from the south, as the game camera does
            camera.orthographicSize = wholeSize * Mathf.Pow(labSize / wholeSize, e);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(wholeCenter, labCenter, e) - rotation * Vector3.forward * 100f, rotation);
            camera.Render();
        }

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top (z: its distance in front of the camera).</summary>
        public Vector3 Where(Vector3 world)
        {
            var v = camera.WorldToViewportPoint(world);
            return new Vector3(v.x, 1f - v.y, v.z);
        }

        bool Find(string kind, out Transform node)
        {
            if (found.TryGetValue(kind, out node)) return node != null;
            foreach (var pair in anchors)
                if (pair.Key.Length > kind.Length + 1 && pair.Key.StartsWith(kind + "_") && char.IsDigit(pair.Key[kind.Length + 1])) { found[kind] = node = pair.Value; return true; }
            found[kind] = node = null;
            return false;
        }

        /// <summary>The plate anchor of a machine (<see cref="Machines"/>) in the picture, or false when this ship's model has none.</summary>
        public bool Plate(string machine, out Vector2 at)
        {
            at = default;
            if (!Find("plate_" + machine, out var node)) return false;
            var v = Where(node.position);
            at = new Vector2(v.x, v.y);
            return true;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }

        public void Dispose()
        {
            if (camera) Destroy(camera.gameObject);
            if (copy) Destroy(copy);
            if (Texture) { Texture.Release(); Destroy(Texture); }
        }

        static void Destroy(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }
}
