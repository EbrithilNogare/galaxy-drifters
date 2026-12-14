using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.EditorTools;
using GD.Features.Combat.View;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Beam, round 4: the player's laser on a crew ship below it on the screen (south, nearer the camera), as today, why it looks wrong, and ten ways out →
    /// out/unity/r4/beam/NN-id.png at 1920 × 1080. Today's beam is the game's own; the variants hide the game's effects and draw their own ribbon with GD/R4/Beam.</summary>
    public static class BeamR4
    {
        const string Topic = "beam";
        static readonly Vec2 Offset = new Vec2(1.5f, -9f);
        static readonly Color Glow = new Color(0.30f, 0.78f, 1f), Core = Color.Lerp(new Color(0.30f, 0.78f, 1f), Color.white, 0.7f);
        static readonly List<Object> Made = new List<Object>();
        static Material beam, flare;

        public static void Shots(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            root.Driver.Step(30);   // the crews come in after the first ticks
            var fighters = sim.World.Find<Fighter>();
            int crew = 0;
            for (int id = sim.World.NextId - 1; id >= 1 && crew == 0; id--) if (sim.World.Alive(id) && fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Find<Wreck>().Has(id)) crew = id;
            if (crew == 0) { Debug.LogError("R4 beam: no crew ship"); return; }
            sim.World.Bodies.Get(1) = Body.At(new Vec2(-40f, -30f));   // away from the station, so the picture is only the two ships
            var at = sim.World.Bodies.Get(1).Pos;
            fighters.Get(crew).Shield = 0; fighters.Get(crew).ShieldDown = 100000;
            sim.Send(new Command(Features.Combat.Sim.Combat.Focus, crew));
            sim.Send(new Command(Features.Combat.Sim.Combat.Fire, crew));
            var view = Object.FindAnyObjectByType<GameCamera>();
            view.SetZoom(0.6f);
            for (var i = 0; i < 24; i++)
            {
                sim.World.Bodies.Get(crew) = Body.At(at + Offset);
                sim.World.Bodies.Get(1) = Body.At(at);
                fighters.Get(crew).Shield = 0;
                root.Driver.Step(1);
                ref var f = ref fighters.Get(crew);
                f.Beaming = false; f.Firing = false; f.Target = 0;   // the crew ship does not shoot back: one beam in the picture
                Snapshot.DrawAll(root);
                view.LookAt(SimSpace.ToWorld(at + Offset * 0.5f));
            }
            beam = new Material(R4.Shader("R4Beam")); flare = new Material(R4.Shader("R4Flare"));
            var me = root.Bodies.Of(1); var them = root.Bodies.Of(crew);
            var gun = Gun(me);
            var mine = HullHit.Of(me.gameObject); var theirs = HullHit.Of(them.gameObject);
            var g = gun ? gun.position : me.position;
            var hit = theirs.Cast(g, them.position, out var h) ? h : them.position;
            Debug.Log($"R4 beam: gun {g} hit {hit} me {me.position} them {them.position} boxes {mine.Boxes}/{theirs.Boxes}");
            R4.Render(cam, 1920, 1080, Topic, "00-today");
            var effects = Effects();
            // why: the parts of today's beam that a hull hides, in magenta
            Variant(cam, effects, "00-why", () => { Ribbon(Start(g, hit), hit, 1.9f, 4); Ribbon(Start(g, hit), hit, 1.9f, 5, magenta: true); });
            var edge = mine.Cast(them.position, g, out var e) ? e : g;   // where the line to the target leaves our own hull
            var top = Top(theirs, hit, g);
            Variant(cam, effects, "01-hull-edge", () => { Ribbon(edge, hit, 1.9f, 4); Flare(hit, 2.2f, 4); });
            Variant(cam, effects, "02-on-top", () => { Ribbon(Start(g, hit), hit, 1.9f, 8); Flare(hit, 2.2f, 8); });
            Variant(cam, effects, "03-visible-face", () => { Ribbon(edge, top, 1.9f, 8); Flare(top, 2.4f, 8); });
            Variant(cam, effects, "04-arc", () => { Arc(edge, top); Flare(top, 2.4f, 8); });
            Variant(cam, effects, "05-pulses", () => { var r = Ribbon(edge, top, 1.6f, 8); r.SetFloat("_Dash", Vector3.Distance(edge, top) / 1.1f); r.SetFloat("_DashOn", 0.5f); Flare(top, 2f, 8); });
            Variant(cam, effects, "06-fade-own-hull", () => { var r = Ribbon(Start(g, hit), hit, 1.9f, 8); r.SetFloat("_Fade", Mathf.Clamp01(3.2f / Vector3.Distance(g, hit))); Flare(hit, 2.2f, 8); });
            Variant(cam, effects, "08-needle", () => { var r = Ribbon(edge, top, 0.6f, 8); r.SetFloat("_CoreW", 0.45f); r.SetFloat("_Bright", 1.6f); Flare(top, 1.4f, 8); });
            Variant(cam, effects, "09-flares", () => { Ribbon(Start(g, hit), hit, 1.9f, 4); Flare(g + Vector3.up * 0.6f, 3.2f, 8); Flare(hit, 4.2f, 8); });
            var rim = them.position + (g - them.position).normalized * Radius(them) + Vector3.up * 0.5f;
            Variant(cam, effects, "10-outline-stop", () => { Ribbon(edge, rim, 1.9f, 8); Ring(them, g); });
            // turn to face: the ship's nose (and its gun) points at the target, so the beam leaves from the front
            var turn = me.rotation;
            var aim = Vector3.ProjectOnPlane(them.position - me.position, Vector3.up).normalized;
            me.rotation = Quaternion.LookRotation(-aim, Vector3.up);
            if (gun) gun.rotation = Quaternion.LookRotation(-Vector3.ProjectOnPlane(them.position - gun.position, Vector3.up).normalized, Vector3.up);
            var g2 = gun ? gun.position : me.position;
            var edge2 = HullHit.Of(me.gameObject).Cast(them.position, g2, out var e2) ? e2 : g2;
            var top2 = Top(theirs, theirs.Cast(g2, them.position, out var h2) ? h2 : them.position, g2);
            Variant(cam, effects, "07-face-target", () => { Ribbon(edge2, top2, 1.9f, 8); Flare(top2, 2.4f, 8); });
            me.rotation = turn;
            Object.DestroyImmediate(beam); Object.DestroyImmediate(flare);
        }

        static Transform Gun(Transform ship)
        {
            foreach (var t in ship.GetComponentsInChildren<Transform>(true)) if (ModelParts.IsAnchor(t.name, "laser_") && t.childCount > 0) return t.GetChild(0);
            return null;
        }

        static float Radius(Transform model) { var b = ModelParts.BoundsOf(model.gameObject).extents; return Mathf.Max(b.x, b.z); }

        /// <summary>Where today's beam starts: a metre out of the gun toward the target, 0.4 up (CombatView.Burn).</summary>
        static Vector3 Start(Vector3 g, Vector3 hit) => g + (hit - g).normalized * 1f + Vector3.up * 0.4f;

        /// <summary>The point of the target's top seen from above, a little inside the side the beam meets.</summary>
        static Vector3 Top(HullHit hull, Vector3 side, Vector3 from)
        {
            var into = Vector3.ProjectOnPlane(side - from, Vector3.up).normalized * 0.8f;
            var p = side + into;
            return hull.Cast(p + Vector3.up * 30f, p - Vector3.up * 10f, out var top) ? top + Vector3.up * 0.05f : side;
        }

        /// <summary>The effects of the game (its beam, sparks, flashes) off, the variant drawn, the picture, then all back.</summary>
        static void Variant(Camera cam, List<GameObject> effects, string name, System.Action draw)
        {
            foreach (var go in effects) go.SetActive(false);
            draw();
            R4.Render(cam, 1920, 1080, Topic, name);
            foreach (var o in Made) if (o) Object.DestroyImmediate(o);
            Made.Clear();
            foreach (var go in effects) go.SetActive(true);
        }

        static List<GameObject> Effects()
        {
            var list = new List<GameObject>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (!r.gameObject.activeInHierarchy || !m || !m.shader) continue;
                var s = m.shader.name;
                if (s == "GD/BeamLine" || s == "GD/Beam" || s == "GD/Spark" || s.StartsWith("GD/Shield")) list.Add(r.gameObject);
            }
            return list;
        }

        /// <summary>A beam from a to b, the width of the game's glow; zTest 4 = hidden by hulls as today, 8 = always over them, 5 = only where hidden (magenta: the diagnosis).</summary>
        static Material Ribbon(Vector3 a, Vector3 b, float width, float zTest, bool magenta = false) => Strip(new[] { a, b }, width, zTest, magenta);

        static void Arc(Vector3 a, Vector3 b)
        {
            var d = b - a;
            var side = Vector3.Cross(Vector3.up, d).normalized * d.magnitude * 0.16f;
            var pts = new Vector3[24];
            for (var i = 0; i < pts.Length; i++)
            {
                var t = i / (pts.Length - 1f);
                pts[i] = a + d * t + side * (4f * t * (1f - t)) + Vector3.up * (1.5f * t * (1f - t));
            }
            Strip(pts, 1.6f, 8, false);
        }

        static Material Strip(Vector3[] pts, float width, float zTest, bool magenta)
        {
            var n = pts.Length;
            var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var tri = new List<int>();
            float total = 0f, run = 0f;
            for (var i = 1; i < n; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
            for (var i = 0; i < n; i++)
            {
                if (i > 0) run += Vector3.Distance(pts[i - 1], pts[i]);
                var tan = (pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                var across = Vector3.Cross(Vector3.up, tan).normalized * width * 0.5f;
                v[2 * i] = pts[i] - across; v[2 * i + 1] = pts[i] + across;
                uv[2 * i] = new Vector2(-1f, run / total); uv[2 * i + 1] = new Vector2(1f, run / total);
                if (i > 0) tri.AddRange(new[] { 2 * i - 2, 2 * i, 2 * i - 1, 2 * i - 1, 2 * i, 2 * i + 1 });
            }
            var mesh = new Mesh { vertices = v, uv = uv, triangles = tri.ToArray() };
            mesh.RecalculateBounds();
            var go = new GameObject("R4 beam");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var m = new Material(beam);
            m.SetColor("_Color", magenta ? new Color(1f, 0.1f, 0.9f) : Glow);
            m.SetColor("_Core", magenta ? new Color(1f, 0.6f, 1f) : Core);
            m.SetFloat("_ZTest", zTest);
            if (magenta) m.renderQueue = 3010;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            Made.Add(go); Made.Add(mesh); Made.Add(m);
            return m;
        }

        static void Flare(Vector3 at, float size, float zTest)
        {
            var cam = Camera.main ? Camera.main : Object.FindAnyObjectByType<GameCamera>().Camera;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.position = at;
            q.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
            q.transform.localScale = Vector3.one * size;
            var m = new Material(flare);
            m.SetColor("_Color", Glow * 1.2f);
            m.SetFloat("_ZTest", zTest);
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
            Made.Add(q); Made.Add(m);
        }

        /// <summary>An arc of light on the target's outline, where the beam meets it.</summary>
        static void Ring(Transform target, Vector3 from)
        {
            var r = Radius(target);
            var c = target.position + Vector3.up * 0.5f;
            var a0 = Mathf.Atan2(from.z - c.z, from.x - c.x);
            var pts = new Vector3[20];
            for (var i = 0; i < pts.Length; i++)
            {
                var a = a0 + (i / (pts.Length - 1f) - 0.5f) * 1.4f;
                pts[i] = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
            }
            var m = Strip(pts, 1.1f, 8, false);
            m.SetFloat("_CoreW", 0.3f);
            Flare(pts[pts.Length / 2], 2.2f, 8);
        }
    }
}
