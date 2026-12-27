using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Garage.View
{
    /// <summary>The 3D picture of the Garage screen (card garage-3d, the user's pick "Dry dock"): place_garage.glb (art/specs/place_garage.md) from <see cref="ModelSet"/> Resources/GarageModels.asset (Features/Garage/Editor/GarageSetup),
    /// finished like every model (Core.View's <see cref="ShipPicture.OfModel"/>), lit by its own lamps (Core.View's <see cref="Lamps"/>: light_warm_0 and the robots' work lamps) and the big lamp and mirror floor of its <see cref="Showroom"/>, seen by a perspective camera from the
    /// front and above, framed on the dock and the three monitors. The ship stands at anchor ship_dock on the cradles, turned front-left 3/4, at its real size next to the room (decisions 2026-12-21: a Max Transporter fills the dock, a Nano sits small); the four garage_cradle_&lt;n&gt;
    /// move under its hull. Over each monitor face garage_screen_&lt;key&gt; lies a world-space canvas, parented in the room, on the picture's layer (<see cref="Monitor"/>). The repair robots are <see cref="GarageRobots"/>.</summary>
    sealed partial class GarageDock : IDisposable
    {
        public const string Models = "GarageModels", Model = "place_garage";
        /// <summary>The camera's tilt from the floor and field of view, the ship's turn from facing the camera toward the viewer's left (degrees).</summary>
        const float Tilt = 30f, Fov = 34f, Turn = 35f;
        /// <summary>How far in front of the main monitor's middle the crane stops, in cells (its bridge is .55 cells deep).</summary>
        const float CraneGap = .55f;
        static readonly int BaseColor = Shader.PropertyToID("baseColorFactor"), Metallic = Shader.PropertyToID("metallicFactor"), Roughness = Shader.PropertyToID("roughnessFactor");
        /// <summary>The docked ship's metal and glass, lit by the hall as paint is: a mirror here shows only the dark half of the studio sky, and a nose cap reads as a hole.</summary>
        const float DockMetal = .3f, DockRough = .6f;
        static readonly Color Wrecked = new Color(.36f, .38f, .43f, 1f);   // a ship that was lost, until it is repaired

        readonly ShipPicture picture;
        readonly Transform room, dockAnchor;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly Dictionary<string, GameObject> monitors = new Dictionary<string, GameObject>();
        readonly Transform[] cradles = new Transform[4];
        readonly Quaternion[] cradleTurn = new Quaternion[4];
        readonly float[] cradleY = new float[4];
        readonly List<(Renderer renderer, float t)> hull = new List<(Renderer, float)>();
        readonly List<Material> materials = new List<Material>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Lamps lamps;
        readonly GarageRobots robots;
        readonly Showroom show;
        GameObject ship;
        string shipKey;
        float worn = -1f;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;
        /// <summary>False once its copy of the room is gone (the editor's pictures free every picture between shots).</summary>
        public bool Alive => room;
        /// <summary>The ship standing in the dock (null: none); the robots at work.</summary>
        public GameObject Ship => ship;
        public bool Working => robots != null && robots.Working;

        /// <summary>Null when the model list or the dock's model is missing from the build (GarageSetup not run) or no picture layer is free. <paramref name="left"/>, <paramref name="right"/> and <paramref name="bottom"/>:
        /// the shares of the picture the GUI keeps for itself, where neither the dock nor a monitor goes.</summary>
        public static GarageDock Make(ViewContext view, int pixelsW, int pixelsH, float left, float right, float bottom)
        {
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Garage: Resources/{Models}.asset has no {Model}: run GarageSetup (Features/Garage/Editor)"); return null; }
            var picture = ShipPicture.OfModel(view, model, set.parts, "Garage picture", pixelsW, pixelsH);
            return picture == null ? null : new GarageDock(view, picture, set, left, right, bottom);
        }

        GarageDock(ViewContext view, ShipPicture picture, ModelSet set, float left, float right, float bottom)
        {
            this.picture = picture;
            room = picture.Copy.transform;
            room.rotation = ShipPicture.RoomTurn;
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            dockAnchor = Node("ship_dock");
            for (var i = 0; i < cradles.Length; i++)
                if ((cradles[i] = Node("garage_cradle_" + i)) is { } c) { cradleTurn[i] = c.rotation; cradleY[i] = c.position.y; }
            Crane();
            robots = GarageRobots.Make(set, room, Node, Centre(), picture.Layer);
            lamps = Lamps.Of(view.Data, room, room.lossyScale.x, picture.Layer);
            AddRows();
            Frame(left, right, bottom);
            var hall = Node("garage_room");
            if (hall && hall.GetComponentInChildren<Renderer>() is { } walls) show = new Showroom(picture, GD.Core.Sim.LightTuning.Of(view.Data), "garage", walls.bounds, room.position, Centre());
        }

        Transform Node(string name) => nodes.TryGetValue(name, out var t) ? t : null;

        Vector3 Centre() => dockAnchor ? dockAnchor.position : room.position;

        /// <summary>From the dock toward the back wall (its main monitor), flat on the floor.</summary>
        Vector3 Back()
        {
            var main = Node("garage_screen_main");
            var back = main ? main.position - Centre() : room.rotation * Vector3.forward;
            back.y = 0f;
            return back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.forward;
        }

        Vector3 Right() => Vector3.Cross(Vector3.up, Back()).normalized;

        /// <summary>The camera in front of the room, tilted down, at the distance and aim that make the dock (with room for the biggest ship over it) and the three monitors fill the picture but for the GUI's bands.</summary>
        void Frame(float left, float right, float bottom)
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            var dark = GD.UI.FrameStyle.Screen.Fill;
            cam.backgroundColor = new Color32(dark.r, dark.g, dark.b, 255);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var cell = room.lossyScale.x;
            var corners = new List<Vector3>(Corners(new Bounds(Centre(), Vector3.one * cell)));
            for (var i = 0; Node("robot_arm_" + i) is { } a; i++)   // the dock's corners: the arms stand at the two behind, the two in front are as far on the viewer's side
                foreach (var p in new[] { a.position, a.position - Back() * (2f * Vector3.Dot(a.position - Centre(), Back())) }) { corners.Add(p); corners.Add(p + Vector3.up * (2.5f * cell)); }
            foreach (var name in new[] { "garage_screen_main", "garage_screen_left", "garage_screen_right", "garage_screen_paint", "garage_rack" })
                if (Node(name) is { } s && s.GetComponentInChildren<Renderer>() is { } r) corners.AddRange(Corners(r.bounds));
            for (var n = 0; Canister(n) is { } can; n++)
                if (can.GetComponentInChildren<Renderer>() is { } r) corners.AddRange(Corners(r.bounds));
            var box = new Bounds(corners[0], Vector3.zero);
            foreach (var c in corners) box.Encapsulate(c);
            var forward = Vector3.down * Mathf.Sin(Tilt * Mathf.Deg2Rad) + Back() * Mathf.Cos(Tilt * Mathf.Deg2Rad);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            float x0 = left, x1 = 1f - right, y0 = bottom, y1 = .98f;
            var target = box.center;
            var distance = box.size.magnitude * 1.5f;
            var tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            for (var round = 0; round < 24; round++)
            {
                cam.transform.position = target - forward * distance;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var c in corners)
                {
                    var v = picture.Where(c);   // y from the top
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, 1f - v.y); hy = Mathf.Max(hy, 1f - v.y);
                }
                var grow = Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0));
                var across = 2f * distance * tan;
                target -= cam.transform.right * (((x0 + x1) - (lx + hx)) * 0.5f * across * cam.aspect) + cam.transform.up * (((y0 + y1) - (ly + hy)) * 0.5f * across);
                distance *= Mathf.Lerp(1f, grow, 0.8f);
            }
            cam.transform.position = target - forward * distance;
            cam.nearClipPlane = distance * .3f;   // as in the trade hall: a near plane at the camera leaves so little depth here that the monitors' faces cut their own words
        }

        static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (var i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            return c;
        }

        // ---- the ship in the dock

        /// <summary>Stands the class's <paramref name="model"/> in the dock (null: an empty dock), made the way the game makes the player's (library parts, a thruster on each engine slot, the detail layer, the finish, its paint), its keel on the
        /// cradles' pads at ship_dock, its nose toward the camera turned <see cref="Turn"/> degrees to the viewer's left; the cradles move under its hull. Cheap when that ship (<paramref name="key"/>: class and paint) stands there already.</summary>
        public void Dock(GameObject model, GameObject parts, PaintColours? paint, string key)
        {
            if (shipKey == key && (ship || model == null)) return;
            shipKey = key;
            if (ship) Scrap.OffAndKill(ship);
            ship = null; hull.Clear(); worn = -1f; dirty = 2;
            if (!model || !dockAnchor) return;
            var go = UnityEngine.Object.Instantiate(model, room, false);
            go.name = "Docked " + key;
            ModelParts.Fill(go, parts);
            ModelParts.MountThrusters(go, parts);
            ModelParts.Show(go, Side.Outside, detail: true);
            WorldLook.Finish(go);
            ShipPaint.Apply(go, paint);
            foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) { b.enabled = false; Scrap.OffAndKill(b); }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.rotation = SimSpace.Facing(Mathf.PI / 2f);   // nose along +z, across along +x: measured so
            var size = Box(go).size;
            var nose = (-Back() * Mathf.Cos(Turn * Mathf.Deg2Rad) - Right() * Mathf.Sin(Turn * Mathf.Deg2Rad)).normalized;
            go.transform.rotation = Quaternion.LookRotation(nose, Vector3.up) * go.transform.rotation;
            var box = Box(go);
            go.transform.position += dockAnchor.position - new Vector3(box.center.x, box.min.y, box.center.z);
            ship = go;
            box = Box(go);
            var across = Vector3.Cross(Vector3.up, nose).normalized;
            Cradles(box.center, nose, across, size.z, size.x);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                var along = Vector3.Dot(r.bounds.center - box.center, nose) / Mathf.Max(.01f, size.z / 2f);
                hull.Add((r, Mathf.Clamp01((1f - along) / 2f)));   // 0 at the nose, 1 at the tail: the repair runs from nose to tail
            }
            robots?.Aim(box);
        }

        /// <summary>The box round the drawn parts of a model alone (not its origin, which may lie off the hull), in the world.</summary>
        static Bounds Box(GameObject go)
        {
            var box = new Bounds(go.transform.position, Vector3.zero);
            var first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (first) { box = r.bounds; first = false; } else box.Encapsulate(r.bounds);
            }
            return box;
        }

        /// <summary>The four cradles under the hull: a pair near the nose and a pair near the tail, each its clamps across the hull (built for a Mid Speed, so they are only moved and turned, never resized).</summary>
        void Cradles(Vector3 centre, Vector3 nose, Vector3 across, float length, float width)
        {
            var built = Right();
            var turn = Quaternion.FromToRotation(built, across);
            for (var i = 0; i < cradles.Length; i++)
            {
                if (!cradles[i]) continue;
                float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                var p = centre + across * (sx * .22f * width) + nose * (sy * .27f * length);
                cradles[i].SetPositionAndRotation(new Vector3(p.x, cradleY[i], p.z), turn * cradleTurn[i]);
            }
        }

        /// <summary>How whole the ship looks: 0 as lost (dark), 1 whole; between, the repair has reached that share of the way from its nose to its tail. Cheap when nothing changed.</summary>
        public void Wear(float whole)
        {
            whole = Mathf.Clamp01(whole);
            if (Mathf.Abs(whole - worn) < .001f) return;
            worn = whole; dirty = 2;
            foreach (var (r, t) in hull)
            {
                if (!r) continue;
                var tint = Color.Lerp(Wrecked, Color.white, Mathf.Clamp01(whole * 1.6f - t * .6f));
                r.GetSharedMaterials(materials);
                for (var i = 0; i < materials.Count; i++)
                {
                    var m = materials[i];
                    if (!m || !m.HasProperty(BaseColor)) continue;
                    block.Clear();
                    block.SetColor(BaseColor, m.GetColor(BaseColor) * tint);
                    if (m.HasProperty(Metallic) && m.GetFloat(Metallic) > .5f) { block.SetFloat(Metallic, DockMetal); block.SetFloat(Roughness, DockRough); }
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        /// <summary>The robots: at rest, or at work <paramref name="seconds"/> into a repair of <paramref name="total"/> seconds.</summary>
        public void Work(bool working, float seconds, float total)
        {
            if (robots == null) return;
            if (working || robots.Working) dirty = 2;
            robots.Pose(working, seconds, total);
        }

        /// <summary>How often the resting room is drawn again for the drones: they move a few pixels a second, so a phone need not draw it every frame.</summary>
        const float HoverDraws = 15f;
        float hover, hoverDrawn;

        /// <summary>The drones breathe while they rest (user, 2026-12-27): a slow, small rise and fall, each in its own time.</summary>
        public void Rest(float dt)
        {
            if (robots == null || robots.Working || !robots.Hovers) return;
            hover += dt;
            if (hover - hoverDrawn < 1f / HoverDraws) return;
            hoverDrawn = hover;
            robots.Hover(hover);
            dirty = Mathf.Max(dirty, 1);
        }

        /// <summary>How wide a monitor's face is in the picture, as a share of its width (0: no such face).</summary>
        public float Across(string key)
        {
            if (Node("garage_screen_" + key) is not { } face || face.GetComponentInChildren<Renderer>() is not { } r) return 0f;
            float lo = 1f, hi = 0f;
            foreach (var c in Corners(r.bounds)) { var x = picture.Where(c).x; lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); }
            return Mathf.Max(0f, hi - lo);
        }

        /// <summary>Renders the picture when something changed (twice: a canvas made this frame builds its words late), or always (<paramref name="force"/>).</summary>
        public void Draw(bool force = false)
        {
            if (dirty <= 0 && !force) return;
            dirty = Mathf.Max(0, dirty - 1);
            Canvas.ForceUpdateCanvases();
            if (ShipPicture.CanDraw) { if (show != null) show.Draw(); else picture.Camera.Render(); }
        }

        public void Dispose()
        {
            foreach (var mesh in railMeshes) if (mesh) Scrap.Kill(mesh);
            foreach (var go in monitors.Values) if (go) Scrap.OffAndKill(go);
            monitors.Clear();
            if (ship) Scrap.OffAndKill(ship);
            robots?.Dispose();
            lamps.Dispose();
            show?.Dispose();
            picture.Dispose();
        }
    }
}
