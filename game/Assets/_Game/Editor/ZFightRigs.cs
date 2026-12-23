using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using UnityEditor;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The cameras of <see cref="ZFightShot"/>, each with the near and far plane, the angle and the place in the world of the camera it copies, and the models as the game puts them together. The same numbers are in art/zfight.py.</summary>
    public static class ZFightRigs
    {
        public struct Rig
        {
            public string Name;
            public float Fov, Near, Far, Distance;
            public Vector3 Forward, World, Look;   // Look: the middle of the model from its origin
        }

        const float Fit = 1.02f;

        static float Reach(float radius, float fov) => radius / Mathf.Sin(fov * .5f * Mathf.Deg2Rad) * Fit;
        static Vector3 Down(float degrees, float yaw = 0f) => Quaternion.Euler(degrees, yaw, 0f) * Vector3.forward;

        /// <summary>The flight camera fully zoomed out and at normal height (GameCamera, data/camera.json zoomMax).</summary>
        static IEnumerable<Rig> Flight()
        {
            var max = ModelSetups.Data().Get(CameraTuning.Topic())[0].ZoomMax;
            var far = new Vector3(0f, GameCamera.Height, -GameCamera.Back);
            foreach (var (name, zoom) in new[] { ("flight-out", max), ("flight", 1f) })
                yield return new Rig { Name = name, Fov = GameCamera.Fov, Near = 1f, Far = CameraRig.Far, Distance = far.magnitude * zoom, Forward = -far.normalized, World = new Vector3(310f, 0f, -190f) };
        }

        /// <summary>The model viewer framing the model, turned by hand (DebugMenu/ModelViewer: near = 1% of the distance).</summary>
        static IEnumerable<Rig> Viewer(float radius)
        {
            foreach (var (name, pitch, yaw, zoom) in new[] { ("viewer", 50f, 0f, 1f), ("viewer-side", 12f, 130f, 1f), ("viewer-low", -50f, 40f, 1f), ("viewer-far", 50f, 0f, 4f) })
            {
                var d = Reach(radius, 40f) * zoom;
                yield return new Rig { Name = name, Fov = 40f, Near = Mathf.Max(.001f, d * .01f), Far = (d + radius) * 20f, Distance = d, Forward = Down(pitch, yaw) };
            }
        }

        /// <summary>The 3D pictures' stage, at its place furthest from the origin (ShipPicture): the Garage's and the trade hall's near plane at 0.3 of the distance, Fit's at 0.2.</summary>
        static Rig Picture(string name, float radius, float fov, float near, float pitch, float yaw)
        {
            var d = Reach(Mathf.Max(radius, 4f), fov);   // a module on its pedestal is a small part of the hall: closer, the rounding out here alone would move its outlines
            return new Rig { Name = name, Fov = fov, Near = d * near, Far = name == "garage" ? 400f : d * 3f, Distance = d, Forward = Down(pitch, yaw), World = new Vector3(ShipPicture.StageX + ShipPicture.StageStep * (ShipPicture.LastLayer - ShipPicture.FirstLayer), 0f, ShipPicture.StageZ) };
        }

        public static IEnumerable<Rig> Every(float radius) =>
            Flight().Concat(Viewer(radius)).Append(Picture("garage", radius, 34f, .3f, 30f, 145f)).Append(Picture("fit", radius, 26f, .2f, 80f, 0f));

        /// <summary>The cameras that show this model: a deck only Fit and the viewer, a ship all of them, a room its own screen's, the rest flight and the viewer.</summary>
        public static IEnumerable<Rig> For(string id, GameObject body)
        {
            var box = ModelParts.BoundsOf(body);
            var look = box.center - body.transform.position;   // before the pictures move it
            var path = AssetDatabase.GetAssetPath(ModelSetups.Load(id.Split(':')[0]));
            bool deck = id.Contains(":"), ship = path.Contains("/Ships/"), room = path.Contains("/Places/") || path.Contains("/Lab/"), gear = path.Contains("/Gear/");
            foreach (var r in Every(Mathf.Max(.05f, box.extents.magnitude)))
            {
                var flight = r.Name.StartsWith("flight", System.StringComparison.Ordinal);
                if (flight && (deck || room) || r.Name == "garage" && (deck || !ship && !gear && !room) || r.Name == "fit" && !ship && !gear) continue;
                var rig = r;
                rig.Look = look;
                yield return rig;
            }
        }

        /// <summary>What the picture shows at (<paramref name="x"/>, <paramref name="y"/>, 0 to 1 from the bottom left): the part and its place in the model as Blender has it (cells: x right, y to the nose, z up); null: nothing.</summary>
        public static string Spot(GameObject body, (Vector3 at, Quaternion turn, Vector3 place) eye, Rig rig, float x, float y, float aspect)
        {
            foreach (var f in body.GetComponentsInChildren<MeshFilter>())
                if (f.GetComponent<Renderer>().enabled && !f.GetComponent<MeshCollider>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            body.transform.position = eye.place;
            Physics.SyncTransforms();
            var t = Mathf.Tan(rig.Fov * .5f * Mathf.Deg2Rad);
            var ray = eye.turn * new Vector3((x * 2f - 1f) * t * aspect, (y * 2f - 1f) * t, 1f).normalized;
            if (!Physics.Raycast(eye.at, ray, out var hit, rig.Far)) return null;
            var p = body.transform.InverseTransformPoint(hit.point);
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} ({1:0.0}, {2:0.0}, {3:0.0})", hit.collider.name, -p.x, -p.z, p.y);
        }

        /// <summary>A model as the game draws it: "maxf" the player's ship from outside (thrusters, a gun on every laser slot, the detail layer), "maxf:1" its second deck alone. Null when there is none.</summary>
        public static GameObject Body(string id)
        {
            var cut = id.Split(':');
            var model = ModelSetups.Load(cut[0]);
            if (!model) return null;
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(ModelSetups.Parts);
            var own = System.IO.Path.ChangeExtension(AssetDatabase.GetAssetPath(model), null) + "_parts.glb";
            var go = Object.Instantiate(model);
            go.name = id;
            ModelParts.Fill(go, AssetDatabase.LoadAssetAtPath<GameObject>(own) is { } o && o ? o : parts);
            if (ModelParts.HasInside(go))
            {
                ModelParts.Mount(go, parts, "engine_", "part:thruster");
                var gun = ModelSetups.Load(ModelSetups.Data().Get(ModuleKind.Topic()).First(k => k.Kind == SlotKind.Outer).Model);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (ModelParts.IsAnchor(t.name, "laser_")) ModelParts.Fill(Object.Instantiate(gun, t, false), parts);
            }
            ModelParts.Show(go, Side.Outside, true);
            if (cut.Length > 1) ModelParts.ShowInterior(go, int.Parse(cut[1]));
            WorldLook.Finish(go);
            go.transform.rotation = Quaternion.Euler(0f, SimSpace.ModelYaw, 0f);   // the nose north, as the game turns models
            return go;
        }
    }
}
