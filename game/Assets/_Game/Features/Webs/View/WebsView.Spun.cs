using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Webs.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Webs.View
{
    /// <summary>The web a Web Spinner spins round the player's ship: a loose ring of threads at its reach that turns slowly and shows only while an enemy is near, and a thread from the ship to every enemy it holds.</summary>
    public sealed partial class WebsView
    {
        const int Lines = 12;
        const float Near = 1.6f, FadeSeconds = .5f;
        static readonly Color Lilac = new Color(.85f, .69f, .94f, .8f);

        Transform ring;
        float ringReach, shown;
        readonly List<LineRenderer> lines = new List<LineRenderer>();

        /// <summary>Enemies tied to the ship now, and how clear the ring is, 0 to 1 (for the tests).</summary>
        public int Tied { get; private set; }
        public float Shown => shown;

        void Spun(Simulation sim)
        {
            Tied = 0;
            var reach = sim != null && sim.World.Stats.Has(view.Player) && sim.World.Bodies.Has(view.Player) ? sim.World.Stats.Get(view.Player).Web : 0f;
            var ship = reach > 0f ? view.Bodies.Of(view.Player) : null;
            if (!ship) { if (ring) Unspin(); return; }
            if (!ring || ringReach != reach) { Unspin(); Spin(reach); }
            var world = sim.World;
            var at = world.Bodies.Get(view.Player).Pos;
            var near = false;
            var up = Vector3.up * .3f;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!WebsSystem.Caught(world, id, at, reach * Near)) continue;
                near = true;
                if (Tied == Lines || !WebsSystem.Caught(world, id, at, reach) || view.Bodies.Of(id) is not { } other || !other) continue;
                if (lines.Count == Tied) lines.Add(Line());
                var line = lines[Tied++];
                line.enabled = true;
                Vector3 a = ship.position + up, b = other.position + up, sag = Vector3.Cross(Vector3.up, b - a) * (.06f * Mathf.Sin(sim.Tick * .05f + id));
                for (int k = 0; k <= 8; k++) { var t = k / 8f; line.SetPosition(k, Vector3.Lerp(a, b, t) + sag * (4f * t * (1f - t))); }
            }
            for (int i = Tied; i < lines.Count; i++) lines[i].enabled = false;
            shown = view.Driver.Frozen ? (near ? 1f : 0f) : Mathf.MoveTowards(shown, near ? 1f : 0f, Time.deltaTime / FadeSeconds);
            ring.gameObject.SetActive(shown > 0f);
            ring.SetPositionAndRotation(ship.position - Vector3.up * .5f, Quaternion.Euler(0f, (sim.Tick + view.Driver.Alpha) * .12f, 0f));
            ring.localScale = Vector3.one * (.7f + .3f * shown);   // it opens like a net thrown out
        }

        LineRenderer Line()
        {
            var go = new GameObject("Web thread");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Threads.Material;
            l.positionCount = 9; l.widthMultiplier = .16f; l.useWorldSpace = true;
            l.startColor = new Color(Lilac.r, Lilac.g, Lilac.b, .15f); l.endColor = Lilac;
            l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        /// <summary>Three uneven rings between twenty short spokes, all in the outer third: the ship and its fight stay clear.</summary>
        void Spin(float reach)
        {
            const int spokes = 20;
            var threads = new Threads();
            Vector3 At(int i, float r) { var a = i * 2f * Mathf.PI / spokes + .09f * Mathf.Sin(i * 2.3f); return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (reach * r * (1f + .025f * Mathf.Sin(i * 1.7f))); }
            var faint = new Color(Lilac.r, Lilac.g, Lilac.b, .5f);
            for (int i = 0; i < spokes; i++)
            {
                threads.Add(new[] { At(i, .66f), At(i, .85f), At(i, 1.04f) }, .12f, faint, .1f, 1f);
                foreach (var r in new[] { .76f, .88f, 1f })
                {
                    if ((i * 7 + (int)(r * 100f)) % 9 == 0) continue;   // a gap
                    Vector3 a = At(i, r), b = At((i + 1) % spokes, r), middle = (a + b) * .475f;
                    threads.Add(new[] { a, Vector3.Lerp(Vector3.Lerp(a, middle, .5f), Vector3.Lerp(middle, b, .5f), .25f), middle, Vector3.Lerp(Vector3.Lerp(a, middle, .5f), Vector3.Lerp(middle, b, .5f), .75f), b }, .1f, faint);
                }
            }
            var go = new GameObject("Spun web");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = threads.Mesh("Spun web");
            var m = go.AddComponent<MeshRenderer>();
            m.sharedMaterial = Threads.Material; m.shadowCastingMode = ShadowCastingMode.Off; m.receiveShadows = false;
            ring = go.transform; ringReach = reach; shown = 0f;
        }

        void Unspin()
        {
            if (ring) { ModelTint.Remove(ring.GetComponent<MeshFilter>().sharedMesh); ModelTint.Remove(ring.gameObject); }
            ring = null;
            foreach (var l in lines) if (l) l.enabled = false;
        }
    }
}
