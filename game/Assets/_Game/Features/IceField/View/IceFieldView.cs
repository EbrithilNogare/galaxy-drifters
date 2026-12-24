using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.IceField.Sim;
using UnityEngine;

namespace GD.Features.IceField.View
{
    /// <summary>The ice field's View (docs/design/03-universe-zones.md → The Narrows): every rock of the system's rings drawn as one of the three plain stones (stone_a, stone_b, stone_c of Resources/IceModels.asset)
    /// with its material colours replaced by the ring's pale blue-white tint, which keeps the stone's own light and dark faces, plus a little glow so the rocks read in the dim light of a red star. Each turns very slowly
    /// with the Sim's ticks (same tick, same picture). A ring is cut into arcs of about <see cref="ArcCells"/> cells, each under its own parent: an arc's stones are made when the camera first comes near it, and the parent is
    /// switched off while the camera does not see it, so a ring costs only the arcs on the screen. The rings are laid out from the data once for each Sim (a Sim replaced by a jump builds them afresh); a system with no ring draws nothing.</summary>
    [DefaultExecutionOrder(125)]
    public sealed class IceFieldView : MonoBehaviour
    {
        public const string Models = "IceModels";
        /// <summary>How long an arc of a ring is, in cells.</summary>
        public const float ArcCells = 80f;
        /// <summary>An arc is drawn from this many cells outside the picture on, so it is there before it shows.</summary>
        const float Margin = 30f;
        /// <summary>How many arcs are made in one frame of the game at most: a camera that suddenly sees the whole ring does not stop the game.</summary>
        const int MadePerFrame = 2;
        static readonly string[] Stones = { "stone_a", "stone_b", "stone_c" };

        /// <summary>One arc of a ring: its rocks <see cref="From"/> to <see cref="To"/> (not included), the box they lie in, and, once made, their parent and transforms.</summary>
        sealed class Arc
        {
            public IceRing Ring;
            public int From, To;
            public Bounds Box;
            public GameObject Root;
            public Transform[] Drawn;
        }

        ViewContext view;
        ModelSet set;
        float height;
        IceSystem built;
        readonly List<GameObject> models = new List<GameObject>();
        readonly List<Arc> arcs = new List<Arc>();
        readonly Plane[] sides = new Plane[6];
        readonly Dictionary<(Material, int), Material> tinted = new Dictionary<(Material, int), Material>();

        /// <summary>The arcs the rings are cut into, and those drawn now (for the tests).</summary>
        public int Arcs => arcs.Count;
        public int ArcsShown { get { var n = 0; foreach (var a in arcs) if (a.Root && a.Root.activeSelf) n++; return n; } }
        /// <summary>Rocks drawn now (for the tests).</summary>
        public int Rocks { get { var n = 0; foreach (var a in arcs) if (a.Root && a.Root.activeSelf) n += a.To - a.From; return n; } }

        public static IceFieldView Start(ViewContext view)
        {
            var self = new GameObject("IceField").AddComponent<IceFieldView>();
            self.view = view;
            self.height = HeightTuning.Of(view.Data).Rock;
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"IceField: Resources/{Models}.asset is missing: run IceSetup (Features/IceField/Editor)");
            foreach (var ring in view.Data.Get(IceRing.Topic()))   // the Map draws the rings on its chart
                if (ColorUtility.TryParseHtmlString(ring.Tint, out var tint)) view.Hud.IceRing(new IceRingSketch(ring.System, ring.Middle, ring.Radius, ring.Width, tint));
            self.Draw();
            return self;
        }

        void LateUpdate() => Frame(MadePerFrame);

        /// <summary>One frame with every arc the camera sees made at once (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw() => Frame(int.MaxValue);

