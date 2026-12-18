using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEditor;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Proposal only (lights-compare): one scene of the comparison, the live model (as the game builds it) and the baked file (lab_baked.glb, nano_floor_0_baked.glb) at the same place, one shown at a time,
    /// and the camera pose of the screen that shows it. Lab: the room of the Lab screen (Features/Lab/View/LabPicture: turned so the sun is behind the camera, framed by data/labview.json, one stack per gas at its
    /// level, its liquid scaled to the tank's fill, tinted). Ship: the Nano as the Fit screen shows floor 1 (Features/Fit/View/FitPicture: data/fit.json viewAngle, field of view 26, the model filling .9, the hull cut away
    /// just above the deck by an oblique near plane).</summary>
    internal sealed class LightsScene
    {
        public static readonly int[] LabLevels = { 7, 5, 3, 1 };
        public static readonly float[] LabFills = { .8f, .55f, .4f, .2f };

        public string Id;
        public GameObject Live, Baked;
        public float Scale = 1f;
        public Vector3 CamPosition;
        public Quaternion CamRotation;
        public float Fov, Near, Far;
        public Matrix4x4? Projection;
        public Color Background;
        public string Biggest;   // the name of the mesh whose light limit matters most
        public float BakeK;   // the bake's own factor for this model (LightsLamps.Fit)
        public HashSet<Renderer> BakedOnly;   // the renderers the bake covers when it is not the whole model (the ship: floor 1 only)

        public void Pose(Camera cam)
        {
            cam.ResetProjectionMatrix();
            cam.orthographic = false;
            cam.transform.SetPositionAndRotation(CamPosition, CamRotation);
            cam.fieldOfView = Fov; cam.nearClipPlane = Near; cam.farClipPlane = Far;
            cam.backgroundColor = Background;
            if (Projection is { } p) cam.projectionMatrix = p;
        }

        static Dictionary<string, Transform> Nodes(GameObject root)
        {
            var nodes = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            return nodes;
        }

        // ---- the lab

        public static LightsScene Lab(DataSet data, Camera cam, LightsLamps lamps)
        {
            var light = LightTuning.Of(data);
            var look = LabLook.Of(data);
            var set = Resources.Load<ModelSet>("LabModels");
            var live = Object.Instantiate(set.Find("lab"));
            live.name = "lab live";
            ModelParts.Fill(live, set.parts);
            ModelParts.Show(live, Side.Outside, detail: true);
            WorldLook.Finish(live);
            var baked = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LightsLamps.Dir + "lab_baked.glb"));
            baked.name = "lab baked";
            LightsLook.FinishByName(baked, lamps.GasOrder);
            var nodes = Nodes(live);
            for (var g = 0; g < lamps.GasOrder.Count && g < LabLevels.Length; g++)
            {
                var gas = lamps.GasOrder[g];
                for (var l = 1; l <= 10; l++)
                {
                    if (!nodes.TryGetValue($"lab_collector_{gas}_{l}", out var s)) continue;
                    s.gameObject.SetActive(l == LabLevels[g]);
                    if (l != LabLevels[g]) continue;
                    foreach (Transform child in s)
                        if (child.name.StartsWith("part:lab_liquid_")) { var k = child.localScale; child.localScale = new Vector3(k.x, LabFills[g], k.z); }
                }
                foreach (var model in new[] { live, baked }) LightsLook.Tint(model, gas, lamps.GasColour(gas), look.LiquidBase, look.LiquidGlow, look.LampGlow);
            }
            var facing = Facing(light);
            live.transform.rotation = facing; baked.transform.rotation = facing;
            var scene = new LightsScene { Id = "lab", Live = live, Baked = baked, Scale = live.transform.lossyScale.x, Biggest = "lab_room" };
            var dark = FrameStyle.Screen.Fill;
            scene.Background = new Color32(dark.r, dark.g, dark.b, 255);
            scene.FrameLab(cam, nodes, look);
            return scene;
        }

        /// <summary>LabPicture.Facing: a quarter turn so the game's sun shines from behind the camera.</summary>
        static Quaternion Facing(LightTuning light)
        {
            var travel = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f) * Vector3.forward;
            var yaw = Mathf.Atan2(-travel.x, -travel.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f);
        }

        /// <summary>LabPicture.Frame: the camera on the room's open side, the data's tilt and field of view, the room's box filling the picture but for the data's bands.</summary>
        void FrameLab(Camera cam, Dictionary<string, Transform> nodes, LabLook look)
        {
            cam.ResetProjectionMatrix();
            cam.orthographic = false;
            cam.fieldOfView = look.Fov;
            var box = nodes["lab_room"].GetComponent<Renderer>().bounds;
            var back = Live.transform.rotation * Vector3.back;
            back = new Vector3(Mathf.Round(back.x), 0f, Mathf.Round(back.z));
            var pitch = (90f - look.Tilt) * Mathf.Deg2Rad;
            var forward = Vector3.down * Mathf.Sin(pitch) + back * Mathf.Cos(pitch);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) == 0 ? box.min.x : box.max.x, (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z);
            float x0 = look.Side, x1 = 1f - look.Side, y0 = look.Bottom, y1 = 1f - look.Top;
            var target = box.center;
            var distance = box.size.magnitude * 1.5f;
            var tan = Mathf.Tan(look.Fov * 0.5f * Mathf.Deg2Rad);
            for (var round = 0; round < 24; round++)
            {
                cam.transform.position = target - forward * distance;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var c in corners)
                {
                    var v = cam.WorldToViewportPoint(c);
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, v.y); hy = Mathf.Max(hy, v.y);
                }
                var grow = Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0));
                var across = 2f * distance * tan;
                target -= cam.transform.right * (((x0 + x1) - (lx + hx)) * 0.5f * across * cam.aspect) + cam.transform.up * (((y0 + y1) - (ly + hy)) * 0.5f * across);
                distance *= Mathf.Lerp(1f, grow, 0.8f);
            }
            cam.transform.position = target - forward * distance;
            CamPosition = cam.transform.position; CamRotation = cam.transform.rotation;
            Fov = look.Fov; Near = 0.05f; Far = 100f;
        }

        // ---- the ship

        const float FitFov = 26f, FitFill = .9f, Plate = .04f;

        public static LightsScene Ship(DataSet data, Camera cam, LightsLamps lamps)
        {
            var angle = 80f;
            foreach (var t in data.Get(FitTuning.Topic())) if (t.Id == "default") angle = t.ViewAngle;
            var set = Resources.Load<ModelSet>(ModelSet.Ships);
            var live = Nano(set, "nano live");
            var baked = Nano(set, "nano baked");
            Transform oldFloor = null;
            foreach (Transform layer in baked.transform) if (ModelParts.DeckOf(layer.name) == 0) oldFloor = layer;
            var file = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LightsLamps.Dir + "nano_floor_0_baked.glb"));
            var floor = file.transform.Find("nano_floor_0") ?? file.transform;   // a file with one root node imports as that node
            floor.SetParent(oldFloor.parent, false);
            floor.SetLocalPositionAndRotation(oldFloor.localPosition, oldFloor.localRotation);
            floor.localScale = oldFloor.localScale;
            floor.SetSiblingIndex(oldFloor.GetSiblingIndex());
            floor.name = oldFloor.name;
            Object.DestroyImmediate(oldFloor.gameObject);
            if (floor != file.transform) Object.DestroyImmediate(file);
            LightsLook.FinishByName(floor.gameObject, lamps.GasOrder);
            foreach (var r in floor.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var scene = new LightsScene { Id = "ship", Live = live, Baked = baked, Scale = live.transform.lossyScale.y, Background = new Color32(11, 16, 32, 255) };
            scene.BakedOnly = new HashSet<Renderer>(floor.GetComponentsInChildren<Renderer>(true));
            scene.FrameShip(cam, angle);
            return scene;
        }

        /// <summary>The Nano as GameRoot draws the player's ship (library parts, thrusters, the detail layer, the finish), nose up, with floor 1 drawn too (FitPicture.Show(0)).</summary>
        static GameObject Nano(ModelSet set, string name)
        {
            var body = Object.Instantiate(set.Find("nano"));
            body.name = name;
            ModelParts.Fill(body, set.parts);
            ModelParts.Mount(body, set.parts, "engine_", "part:thruster");
            ModelParts.Show(body, Side.Outside, detail: true);
            WorldLook.Finish(body);
            body.transform.SetPositionAndRotation(Vector3.zero, SimSpace.Facing(Mathf.PI / 2f));
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return body;
        }

        static Bounds BoundsOf(IEnumerable<Renderer> renderers, bool drawnOnly)
        {
            var b = new Bounds();
            var first = true;
            foreach (var r in renderers)
            {
                if (drawnOnly && !r.enabled) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>FitPicture's framing (behind and above at the data's angle, the whole model filling .9, centred) and its cut (Show(0): floor 1 drawn, the near plane just above its walls).</summary>
        void FrameShip(Camera cam, float angle)
        {
            Transform deck = null;
            foreach (Transform layer in Live.transform) if (ModelParts.DeckOf(layer.name) == 0) deck = layer;
            var outside = BoundsOf(Live.GetComponentsInChildren<Renderer>(), true);
            var deckRenderers = deck.GetComponentsInChildren<Renderer>(true);
            var inside = BoundsOf(deckRenderers, false);
            foreach (var r in deckRenderers) r.enabled = true;
            foreach (Transform layer in Baked.transform) if (ModelParts.DeckOf(layer.name) == 0) foreach (var r in layer.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            var floorY = inside.min.y + Plate * Scale;
            var storey = inside.max.y - floorY;
            Biggest = null;
            var most = 0;
            foreach (var r in deckRenderers)
                if (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.triangles.Length > most) { most = f.sharedMesh.triangles.Length; Biggest = r.name; }
            var b = outside;
            b.Encapsulate(inside);
            cam.ResetProjectionMatrix();
            cam.orthographic = false;
            cam.fieldOfView = FitFov;
            var rotation = Quaternion.Euler(angle, 0f, 0f);
            var centre = b.center;
            var corners = new Vector3[8];
            for (var i = 0; i < 8; i++) corners[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var distance = b.extents.magnitude * 4f;
            for (var pass = 0; pass < 4; pass++)
            {
                float lo = b.extents.magnitude * .5f, hi = b.extents.magnitude * 40f;
                for (var step = 0; step < 30; step++)
                {
                    distance = (lo + hi) / 2f;
                    cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
                    if (Span(cam, corners, out _) > FitFill) lo = distance; else hi = distance;
                }
                distance = hi;
                cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
                Span(cam, corners, out var middle);
                var off = middle - new Vector2(.5f, .5f);
                var depth = cam.transform.InverseTransformPoint(b.center).z;
                var h = 2f * depth * Mathf.Tan(FitFov * .5f * Mathf.Deg2Rad);
                centre += cam.transform.right * (off.x * h * cam.aspect) + cam.transform.up * (off.y * h);
            }
            cam.transform.SetPositionAndRotation(centre - rotation * Vector3.forward * distance, rotation);
            cam.nearClipPlane = Mathf.Max(.05f, distance * .2f);
            cam.farClipPlane = distance * 3f;
            CamPosition = cam.transform.position; CamRotation = cam.transform.rotation;
            Fov = FitFov; Near = cam.nearClipPlane; Far = cam.farClipPlane;
            var cut = new Plane(Vector3.down, new Vector3(0f, floorY + storey * 1.02f, 0f));
            var m = cam.worldToCameraMatrix;
            var n = m.MultiplyVector(cut.normal).normalized;
            var p = m.MultiplyPoint(cut.ClosestPointOnPlane(cam.transform.position));
            Projection = cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
        }

        static float Span(Camera cam, Vector3[] points, out Vector2 middle)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            foreach (var p in points)
            {
                var v = cam.WorldToViewportPoint(p);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            middle = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
            return Mathf.Max(x1 - x0, y1 - y0);
        }
    }
}
