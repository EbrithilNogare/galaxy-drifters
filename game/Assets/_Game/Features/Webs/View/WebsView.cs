using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Webs.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Webs.View
{
    /// <summary>The webs of a system (data/webs.json): long threads from a middle that is not quite the middle, rings that sag between them, some torn, and knots that glow. It lies under the ships and breathes slowly; made once for each Sim.</summary>
    [DefaultExecutionOrder(125)]
    public sealed partial class WebsView : MonoBehaviour
    {
        const int Spokes = 17;
        ViewContext view;
        Simulation built;
        readonly List<Transform> nets = new List<Transform>();
        float height;

        /// <summary>Webs drawn now (for the tests).</summary>
        public int Webs => nets.Count;

        public static WebsView Start(ViewContext view)
        {
            var self = new GameObject("Webs").AddComponent<WebsView>();
            self.view = view;
            self.height = HeightTuning.Of(view.Data).Rock;
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame (the editmode tests and the pictures call it).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim != built) Rebuild(sim);
            var now = sim == null ? 0f : (sim.Tick + view.Driver.Alpha) / Simulation.TickRate;
            Spun(sim);
            for (int i = 0; i < nets.Count; i++) nets[i].localScale = Vector3.one * (1f + .012f * Mathf.Sin(now * .9f + i * 2f));
        }

        void Rebuild(Simulation sim)
        {
            Clear();
            built = sim;
            if (sim == null) return;
            foreach (var s in sim.Systems)
                if (s is WebsSystem webs)
                    foreach (var w in webs.Webs)
                    {
                        var go = new GameObject("Web");
                        go.transform.SetParent(transform, false);
                        go.transform.position = SimSpace.ToWorld(w.At) + Vector3.up * height;
                        go.AddComponent<MeshFilter>().sharedMesh = Net(w);
                        var r = go.AddComponent<MeshRenderer>();
                        r.sharedMaterial = Threads.Material;
                        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                        nets.Add(go.transform);
                    }
        }

        /// <summary>The net of a web: the same threads for the same seed.</summary>
        static Mesh Net(Web w)
        {
            var rng = new Rng((ulong)w.Seed + 77UL);
            float Rand() => rng.Next(10000) / 10000f;
            ColorUtility.TryParseHtmlString(w.Color, out var colour);
            var deep = Color.Lerp(colour, new Color(.38f, .3f, .62f), .55f);
            var threads = new Threads();
            var rings = Mathf.Clamp(Mathf.RoundToInt(w.Radius / 3.3f), 7, 20);   // a bigger web has more rings, not wider holes
            var hub = new Vector3((Rand() - .5f) * w.Radius * .3f, 0f, (Rand() - .5f) * w.Radius * .3f);
            var ends = new Vector3[Spokes];
            for (int i = 0; i < Spokes; i++)
            {
                var a = (i + (Rand() - .5f) * .55f) * 2f * Mathf.PI / Spokes;
                ends[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w.Radius * (.92f + Rand() * .22f);
                var bow = Vector3.Cross(Vector3.up, ends[i]) * ((Rand() - .5f) * .09f);
                var way = new List<Vector3>();
                for (int k = 0; k <= 10; k++) { var t = k / 10f; way.Add(Vector3.Lerp(hub, ends[i], t) + bow * (4f * t * (1f - t)) + Vector3.down * (2f * (1f - t))); }
                threads.Add(way, .22f, colour, .75f, .12f);
            }
            for (int r = 1; r <= rings; r++)
            {
                var share = Mathf.Pow(r / (float)rings, .85f) * .93f;
                for (int i = 0; i < Spokes; i++)
                {
                    if (Rand() < .13f) continue;   // torn here
                    var a = Vector3.Lerp(hub, ends[i], share * (.97f + .06f * Rand())); var b = Vector3.Lerp(hub, ends[(i + 1) % Spokes], share * (.97f + .06f * Rand()));
                    var sag = (hub - (a + b) / 2f) * .11f;
                    var way = new List<Vector3>();
                    for (int k = 0; k <= 5; k++) { var t = k / 5f; way.Add(Vector3.Lerp(a, b, t) + sag * (4f * t * (1f - t)) + Vector3.down * (2f * (1f - share))); }
                    threads.Add(way, .13f, Rand() < .3f ? colour : deep, .62f, .62f);
                    if (Rand() < .22f) threads.Add(new[] { a + Vector3.forward * .3f, a - Vector3.forward * .3f }, .6f, Color.Lerp(colour, Color.white, .5f), .9f, .9f);   // a knot
                }
            }
            return threads.Mesh("Web " + w.Id);
        }

        void Clear()
        {
            Unspin();
            foreach (var n in nets) if (n) { ModelTint.Remove(n.GetComponent<MeshFilter>().sharedMesh); ModelTint.Remove(n.gameObject); }
            nets.Clear();
        }

        void OnDestroy() => Clear();
    }
}