        void Frame(int make)
        {
            var sim = view.Driver.Sim;
            var ice = sim == null ? null : IceFieldFeature.Of(sim);
            if (ice != built) Rebuild(ice);
            if (arcs.Count == 0) return;
            GeometryUtility.CalculateFrustumPlanes(view.Camera.Camera, sides);
            var now = sim.Tick + view.Driver.Alpha;
            foreach (var arc in arcs)
            {
                var seen = GeometryUtility.TestPlanesAABB(sides, arc.Box);
                if (seen && !arc.Root)
                {
                    if (make <= 0) continue;
                    make--;
                    Make(arc);
                }
                if (!arc.Root) continue;
                if (arc.Root.activeSelf != seen) arc.Root.SetActive(seen);
                if (!seen) continue;
                for (int i = arc.From; i < arc.To; i++)
                    arc.Drawn[i - arc.From].localRotation = Quaternion.Euler(0f, arc.Ring.Rocks[i].Turn + now * 0.1f * (i % 2 == 0 ? 1f : -1f), 0f);
            }
        }

        /// <summary>Cuts the rings of the system that runs now into arcs; no stone is made yet.</summary>
        void Rebuild(IceSystem ice)
        {
            Clear();
            built = ice;
            if (ice == null || ice.Rings.Count == 0 || !set) return;
            models.Clear();
            foreach (var id in Stones) { var m = set.Find(id); if (m) models.Add(m); }
            if (models.Count == 0) { Debug.LogError($"IceField: Resources/{Models}.asset has no stones: run IceSetup"); return; }
            foreach (var ring in ice.Rings)
            {
                var count = Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * ring.Radius / ArcCells), 1, ring.Count);
                for (int k = 0; k < count; k++)   // the rocks lie in the order of their angle: an arc is a run of them
                {
                    var arc = new Arc { Ring = ring, From = ring.Count * k / count, To = ring.Count * (k + 1) / count };
                    arc.Box = new Bounds(At(ring.Rocks[arc.From]), Vector3.zero);
                    for (int i = arc.From + 1; i < arc.To; i++) arc.Box.Encapsulate(At(ring.Rocks[i]));
                    arc.Box.Expand(2f * Margin);
                    arcs.Add(arc);
                }
            }
        }

        Vector3 At(in IceRock rock) => SimSpace.ToWorld(rock.At) + Vector3.up * height;

        void Make(Arc arc)
        {
            arc.Root = new GameObject("Ice arc");
            arc.Root.transform.SetParent(transform, false);
            arc.Drawn = new Transform[arc.To - arc.From];
            ColorUtility.TryParseHtmlString(arc.Ring.Tint, out var tint);
            for (int i = arc.From; i < arc.To; i++)
            {
                ref readonly var rock = ref arc.Ring.Rocks[i];
                var t = Instantiate(models[rock.Shape % models.Count], arc.Root.transform, false).transform;
                t.name = "Ice";
                t.localScale = Vector3.one * (rock.Size / Width(t.gameObject));
                t.position = At(rock);
                Tint(t.gameObject, tint, arc.Ring.Glow);
                arc.Drawn[i - arc.From] = t;
            }
        }

        void Clear()
        {
            foreach (var a in arcs) if (a.Root) ModelTint.Remove(a.Root);
            arcs.Clear();
        }

        /// <summary>How many cells across a model is as it stands (the longer side on the plane).</summary>
        static float Width(GameObject model)
        {
            var e = ModelParts.BoundsOf(model).extents;
            var w = 2f * Mathf.Max(e.x, e.z);
            return w > 1e-3f ? w : 1f;
        }

        /// <summary>Every material of the stone becomes a copy coloured by the tint: as bright as the stone's own colour was (its dark faces stay darker), and glowing a little. Copies are shared by the stones of one tint.</summary>
        void Tint(GameObject model, Color tint, float glow)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var key = (mats[i], tint.GetHashCode());
                    if (!tinted.TryGetValue(key, out var copy))
                    {
                        copy = new Material(WorldLook.Finished(mats[i]) ?? mats[i]);
                        var lum = mats[i].HasProperty("baseColorFactor") ? mats[i].GetColor("baseColorFactor").grayscale : 0.5f;
                        var k = Mathf.Clamp(lum * 1.5f, 0.35f, 0.75f);
                        ModelTint.Surface(copy, new Color(tint.r * k, tint.g * k, tint.b * k, 1f));
                        ModelTint.Glow(copy, new Color(tint.r, tint.g, tint.b, 1f) * glow);
                        tinted[key] = copy;
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        void OnDestroy() => Clear();
    }
}
