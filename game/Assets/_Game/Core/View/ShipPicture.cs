using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A picture of the player's own ship that a screen shows (the Fit screen, the Lab screen): a copy of the real model, nose up, far away on a layer of its own, drawn by its own orthographic camera into a render texture
    /// that the screen puts on a RawImage. The screen decides what the camera sees (the framing, the tilt, which decks) and when it draws; this class holds what every such picture needs and nothing of a feature: the copy, the
    /// camera, the texture, the model's nodes by name (<see cref="FindAnchor"/>), <see cref="Where"/> (where a point of the model is in the picture) and <see cref="Dispose"/>. The layer comes from one pool here (<see cref="FirstLayer"/>
    /// to <see cref="LastLayer"/>), so two pictures never share a layer, and the game's camera is told not to draw it. A layer is free again when its picture is disposed or its copy is gone (an edit-mode test throws a scene away
    /// without calling Dispose).</summary>
    public sealed class ShipPicture : IDisposable
    {
        public const int FirstLayer = 24, LastLayer = 30;

        static readonly ShipPicture[] Owners = new ShipPicture[LastLayer - FirstLayer + 1];

        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();

        /// <summary>The copy of the ship (the screen shows or hides its decks with <see cref="ModelParts.Show"/>).</summary>
        public GameObject Copy { get; }
        /// <summary>The picture's camera: orthographic, switched off (the screen calls <c>Render</c>), looking at nothing yet: the screen puts it where it wants.</summary>
        public Camera Camera { get; }
        public RenderTexture Texture { get; }
        public int Layer { get; }
        public float Aspect => (float)Texture.width / Texture.height;

        /// <summary>Null when the ship has no model to copy, or every layer of the pool is taken.</summary>
        public static ShipPicture Make(ViewContext view, string name, int pixelsW, int pixelsH)
        {
            var live = view.Bodies.Of(view.Player);
            if (!live) return null;
            for (var i = 0; i < Owners.Length; i++)
                if (Owners[i] == null || !Owners[i].Copy) return new ShipPicture(view, live, name, FirstLayer + i, pixelsW, pixelsH);
            return null;
        }

        ShipPicture(ViewContext view, Transform live, string name, int layer, int w, int h)
        {
            Layer = layer;
            Owners[layer - FirstLayer] = this;
            view.Camera.Camera.cullingMask &= ~(1 << layer);   // the game's camera never draws the copy
            Copy = UnityEngine.Object.Instantiate(live.gameObject);
            Copy.name = name + " ship";
            Copy.transform.SetParent(null, false);
            Copy.transform.SetPositionAndRotation(new Vector3(40000f, 0f, 40000f), SimSpace.Facing(Mathf.PI / 2f));
            SetLayer(Copy.transform, layer);
            Texture = new RenderTexture(Mathf.Clamp(w, 64, 2048), Mathf.Clamp(h, 64, 2048), 24) { name = name, filterMode = FilterMode.Bilinear };
            var go = new GameObject(name + " camera");
            Camera = go.AddComponent<Camera>();
            Camera.enabled = false;
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color32(11, 16, 32, 255);
            Camera.cullingMask = 1 << layer;
            Camera.targetTexture = Texture;
            Camera.nearClipPlane = 0.1f; Camera.farClipPlane = 200f;
            foreach (var t in Copy.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
        }

        /// <summary>The node of the model whose name is <paramref name="kind"/> and a number (kind ends with an underscore: "engine_", "laser_", "plate_crafter_", "lab_"), the number being <paramref name="index"/>; false when the model has none.
        /// The name goes on with the object's name ("engine_0_nano"), which is why only the digits after the kind count.</summary>
        public bool FindAnchor(string kind, int index, out Transform node)
        {
            foreach (var pair in nodes)
            {
                if (!ModelParts.IsAnchor(pair.Key, kind)) continue;
                var digits = 0;
                while (kind.Length + digits < pair.Key.Length && char.IsDigit(pair.Key[kind.Length + digits])) digits++;
                if (int.Parse(pair.Key.Substring(kind.Length, digits)) != index) continue;
                node = pair.Value;
                return true;
            }
            node = null;
            return false;
        }

        /// <summary>Where a world point is in the picture: x 0..1 from the left, y 0..1 from the top, z its distance in front of the camera.</summary>
        public Vector3 Where(Vector3 world)
        {
            var v = Camera.WorldToViewportPoint(world);
            return new Vector3(v.x, 1f - v.y, v.z);
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }

        public void Dispose()
        {
            if (Owners[Layer - FirstLayer] == this) Owners[Layer - FirstLayer] = null;
            if (Camera) Destroy(Camera.gameObject);
            if (Copy) Destroy(Copy);
            if (Texture) { Texture.Release(); Destroy(Texture); }
        }

        static void Destroy(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}
