using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The short-lived pictures of a fight, timed by the Sim's ticks (so a stopped clock stops them): laser bolts and the patch of hexagons where a shot
    /// stopped on a shield. A bolt is the Pulse's bolt model (one colour, a soft halo of the same colour added round it, no white core; docs/design/04-combat-death.md → Weapons);
    /// the patch is the cap of a ball round the ship that fades in 0.75 s. Not entities: nothing in the Sim reads them.</summary>
    public sealed class Effects
    {
        /// <summary>How long a bolt flies (ticks) and how long a patch lasts (0.75 s, docs/design/04-combat-death.md → Damage).</summary>
        public const int BoltTicks = 4, PatchTicks = 22;
        /// <summary>The cap of the ball that lights up: the cosine of its half angle (about 55°).</summary>
        const float Cap = 0.57f;
        const float HaloLight = 0.22f;

        /// <summary>A bolt (the model with its own glow material, the halo round it) or a patch (a ball with its own material): made once, then lent out again and again,
        /// so a shot or a hit allocates nothing once enough have been made.</summary>
        sealed class Piece { public Transform Body; public Material Material; public Renderer[] Halo; }
        struct Bolt { public Piece Piece; public Vector3 From, To; public int Start; }
        struct Patch { public Piece Piece; public int Target, Start; }

        readonly Transform parent;
        readonly GameObject boltModel;
        readonly Shader beam, patch;
        readonly Mesh ball;
        readonly List<Bolt> bolts = new List<Bolt>();
        readonly List<Patch> patches = new List<Patch>();
        readonly Stack<Piece> freeBolts = new Stack<Piece>(), freePatches = new Stack<Piece>();
        readonly Dictionary<Color, Material> halos = new Dictionary<Color, Material>();

        public int Bolts => bolts.Count;
        public int Patches => patches.Count;

        public Effects(Transform parent, GameObject boltModel)
        {
            this.parent = parent; this.boltModel = boltModel;
            beam = Resources.Load<Shader>("Beam");
            patch = Resources.Load<Shader>("ShieldPatch");
            if (!beam || !patch) Debug.LogError("Combat: Beam or ShieldPatch shader missing");
            ball = Ball(0.5f, 24, 14);
        }

        public void Shoot(Vector3 from, Vector3 to, Color color, int tick)
        {
            if (!boltModel) return;
            var piece = freeBolts.Count > 0 ? freeBolts.Pop() : NewBolt();
            if (piece.Material) { ModelTint.Glow(piece.Material, color); ModelTint.Surface(piece.Material, color * 0.05f); }   // the model's red surface colour would turn the glow white
            var halo = HaloOf(color);
            foreach (var r in piece.Halo) r.sharedMaterial = halo;
            piece.Body.gameObject.SetActive(true);
            bolts.Add(new Bolt { Piece = piece, From = from, To = to, Start = tick });
            Place(bolts[bolts.Count - 1], 0f);
        }

        Piece NewBolt()
        {
            var body = Object.Instantiate(boltModel, parent, false).transform;
            var own = ModelTint.Own(body.gameObject, "laser_glow");
            body.localScale = new Vector3(1.8f, 1.8f, 1.5f);
            var halo = Object.Instantiate(boltModel, body, false).transform;
            halo.localScale = new Vector3(3.5f, 3.5f, 1.15f);
            var rs = halo.GetComponentsInChildren<Renderer>();
            foreach (var r in rs) r.shadowCastingMode = ShadowCastingMode.Off;
            return new Piece { Body = body, Material = own.TryGetValue("laser_glow", out var m) ? m : null, Halo = rs };
        }

        /// <summary>The halo's material of that colour: one for all the bolts of a side.</summary>
        Material HaloOf(Color color)
        {
            if (!halos.TryGetValue(color, out var m)) halos[color] = m = new Material(beam) { color = color * HaloLight };
            return m;
        }

        /// <summary>A patch on the ball of <paramref name="radius"/> round <paramref name="target"/>, facing <paramref name="toward"/> (a unit vector on the plane).</summary>
        public void Shield(int target, Vector3 toward, float radius, Color color, int tick)
        {
            var piece = freePatches.Count > 0 ? freePatches.Pop() : NewPatch();
            var material = piece.Material;
            material.SetColor("_Color", color);
            material.SetVector("_Dir", toward);
            material.SetFloat("_Cap", Cap);
            material.SetFloat("_Cell", Mathf.Max(0.6f, radius * 0.45f));
            material.SetFloat("_Fade", 1f);
            piece.Body.localScale = Vector3.one * radius * 2f;
            piece.Body.gameObject.SetActive(true);
            patches.Add(new Patch { Piece = piece, Target = target, Start = tick });
        }

        Piece NewPatch()
        {
            var go = new GameObject("Shield patch");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ball;
            var r = go.AddComponent<MeshRenderer>();
            var material = new Material(patch);
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return new Piece { Body = go.transform, Material = material };
        }

        /// <summary>Moves and ends the effects at <paramref name="now"/> (the Sim's tick plus the share of the frame); <paramref name="where"/> says where a ship is drawn (null: gone).</summary>
        public void Update(float now, System.Func<int, Transform> where)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var s = (now - bolts[i].Start) / BoltTicks;
                if (s >= 1f || s < 0f) { Park(bolts[i].Piece, freeBolts); bolts.RemoveAt(i); continue; }
                Place(bolts[i], s);
            }
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                var p = patches[i];
                var s = (now - p.Start) / PatchTicks;
                var at = where(p.Target);
                if (s >= 1f || s < 0f || !at) { Park(p.Piece, freePatches); patches.RemoveAt(i); continue; }
                p.Piece.Body.position = at.position;
                p.Piece.Material.SetFloat("_Fade", (1f - s) * (1f - s));
            }
        }

        /// <summary>A ball of <paramref name="radius"/> made by hand: a primitive needs a collider component, which the web build does not have (no physics).</summary>
        static Mesh Ball(float radius, int around, int rings)
        {
            var v = new Vector3[(around + 1) * (rings + 1)];
            var n = new Vector3[v.Length];
            for (int r = 0; r <= rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    var polar = Mathf.PI * r / rings; var az = 2f * Mathf.PI * a / around;
                    var d = new Vector3(Mathf.Sin(polar) * Mathf.Cos(az), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(az));
                    v[r * (around + 1) + a] = d * radius; n[r * (around + 1) + a] = d;
                }
            var t = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    int i = r * (around + 1) + a, j = i + around + 1;
                    t.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j });
                }
            var mesh = new Mesh { name = "Shield ball" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Park(Piece piece, Stack<Piece> free)
        {
            piece.Body.gameObject.SetActive(false);
            free.Push(piece);
        }

        static void Place(in Bolt b, float s)
        {
            var d = b.To - b.From;
            b.Piece.Body.position = b.From + d * s;
            if (d.sqrMagnitude > 1e-6f) b.Piece.Body.rotation = Quaternion.LookRotation(d.normalized);
        }

        /// <summary>Takes everything away: the ones flying and the spares, and their materials.</summary>
        public void Clear()
        {
            foreach (var b in bolts) Destroy(b.Piece);
            foreach (var p in patches) Destroy(p.Piece);
            foreach (var b in freeBolts) Destroy(b);
            foreach (var p in freePatches) Destroy(p);
            foreach (var m in halos.Values) ModelTint.Remove(m);
            bolts.Clear(); patches.Clear(); freeBolts.Clear(); freePatches.Clear(); halos.Clear();
        }

        static void Destroy(Piece piece)
        {
            if (piece.Body) ModelTint.Remove(piece.Body.gameObject);
            ModelTint.Remove(piece.Material);
        }
    }
}
