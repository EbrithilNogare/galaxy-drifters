using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The small 3D picture of the player's ship behind the Fit grid (the user's design, design/gdd-data.js → ui.screens → fit): a copy of the real model, nose up, drawn from above by its own
    /// camera into a render texture that the screen shows. A floor shows the decks (<see cref="Side.Inside"/>), the hull the outside. The camera and the copy are made far away on a layer of their own, so
    /// the game's camera never sees them. <see cref="Where"/> says where a point of the model lands in the picture, so the grid plates sit on the model's engine and laser anchors.</summary>
    sealed class FitPicture : System.IDisposable
    {
        const int Layer = 30;

        readonly GameObject copy;
        readonly Camera camera;
        Bounds bounds;
        readonly Transform model;
        readonly Dictionary<string, Vector3> anchors = new Dictionary<string, Vector3>();

        public RenderTexture Texture { get; }
        public float Aspect => (float)Texture.width / Texture.height;

        /// <summary>Null when the ship has no model to copy.</summary>
        public static FitPicture Make(ViewContext view, int pixelsW, int pixelsH)
        {
            var live = view.Bodies.Of(view.Player);
            return live ? new FitPicture(view, live, pixelsW, pixelsH) : null;
        }

        FitPicture(ViewContext view, Transform live, int w, int h)
        {
            view.Camera.Camera.cullingMask &= ~(1 << Layer);   // the game's camera never draws the copy
            copy = Object.Instantiate(live.gameObject);
            copy.name = "Fit picture ship";
            model = copy.transform;
            model.SetParent(null, false);
            model.SetPositionAndRotation(new Vector3(40000f, 0f, 40000f), SimSpace.Facing(Mathf.PI / 2f));
            SetLayer(model, Layer);
            Texture = new RenderTexture(Mathf.Clamp(w, 64, 2048), Mathf.Clamp(h, 64, 2048), 24) { name = "Fit picture", filterMode = FilterMode.Bilinear };
            var go = new GameObject("Fit picture camera");
            camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(11, 16, 32, 255);
            camera.cullingMask = 1 << Layer;
            camera.targetTexture = Texture;
            camera.nearClipPlane = 0.1f; camera.farClipPlane = 200f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // straight down, the screen's up = north
            foreach (var t in copy.GetComponentsInChildren<Transform>(true)) anchors[t.name] = t.position;
            ModelParts.Show(copy, Side.Outside, true);
            bounds = ModelParts.BoundsOf(copy);
            ModelParts.Show(copy, Side.Inside);
            bounds.Encapsulate(ModelParts.BoundsOf(copy));
            Frame();
        }

        /// <summary>A floor shows the decks, the hull its outside (with the detail of the player's own ship). Draws the picture again.</summary>
        public void Show(bool outside)
        {
            ModelParts.Show(copy, outside ? Side.Outside : Side.Inside, outside);
            camera.Render();
        }

        /// <summary>The model fills 88% of the picture's height (or width).</summary>
        void Frame()
        {
            var size = bounds.size;
            camera.orthographicSize = Mathf.Max(size.z / 2f, size.x / 2f / Aspect) / 0.88f;
            camera.transform.position = new Vector3(bounds.center.x, 100f, bounds.center.z);
            camera.Render();
        }

        /// <summary>Where a world point is in the picture: 0..1 from the left, 0..1 from the top.</summary>
        public Vector2 Where(Vector3 world)
        {
            var v = camera.WorldToViewportPoint(world);
            return new Vector2(v.x, 1f - v.y);
        }

        public Vector2 Middle => Where(bounds.center);

        /// <summary>The model's length and width in the picture, as shares of its height and width.</summary>
        public Vector2 Extent => new Vector2(bounds.size.x / (2f * camera.orthographicSize * Aspect), bounds.size.z / (2f * camera.orthographicSize));

        /// <summary>The anchor of a slot (engine_2, laser_0) in the picture, or false when the model has none.</summary>
        public bool Anchor(string kind, int index, out Vector2 at)
        {
            foreach (var pair in anchors)
            {
                if (!ModelParts.IsAnchor(pair.Key, kind)) continue;
                var digits = 0;
                while (kind.Length + digits < pair.Key.Length && char.IsDigit(pair.Key[kind.Length + digits])) digits++;
                if (int.Parse(pair.Key.Substring(kind.Length, digits)) != index) continue;
                at = Where(pair.Value);
                return true;
            }
            at = default;
            return false;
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
