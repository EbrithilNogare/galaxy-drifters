using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Missions.View
{
    /// <summary>The hologram: a see-through disc with a few thin rings in the hologram cyan over a faint cone of light from the table, the system's star in its colour (a black hole: a dark ball in an amber ring),
    /// and on it the things of the scene, each a small real model (a station, a miners' ship, an enemy, an ore rock), a gem for a hidden place or an arrow head for the player, floating over a ring of light:
    /// amber where to go now, cyan the rest.</summary>
    sealed partial class HoloTable
    {
        static readonly Color32 Cyan = Palette.Holo, Amber = Palette.Chosen;

        sealed class Mark
        {
            public GameObject Body, Ring, Tether, Glow;
            public Vector3 At, Scale;       // where the body stands when built and its scale then
            public Rect Box;                // in the picture, x 0..1 from the left, y from the top
            public float Ringed;            // the ring's radius (world units)
        }

        readonly List<Mark> marks = new List<Mark>();
        readonly List<Object> made = new List<Object>();        // the scene's own objects, meshes and materials
        readonly List<Object> baseMade = new List<Object>();   // the disc's, kept for the table's life
        Transform holo, discRoot, sceneRoot;
        Shader shader;
        Mesh ringMesh, cardMesh, ballMesh;
        TableScene scene;

        public TableScene Scene => scene;

        /// <summary>The star's shown colour (the tests read it).</summary>
        public Color32 StarColour { get; private set; }

        Material Ink(Color32 colour, float alpha, bool add, List<Object> into, float dash = 0f, float speed = 0f, bool glow = false)
        {
            var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_Color", new Color(colour.r / 255f, colour.g / 255f, colour.b / 255f, alpha));
            m.SetFloat("_Add", add ? 1f : 0f); m.SetFloat("_Dash", dash); m.SetFloat("_Speed", speed); m.SetFloat("_Glow", glow ? 1f : 0f);
            into.Add(m);
            return m;
        }

        GameObject Shape(string name, Transform parent, Mesh mesh, Material material, Vector3 at, Quaternion turn, Vector3 scale, List<Object> into, int order = 0)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = picture.Layer };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, turn);
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingOrder = order;
            into.Add(go);
            return go;
        }

        Mesh Keep(Mesh mesh, List<Object> into) { into.Add(mesh); return mesh; }

        /// <summary>The disc, its rings and the cone of light under it, and the lamp that lights the things from the projector.</summary>
        void BuildBase()
        {
            shader = Resources.Load<Shader>("HoloTable");
            if (!shader) { Debug.LogError("Missions: Resources/HoloTable.shader is missing"); return; }
            // under the hologram the table must not outshine what stands on it: its lenses barely glow, and the table's metal is rough (smooth, the lamps made white streaks on the well's floor)
            foreach (var lens in ModelTint.Own(room.gameObject, "light_blue").Values)
            {
                ModelTint.Glow(lens, (Color)Cyan * .035f);
                ModelTint.Surface(lens, (Color)Cyan * .05f);
                if (lens.HasProperty("roughnessFactor")) lens.SetFloat("roughnessFactor", .95f);
                baseMade.Add(lens);
            }
            foreach (var part in room.GetComponentsInChildren<Transform>(true))
                if (part.name == "table_body")
                    foreach (var metal in ModelTint.Own(part.gameObject, "metal_black", "metal_dark", "metal_mid").Values)
                    {
                        if (metal.HasProperty("roughnessFactor")) metal.SetFloat("roughnessFactor", .95f);
                        baseMade.Add(metal);
                    }
            ringMesh = Keep(HoloShapes.Band(.84f, 1f, 1f, 1f), baseMade);
            cardMesh = Keep(HoloShapes.Card(), baseMade);
            ballMesh = Keep(HoloShapes.Ball(), baseMade);
            holo = new GameObject("Mission hologram") { layer = picture.Layer }.transform;
            baseMade.Add(holo.gameObject);
            var flat = Quaternion.LookRotation(back, Vector3.up);
            discRoot = new GameObject("Disc") { layer = picture.Layer }.transform;
            discRoot.SetParent(holo, false);
            discRoot.SetPositionAndRotation(origin, flat);
            discRoot.localScale = Vector3.one * radius;
            void Layer(string name, Mesh mesh, Color32 colour, float alpha, float lift = 0f) =>
                Shape(name, discRoot, Keep(mesh, baseMade), Ink(colour, alpha, true, baseMade), origin + Vector3.up * (lift * radius), flat, Vector3.one, baseMade, -1);
            // smoked glass first: the table's lenses under the disc would outshine what stands on it
            Shape("Smoked glass", discRoot, Keep(HoloShapes.Band(0f, 1f, .45f, .35f), baseMade), Ink(Palette.Glass, 1f, false, baseMade), origin, flat, Vector3.one, baseMade, -2);
            Layer("Glass", HoloShapes.Band(0f, 1f, .02f, .1f), Cyan, 1f);
            Layer("Rim", HoloShapes.Band(.984f, 1f, 1f, 1f), Cyan, .6f, .001f);
            Layer("Rim glow", HoloShapes.Band(.88f, 1f, 0f, 1f), Cyan, .09f, .002f);
            Layer("Ring inner", HoloShapes.Band(tuning.Inner - .006f, tuning.Inner, 1f, 1f), Cyan, .2f, .001f);
            Layer("Ring edge", HoloShapes.Band(tuning.Edge - .005f, tuning.Edge, 1f, 1f), Cyan, .15f, .001f);
            Layer("Ticks", HoloShapes.Ticks(72, .03f, .006f), Cyan, .35f, .003f);
            var under = origin.y - hub.y;
            Shape("Beam", holo, Keep(HoloShapes.Band(.52f * radius, .985f * radius, .16f, 0f, -under, 0f), baseMade), Ink(Cyan, .6f, true, baseMade), origin, flat, Vector3.one, baseMade);
            var lamp = new GameObject("Projector lamp") { layer = picture.Layer };
            lamp.transform.SetParent(holo, false);
            lamp.transform.position = origin + (Vector3.up * .55f - back * .45f) * radius;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color32(0xff, 0xf4, 0xe8, 255);   // near white: the things keep their own colours
            light.range = radius * 3f; light.intensity = .4f * radius * radius; light.shadows = LightShadows.None;
        }

        // ---- the scene

        /// <summary>Puts the scene's things on the disc. <paramref name="build"/>: the hologram builds itself again.</summary>
        public void Show(TableScene next, bool build)
        {
            Clear();
            scene = next;
            if (!shader) return;
            sceneRoot = new GameObject("Scene") { layer = picture.Layer }.transform;
            sceneRoot.SetParent(holo, false);
            made.Add(sceneRoot.gameObject);
            if (next.Charted && next.Hole) Star(next);   // the hologram shows what the task needs: a star only when it is the black hole to cross
            for (var i = 0; i < next.Things.Count; i++) marks.Add(Make(next, i));
            Course(next);
            if (build) age = 0f;
            Grow();
            dirty = 2;
        }

        /// <summary>The same things with other words or orders: nothing is made again.</summary>
        public void Retell(TableScene same) => scene = same;

        void Star(TableScene s)
        {
            var at = origin + Vector3.up * (.11f * radius);
            var turn = picture.Camera.transform.rotation;
            var core = ColorUtility.TryParseHtmlString(s.StarCore, out var c) ? (Color32)c : new Color32(255, 242, 204, 255);
            var edge = ColorUtility.TryParseHtmlString(s.StarEdge, out var e) ? (Color32)e : new Color32(255, 176, 96, 255);
            StarColour = core;
            var ink = s.Hole ? new Color32(2, 3, 6, 255) : core;
            var middle = picture.Where(at);
            var across = Mathf.Abs(picture.Where(at + right * (.14f * radius)).x - middle.x);
            var down = across * picture.Texture.width / picture.Texture.height;
            StarBox = new Rect(middle.x - across, middle.y - down, 2f * across, 2f * down);
            Shape("Star", sceneRoot, ballMesh, Ink(ink, 1f, false, made), at, Quaternion.identity, Vector3.one * (.075f * radius), made, 8);   // over a course that passes it
            if (s.Hole) Shape("Hole rim", sceneRoot, ringMesh, Ink(Amber, .9f, true, made), at, turn * Quaternion.Euler(-90f, 0f, 0f), Vector3.one * (.12f * radius), made, 9);
            Shape("Star glow", sceneRoot, cardMesh, Ink(s.Hole ? Amber : edge, s.Hole ? .35f : .9f, true, made, glow: true), at - turn * Vector3.forward * (.09f * radius), turn, Vector3.one * (.55f * radius), made, 2);
            Shape("Star light", sceneRoot, cardMesh, Ink(s.Hole ? Amber : edge, .45f, true, made, glow: true), origin + Vector3.up * (.004f * radius), Quaternion.Euler(90f, 0f, 0f), Vector3.one * (.7f * radius), made);
        }

        /// <summary>The disc wipes out from the middle, then the things rise on it.</summary>
        void Grow()
        {
            if (!discRoot) return;
            var k = tuning.RebuildSeconds > 0f ? Mathf.Clamp01(age / tuning.RebuildSeconds) : 1f;
            discRoot.localScale = Vector3.one * (radius * Ease(k / .6f));
            var up = Ease((k - .35f) / .65f);
            for (var i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                m.Body.transform.position = m.At + Vector3.down * ((1f - up) * .14f * radius);
                m.Body.transform.localScale = m.Scale * up;
                m.Body.SetActive(up > 0f);
                m.Ring.transform.localScale = Vector3.one * (m.Ringed * up);
                m.Tether.SetActive(up > .99f);
                if (m.Glow) m.Glow.SetActive(up > .99f);
            }
            for (var i = 0; i < ribbons.Count; i++) ribbons[i].SetActive(k > .99f);
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        /// <summary>The room thing <paramref name="i"/> takes in the picture (x 0..1 from the left, y from the top), built.</summary>
        public Rect Box(int i) => marks[i].Box;

        /// <summary>Where the foot of thing <paramref name="i"/> is in the picture.</summary>
        public Vector2 Foot(int i) => picture.Where(On(scene.Things[i].Disc));

        /// <summary>The room the star and its glow take in the picture.</summary>
        public Rect StarBox { get; private set; }

        /// <summary>Where the front of the disc's rim is in the picture: the name of another system stands there.</summary>
        public Vector2 FrontRim => picture.Where(On(new Vec2(0f, -1f)));

        /// <summary>The thing a press at (x, y) of the picture hits (0..1 from the top left), each at least <paramref name="minW"/> × <paramref name="minH"/> (shares of the picture); -1: none.</summary>
        public int Hit(float x, float y, float minW, float minH)
        {
            var best = -1;
            var near = float.MaxValue;
            var at = new Vector2(x, y);
            for (var i = 0; i < marks.Count; i++)
            {
                var r = marks[i].Box;
                float w = Mathf.Max(r.width, minW), h = Mathf.Max(r.height, minH);
                if (!new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h).Contains(at)) continue;
                var d = (r.center - at).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        void Clear()
        {
            foreach (var o in made) Scrap.Kill(o);
            made.Clear(); marks.Clear(); ribbons.Clear();
            sceneRoot = null;
        }

        void ClearBase()
        {
            foreach (var o in baseMade) Scrap.Kill(o);
            baseMade.Clear();
        }
    }
}
