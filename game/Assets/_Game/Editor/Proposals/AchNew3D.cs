using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEditor;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Achievements 11, 14, 19: new rules in 3D (a medal cabinet, brass plates on a bulkhead, marks painted on your own hull). Each scene is built far from the game's world with its own camera,
    /// which HudShot draws as "the world"; the words are the GUI over it, placed where the 3D things land on the screen.</summary>
    public static partial class AchR4
    {
        static Camera cam3;
        static readonly List<(A a, Vector3 at)> Spots = new List<(A, Vector3)>();
        static readonly Vector3 Far = new Vector3(5000f, 0f, 5000f);

        static GameObject Stage(out Camera cam, Color sky, float fov)
        {
            Spots.Clear();
            var root = new GameObject("R4 stage");
            root.transform.position = Far;
            var go = new GameObject("R4 camera");
            go.transform.SetParent(root.transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky; cam.fieldOfView = fov; cam.nearClipPlane = .1f; cam.farClipPlane = 200f;
            cam3 = cam;
            return root;
        }

        static void Clear3D(Camera cam) { if (cam) Object.DestroyImmediate(cam.transform.parent.gameObject); }

        public static Material Mat(Color c, float metal, float smooth, Color? glow = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); }
            return m;
        }

        public static GameObject Box(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Material m, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localScale = size; go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static void Lamp(Transform parent, LightType type, Vector3 at, Vector3 look, Color c, float intensity, float range, float angle = 60f)
        {
            var go = new GameObject("R4 lamp");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.rotation = Quaternion.LookRotation(look);
            var l = go.AddComponent<Light>();
            l.type = type; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = angle; l.shadows = LightShadows.None;
        }

        /// <summary>A game model (Art/Models/&lt;path&gt;.glb) with the game's finish, scaled so its largest side is <paramref name="size"/>, standing on <paramref name="at"/>.</summary>
        public static GameObject Model(Transform parent, string path, Vector3 at, float size, Vector3 euler, Material dark = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/" + path + ".glb");
            if (!src) { Debug.LogError("R4: no model " + path); return null; }
            var go = (GameObject)Object.Instantiate(src, parent);
            WorldLook.Finish(go);
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one;
            var b = ModelParts.BoundsOf(go);
            var k = size / Mathf.Max(.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            go.transform.localScale = Vector3.one * k;
            b = ModelParts.BoundsOf(go);
            go.transform.position += parent.TransformPoint(at) - new Vector3(b.center.x, b.min.y, b.center.z);
            if (dark) foreach (var r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (var i = 0; i < ms.Length; i++) ms[i] = dark; r.sharedMaterials = ms; }
            return go;
        }

        /// <summary>Where a 3D point lands in the GUI's units (from the screen's top-left corner).</summary>
        static Vector2 OnScreen(RectTransform art, Vector3 world)
        {
            var v = cam3.WorldToViewportPoint(world);
            return new Vector2(v.x * art.sizeDelta.x, (1f - v.y) * art.sizeDelta.y);
        }

        static RectTransform Art(RectTransform content) => (RectTransform)content.parent.parent;

        // ---- 11: the medal cabinet

        static Camera Shelf3D(out Camera cam)
        {
            var root = Stage(out cam, new Color(.02f, .025f, .035f), 28f).transform;
            Box(root, PrimitiveType.Cube, new Vector3(0, 0, 1.2f), new Vector3(16, 9, .2f), Mat(new Color(.07f, .085f, .11f), .3f, .35f));
            var shelf = Mat(new Color(.16f, .17f, .19f), .8f, .55f);
            Material gold = Mat(new Color(1f, .68f, .12f), .7f, .65f, new Color(.25f, .14f, .01f)), steel = Mat(new Color(.42f, .47f, .53f), .6f, .5f), dark = Mat(new Color(.06f, .065f, .075f), .2f, .3f);
            for (var row = 0; row < 4; row++)
            {
                var y = 2.55f - row * 1.85f;
                Box(root, PrimitiveType.Cube, new Vector3(0, y - .62f, .3f), new Vector3(13.4f, .1f, 1.6f), shelf);
                Box(root, PrimitiveType.Cube, new Vector3(0, y - .55f, -.46f), new Vector3(13.4f, .04f, .04f), Mat(Color.black, 0, 0, new Color(.25f, .5f, .6f)));
                for (var i = 0; i < 5; i++)
                {
                    var a = All[row * 5 + i]; var x = -5.2f + i * 2.6f;
                    var m = a.Got ? gold : a.count > 0 ? steel : dark;
                    Box(root, PrimitiveType.Cylinder, new Vector3(x, y, .35f), new Vector3(.95f, .05f, .95f), m, new Vector3(-80, 0, 0));
                    Box(root, PrimitiveType.Cylinder, new Vector3(x, y, .33f), new Vector3(.7f, .055f, .7f), a.Got ? Mat(new Color(.7f, .48f, .15f), 1f, .6f) : m, new Vector3(-80, 0, 0));
                    Box(root, PrimitiveType.Cube, new Vector3(x, y - .5f, .5f), new Vector3(.5f, .12f, .25f), shelf);
                    if (a.count > 0) Box(root, PrimitiveType.Cube, new Vector3(x, y + .55f, .45f), new Vector3(.32f, .5f, .02f), Mat((Color)KindColour(a.kind) * .8f, 0, .3f));
                    Spots.Add((a, root.TransformPoint(new Vector3(x, y, .3f))));
                }
                Lamp(root, LightType.Point, new Vector3(-3.5f, y + .6f, -2.2f), Vector3.forward, new Color(1f, .9f, .75f), 7f, 8f); Lamp(root, LightType.Point, new Vector3(3.5f, y + .6f, -2.2f), Vector3.forward, new Color(1f, .9f, .75f), 7f, 8f);
            }
            cam.transform.localPosition = new Vector3(0, .1f, -16.5f);
            cam.transform.LookAt(root.TransformPoint(new Vector3(0, .1f, 0)));
            return cam;
        }

        static void ShelfLabels(RectTransform content, float w, float h)
        {
            var art = Art(content);
            foreach (var (a, at) in Spots)
            {
                var p = OnScreen(art, at);
                Ico(art, Icon(a), p.x, p.y, 1.2f, a.Got ? new Color32(60, 38, 8, 230) : a.count > 0 ? new Color32(30, 36, 44, 200) : new Color32(40, 44, 50, 160));
                Kit.Text(art, a.name, p.x, p.y + 34, a.Got ? Palette.GoldText : a.count > 0 ? Palette.Normal : Palette.Dim, 1, .5f, TextLook.Rim);
                if (!a.Got) Kit.Text(art, Progress(a), p.x, p.y + 48, Palette.Dim, 1, .5f, TextLook.Rim);
            }
        }

        // ---- 14: brass plates on a bulkhead

        static Camera Plates3D(out Camera cam)
        {
            var root = Stage(out cam, new Color(.01f, .012f, .02f), 30f).transform;
            var wall = Mat(new Color(.13f, .15f, .17f), .7f, .4f);
            Box(root, PrimitiveType.Cube, new Vector3(0, 0, .3f), new Vector3(18, 10, .2f), wall);
            var seam = Mat(new Color(.03f, .035f, .04f), .5f, .3f);
            for (var i = -2; i <= 2; i++) Box(root, PrimitiveType.Cube, new Vector3(i * 3.6f, 0, .19f), new Vector3(.05f, 10, .02f), seam);
            Material brass = Mat(new Color(.78f, .6f, .28f), .95f, .62f), steel = Mat(new Color(.34f, .37f, .41f), .85f, .35f), dull = Mat(new Color(.18f, .2f, .22f), .7f, .25f), rivet = Mat(new Color(.5f, .52f, .55f), 1f, .6f);
            for (var i = 0; i < All.Length; i++)
            {
                var a = All[i]; float x = -5.8f + (i % 5) * 2.9f, y = 2.6f - (i / 5) * 1.75f;
                Box(root, PrimitiveType.Cube, new Vector3(x, y, .12f), new Vector3(2.5f, 1.35f, .1f), a.Got ? brass : a.count > 0 ? steel : dull);
                foreach (var (dx, dy) in new[] { (-1.1f, .52f), (1.1f, .52f), (-1.1f, -.52f), (1.1f, -.52f) })
                    Box(root, PrimitiveType.Sphere, new Vector3(x + dx, y + dy, .06f), Vector3.one * .1f, rivet);
                Spots.Add((a, root.TransformPoint(new Vector3(x, y, .05f))));
            }
            Lamp(root, LightType.Point, new Vector3(-10f, 3f, -2f), Vector3.forward, new Color(1f, .82f, .6f), 30f, 30f);
            Lamp(root, LightType.Point, new Vector3(7f, -4f, -5f), Vector3.forward, new Color(.5f, .7f, 1f), 6f, 20f);
            cam.transform.localPosition = new Vector3(-3.2f, .4f, -17f);
            cam.transform.LookAt(root.TransformPoint(new Vector3(.2f, 0f, 0)));
            return cam;
        }

        static void PlateLabels(RectTransform content, float w, float h)
        {
            var art = Art(content);
            foreach (var (a, at) in Spots)
            {
                var p = OnScreen(art, at);
                Color32 ink = a.Got ? new Color32(48, 30, 6, 255) : a.count > 0 ? new Color32(200, 210, 220, 220) : new Color32(120, 128, 138, 180);
                Ico(art, Icon(a), p.x - 52, p.y - 2, .9f, ink);
                Kit.Text(art, a.name, p.x - 34, p.y - 13, ink, 1);
                Kit.Text(art, a.Got ? KindName(a.kind) : Progress(a), p.x - 34, p.y + 3, Palette.A(ink, .75f), 1);
            }
        }
    }
}
