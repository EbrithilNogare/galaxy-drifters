using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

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
        /// <summary>The longest side of a picture's texture, unless a screen asks for more (<see cref="OfModel"/>).</summary>
        public const int MaxSide = 2048;

        /// <summary>Where the pictures' models stand (x and z, cells): one place per layer, <see cref="StageStep"/> apart. Every place is beyond where a ship can live (a system reaches about 1300 cells from the
        /// origin, and the rim kills soon after), and under 4096, where positions still round to 1/4096 cell (art/zfight.py).</summary>
        public const float StageX = 2200f, StageZ = 3000f, StageStep = 300f;
        /// <summary>How a room is turned in its picture: half round, so the painted key light comes from behind the camera and the room's box stays square to the world (exact framing).</summary>
        public static Quaternion RoomTurn => Quaternion.Euler(0f, 180f, 0f);

        static readonly ShipPicture[] Owners = new ShipPicture[LastLayer - FirstLayer + 1];

        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly List<(Renderer renderer, bool on)> outside = new List<(Renderer, bool)>();

        /// <summary>The copy of the ship (the screen shows or hides its decks with <see cref="ModelParts.Show"/>).</summary>
        public GameObject Copy { get; }
        /// <summary>The picture's camera: orthographic, switched off (the screen calls <c>Render</c>), looking at nothing yet: the screen puts it where it wants.</summary>
        public Camera Camera { get; }
        public RenderTexture Texture { get; }
        public int Layer { get; }
        public float Aspect => (float)Texture.width / Texture.height;
        /// <summary>False in a batch run without a graphics device (the editmode tests): a render there only fails to make its texture, so the pictures skip it.</summary>
        public static bool CanDraw => !undrawn && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;

        static bool undrawn;

        /// <summary>For tests that press through a screen many times and read only places and states: no picture is drawn until it is disposed. GitHub draws without a graphics card, up to half a second each. Draw every
        /// picture at least once outside it, so that a material that fails still fails the test.</summary>
        public static System.IDisposable Undrawn() => new Pause();

        sealed class Pause : System.IDisposable
        {
            public Pause() => undrawn = true;
            public void Dispose() => undrawn = false;
        }

        /// <summary>Lets go of every picture that still holds a layer: for the editor's pictures (<c>tools/unity.js shot</c>), where a screen made in edit mode is never destroyed (no OnDestroy runs), so its pictures keep their layers
        /// and after a few screens the next ones are drawn empty. Call it before a picture of a screen.</summary>
        public static void FreeAll()
        {
            foreach (var o in Owners) o?.Dispose();
        }

        /// <summary>How many more pictures can be made now (a layer each).</summary>
        public static int Free
        {
            get
            {
                var n = 0;
                foreach (var o in Owners) if (o == null || !o.Copy) n++;
                return n;
            }
        }

        /// <summary>Null when the ship has no model to copy, or every layer of the pool is taken.</summary>
        public static ShipPicture Make(ViewContext view, string name, int pixelsW, int pixelsH)
        {
            var live = view.Bodies.Of(view.Player);
            if (!live) return null;
            for (var i = 0; i < Owners.Length; i++)
                if (Owners[i] == null || !Owners[i].Copy) return new ShipPicture(view, UnityEngine.Object.Instantiate(live.gameObject), name, FirstLayer + i, pixelsW, pixelsH);
            return null;
        }

        const float Fill = .9f;

        /// <summary>How wide the ship is on a picture of <see cref="OfModel"/> shown <paramref name="w"/> × <paramref name="h"/> units large, in those units (the framing of <see cref="FrameFromAbove"/>).</summary>
        public static float WidthOf(GameObject model, float w, float h)
        {
            var size = ModelParts.BoundsOf(model).size;
            return size.x <= 0f || size.z <= 0f ? w : size.x * Fill * Mathf.Min(h / size.z, w / size.x);
        }

        /// <summary>A picture of a ship class that is not flown (the garage): its model from <see cref="ModelSet"/> made the way the game makes the player's (library parts, a thruster on each engine slot, the detail layer,
        /// the materials' finish), seen straight down, nose up, filling <paramref name="fill"/> of the picture, drawn once, in <paramref name="paint"/> (null: as built). Null when every layer of the pool is taken.</summary>
        public static ShipPicture OfModel(ViewContext view, GameObject model, GameObject parts, string name, int pixelsW, int pixelsH, float fill = Fill, PaintColours? paint = null, int maxSide = MaxSide)
        {
            for (var i = 0; i < Owners.Length; i++)
            {
                if (Owners[i] != null && Owners[i].Copy) continue;
                var body = UnityEngine.Object.Instantiate(model);
                ModelParts.Fill(body, parts);
                ModelParts.MountThrusters(body, parts);
                ModelParts.Show(body, Side.Outside, detail: true);
                WorldLook.Finish(body);
                ShipPaint.Apply(body, paint);
                var picture = new ShipPicture(view, body, name, FirstLayer + i, pixelsW, pixelsH, maxSide);
                picture.Camera.backgroundColor = Color.clear;   // the GUI behind the picture shows round the ship
                picture.FrameFromAbove(fill);
                return picture;
            }
            return null;
        }

        /// <summary>An empty stage for a picture of several things a View puts there itself (<see cref="Put"/>: the intro film), seen by a perspective camera with the game's grade, the stage's axes the world's.
        /// The View moves the camera and draws. Null when every layer of the pool is taken.</summary>
        public static ShipPicture Stage(ViewContext view, string name, int pixelsW, int pixelsH, int maxSide = MaxSide)
        {
            for (var i = 0; i < Owners.Length; i++)
            {
                if (Owners[i] != null && Owners[i].Copy) continue;
                var picture = new ShipPicture(view, new GameObject(), name, FirstLayer + i, pixelsW, pixelsH, maxSide);
                picture.Copy.transform.rotation = Quaternion.identity;
                picture.Camera.orthographic = false;
                picture.Camera.farClipPlane = 600f;
                picture.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = WorldLook.Grades;
                return picture;
            }
            return null;
        }

        /// <summary>Moves a made object onto the stage: under <see cref="Copy"/> (its places are then the stage's), it and all its parts on this picture's layer.</summary>
        public void Put(GameObject made)
        {
            made.transform.SetParent(Copy.transform, false);
            SetLayer(made.transform, Layer);
        }

        /// <summary>The camera straight down over the drawn model, nose up, the model filling <paramref name="fill"/> of the picture's height or width; draws the picture.</summary>
        public void FrameFromAbove(float fill)
        {
            var bounds = ModelParts.BoundsOf(Copy);
            Camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Camera.orthographicSize = Mathf.Max(.01f, Mathf.Max(bounds.size.z / 2f, bounds.size.x / 2f / Aspect) / fill);
            Camera.transform.position = new Vector3(bounds.center.x, bounds.center.y + 100f, bounds.center.z);
            if (CanDraw) Camera.Render();
        }

        /// <summary>The camera looks down aslant at the drawn model from its front left, the whole of it in the picture and filling <paramref name="fill"/> of it; draws the picture.</summary>
        public void FrameAslant(float fill)
        {
            var bounds = ModelParts.BoundsOf(Copy);
            var turn = Quaternion.Euler(38f, 145f, 0f);
            float wide = 0f, high = 0f;
            for (var i = 0; i < 8; i++)
            {
                var corner = Quaternion.Inverse(turn) * Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                wide = Mathf.Max(wide, corner.x); high = Mathf.Max(high, corner.y);
            }
            Camera.orthographicSize = Mathf.Max(.01f, Mathf.Max(high, wide / Aspect) / fill);
            Camera.transform.SetPositionAndRotation(bounds.center - turn * Vector3.forward * 100f, turn);
            if (CanDraw) Camera.Render();
        }

        /// <summary>Keeps the picture and lets go of the rest (the copy, the camera, the layer): for a picture drawn once. The caller releases the texture. Call it a frame after the picture was made, not in the
        /// same frame: a camera's Render only asks for the picture, the pipeline draws it later in the frame, and by then a copy destroyed now would be gone (the garage drew black).</summary>
        public RenderTexture Keep()
        {
            if (Owners[Layer - FirstLayer] == this) Owners[Layer - FirstLayer] = null;
            if (Camera) { PictureStudio.Remove(Camera); Camera.targetTexture = null; Scrap.Kill(Camera.gameObject); }   // unhooked first: a camera destroyed with its texture took the picture with it (black)
            if (Copy) Scrap.Kill(Copy);
            return Texture;
        }

        ShipPicture(ViewContext view, GameObject copy, string name, int layer, int w, int h, int maxSide = MaxSide)
        {
            Layer = layer;
            Owners[layer - FirstLayer] = this;
            view.Camera.Camera.cullingMask &= ~(1 << layer);   // the game's camera never draws the copy
            Copy = copy;
            Copy.name = name + " ship";
            Copy.transform.SetParent(null, false);
            Copy.transform.SetPositionAndRotation(new Vector3(StageX + StageStep * (layer - FirstLayer), 0f, StageZ), SimSpace.Facing(Mathf.PI / 2f));   // a place per layer: lights ignore layers, so a picture's lamps (Lamps) must never reach another picture, even one going away this frame
            SetLayer(Copy.transform, layer);
            foreach (var b in Copy.GetComponentsInChildren<MonoBehaviour>(true)) { b.enabled = false; Scrap.Kill(b); }   // a picture, not a ship: nothing of the live one (the exhaust, a feature's script) works on the copy
            foreach (Transform part in Copy.transform)   // the outside as the live ship draws it: hull, detail, and what features mounted on it (guns, thrusters, fire)
                if (ModelParts.DeckOf(part.name) < 0)
                    foreach (var r in part.GetComponentsInChildren<Renderer>(true)) outside.Add((r, r.enabled));
            Texture = new RenderTexture(Mathf.Clamp(w, 64, maxSide), Mathf.Clamp(h, 64, maxSide), 24) { name = name, filterMode = FilterMode.Bilinear, antiAliasing = 4 };
            var go = new GameObject(name + " camera");
            Camera = go.AddComponent<Camera>();
            Camera.enabled = false;
            Camera.orthographic = true;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color32(11, 16, 32, 255);
            Camera.cullingMask = 1 << layer;
            Camera.targetTexture = Texture;
            Camera.nearClipPlane = 0.1f; Camera.farClipPlane = 200f;
            PictureStudio.Add(Camera);   // drawn at full resolution whatever the 3D quality is
            foreach (var t in Copy.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
        }

        /// <summary>The interior model or the outside (decisions 2026-12-13 "Fit and Lab show an interior model, never the turret"): <see cref="Side.Outside"/> draws the ship as the game does (hull, detail, guns, thrusters);
        /// <see cref="Side.Inside"/> draws the decks alone (<paramref name="deck"/> -1: every deck, else only that one, 0 being floor 1) and nothing of the outside, not even a gun that turned to point across the ship.
        /// A model without decks always shows its outside.</summary>
        public void Show(Side side, int deck = -1)
        {
            if (side == Side.Inside && ModelParts.HasInside(Copy)) { ModelParts.ShowInterior(Copy, deck); return; }
            foreach (var (r, on) in outside) if (r) r.enabled = on;
            ModelParts.ShowInterior(Copy, -2);   // no deck
        }

        /// <summary>The node of the model whose name is <paramref name="kind"/> and a number (kind ends with an underscore: "engine_", "laser_", "lab_"), the number being <paramref name="index"/>; false when the model has none.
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

        /// <summary>Puts the perspective camera, looking along <paramref name="forward"/>, at the distance and aim that make these points fill the part of the picture between x0 and x1 and between y0 and y1 (0..1 from the
        /// bottom left). A few rounds of measuring and correcting. Returns its distance from the point it looks at.</summary>
        public float Fit(IReadOnlyList<Vector3> points, Vector3 forward, float x0, float x1, float y0, float y1)
        {
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) box.Encapsulate(p);
            var target = box.center;
            var distance = box.size.magnitude * 1.5f;
            var tan = Mathf.Tan(Camera.fieldOfView * .5f * Mathf.Deg2Rad);
            Camera.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            for (var round = 0; round < 24; round++)
            {
                Camera.transform.position = target - forward * distance;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var p in points)
                {
                    var v = Where(p);   // y from the top
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, 1f - v.y); hy = Mathf.Max(hy, 1f - v.y);
                }
                var across = 2f * distance * tan;
                target -= Camera.transform.right * (((x0 + x1) - (lx + hx)) * .5f * across * Camera.aspect) + Camera.transform.up * (((y0 + y1) - (ly + hy)) * .5f * across);
                distance *= Mathf.Lerp(1f, Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0)), .8f);
            }
            Camera.transform.position = target - forward * distance;
            return distance;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }

        public void Dispose()
        {
            if (Owners[Layer - FirstLayer] == this) Owners[Layer - FirstLayer] = null;
            if (Camera) { PictureStudio.Remove(Camera); Scrap.Kill(Camera.gameObject); }
            if (Copy) Scrap.Kill(Copy);
            if (Texture) { Texture.Release(); Scrap.Kill(Texture); }
        }

    }
}
