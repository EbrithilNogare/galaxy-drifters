using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Missions.View
{
    /// <summary>The marks of a trail in space (<see cref="MainMission.Marks"/>): golden signs the Sunlighters left under the old hulks. The next one breathes, a found one burns, and a line of light runs from each found mark to the one after it.
    /// With the last, the lines close round the system like a constellation, and it stays lit in that system for good. Reads the Sim afresh every frame.</summary>
    [DefaultExecutionOrder(126)]
    public sealed class TrailView : MonoBehaviour
    {
        const float Size = 9f, Below = 3f, DrawSeconds = 2.5f, Wide = 1.1f;
        static readonly float[] Rings = { .38f, .66f, 1f };
        static readonly Color Gold = new Color(1f, .82f, .42f, .9f), Pale = new Color(1f, .95f, .8f, 1f);

        sealed class Drawn { public MainMission Mission; public Transform[] Signs; public MeshRenderer[] Lit; public LineRenderer[] Lines; public float[] Grown; }

        ViewContext view;
        IReadOnlyList<MainMission> missions;
        Simulation built;
        readonly List<Drawn> trails = new List<Drawn>();

        /// <summary>Signs and lines seen now (the tests).</summary>
        public int Signs { get; private set; }
        public int Lines { get; private set; }

        public static TrailView Start(ViewContext view)
        {
            var self = new GameObject("Trail").AddComponent<TrailView>();
            self.view = view;
            self.missions = view.Data.Get(MainMission.Topic());
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame (the editmode tests and the pictures call it).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim != built) { Clear(); built = sim; if (sim != null) Build(); }
            Signs = Lines = 0;
            var store = sim?.World.Find<Orders>();
            if (store == null || !store.Has(view.Player)) return;
            var o = store.Get(view.Player);
            var now = (sim.Tick + view.Driver.Alpha) / Simulation.TickRate;
            var open = MissionsFeature.Current(missions, o);
            foreach (var t in trails)
            {
                var done = o.MainDone.Contains(t.Mission.Id);
                var found = done ? t.Mission.N : open == t.Mission ? o.Progress : -1;
                for (int i = 0; i < t.Signs.Length; i++)
                {
                    var on = found >= 0 && i <= found;
                    t.Signs[i].gameObject.SetActive(on);
                    if (!on) continue;
                    Signs++;
                    var lit = i < found;
                    t.Signs[i].localScale = Vector3.one * (lit ? 1f : 1f + .12f * Mathf.Sin(now * 2.6f));
                    t.Signs[i].localRotation = Quaternion.Euler(0f, now * (lit ? 4f : 14f) * (i % 2 == 0 ? 1f : -1f), 0f);
                    t.Lit[i].enabled = lit;
                }
                for (int i = 0; i < t.Lines.Length; i++)
                {
                    var on = i < found;
                    t.Lines[i].enabled = on;
                    if (!on) { t.Grown[i] = 0f; continue; }
                    Lines++;
                    t.Grown[i] = view.Driver.Frozen || t.Grown[i] < 0f ? 1f : Mathf.MoveTowards(t.Grown[i], 1f, Time.deltaTime / DrawSeconds);
                    Vector3 a = t.Signs[i].position, b = t.Signs[(i + 1) % t.Signs.Length].position, way = (b - a).normalized * (Size * 1.15f);
                    t.Lines[i].SetPosition(0, a + way);
                    t.Lines[i].SetPosition(1, Vector3.Lerp(a + way, b - way, Mathf.SmoothStep(0f, 1f, t.Grown[i])));
                }
            }
        }

        void Build()
        {
            if (view.Hud.Here == null) return;
            foreach (var m in missions)
            {
                if (m.Marks.Length == 0 || m.Goal.SystemId != view.Hud.Here.Id) continue;
                var n = m.Marks.Length;
                var t = new Drawn { Mission = m, Signs = new Transform[n], Lit = new MeshRenderer[n], Lines = new LineRenderer[n], Grown = new float[n] };
                for (int i = 0; i < n; i++)
                {
                    var sign = Thing("Mark", transform, Sign(false)).transform;
                    sign.position = SimSpace.ToWorld(m.Marks[i].At) + Vector3.down * Below;
                    t.Signs[i] = sign;
                    t.Lit[i] = Thing("Lit", sign, Sign(true));
                    t.Lines[i] = Line();
                    t.Grown[i] = -1f;   // a line that was there when the game was loaded is whole at once
                }
                trails.Add(t);
            }
        }

        static MeshRenderer Thing(string name, Transform parent, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Threads.Material;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        LineRenderer Line()
        {
            var go = new GameObject("Way");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Threads.Material;
            l.positionCount = 2; l.widthMultiplier = .5f; l.useWorldSpace = true;
            l.startColor = l.endColor = new Color(Gold.r, Gold.g, Gold.b, .7f);
            l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        /// <summary>The sign, a small star chart: a sun, three exact rings and a world on each at an exact angle, with a measured scale round it; <paramref name="lit"/> is the second, brighter layer of a found one: rays through the worlds and a second line on every ring.</summary>
        static Mesh Sign(bool lit)
        {
            var threads = new Threads();
            Vector3 At(float turn, float r) => new Vector3(Mathf.Sin(turn * 2f * Mathf.PI), 0f, Mathf.Cos(turn * 2f * Mathf.PI)) * (Size * r);
            void Circle(float r, float width, float alpha)
            {
                var way = new Vector3[49];
                for (int k = 0; k <= 48; k++) way[k] = At(k / 48f, r);
                threads.Add(way, width * Wide, lit ? Pale : Gold, alpha, alpha);
            }
            void Dot(Vector3 p, float size, float alpha) => threads.Add(new[] { p + Vector3.forward * size / 2f, p - Vector3.forward * size / 2f }, size, lit ? Pale : Gold, alpha, alpha);
            Dot(Vector3.zero, lit ? 1.5f : 1.1f, 1f);
            for (int i = 0; i < 3; i++)
            {
                var r = Rings[i];
                Circle(lit ? r - .025f : r, lit ? .12f : .26f, lit ? .8f : .6f - i * .08f);
                Dot(At(i / 3f, r), 1f + i * .25f, 1f);
                if (lit) threads.Add(new[] { At(i / 3f, .14f), At(i / 3f, r) }, .2f * Wide, Gold, .3f, .95f);
            }
            for (int k = 0; k < 36; k++) threads.Add(new[] { At(k / 36f, 1.05f), At(k / 36f, k % 3 == 0 ? 1.16f : 1.1f) }, .16f, Gold, lit ? .9f : .45f, lit ? .9f : .45f);   // a scale: somebody measured this
            return threads.Mesh(lit ? "Mark lit" : "Mark");
        }

        void Clear()
        {
            foreach (var t in trails)
            {
                foreach (var l in t.Lines) if (l) ModelTint.Remove(l.gameObject);
                foreach (var l in t.Lit) if (l) ModelTint.Remove(l.GetComponent<MeshFilter>().sharedMesh);
                foreach (var s in t.Signs) if (s) { ModelTint.Remove(s.GetComponent<MeshFilter>().sharedMesh); ModelTint.Remove(s.gameObject); }
            }
            trails.Clear();
        }

        void OnDestroy() => Clear();
    }
}
