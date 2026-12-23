using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.IceField.Sim;
using UnityEngine;

namespace GD.Features.IceField.View
{
    /// <summary>The ice field's View (docs/design/03-universe-zones.md → System features): every rock of the system's lanes drawn as one of the three plain stones (stone_a, stone_b, stone_c of Resources/IceModels.asset)
    /// with its material colours replaced by the lane's pale blue-white tint, which keeps the stone's own light and dark faces, plus a little glow so the rocks read in the dim light of a red star. Each turns very slowly
    /// with the Sim's ticks (same tick, same picture). The lane is laid out from the data once for each Sim (a Sim replaced by a jump builds its lane afresh); a system with no lane draws nothing.</summary>
    [DefaultExecutionOrder(125)]
    public sealed class IceFieldView : MonoBehaviour
    {
        public const string Models = "IceModels";
        static readonly string[] Stones = { "stone_a", "stone_b", "stone_c" };

        ViewContext view;
        ModelSet set;
        float height;
        IceSystem built;
        readonly List<Transform> rocks = new List<Transform>();
        readonly List<float> turns = new List<float>();
        readonly Dictionary<(Material, int), Material> tinted = new Dictionary<(Material, int), Material>();

        /// <summary>Rocks drawn now (for the tests).</summary>
        public int Rocks => rocks.Count;

        public static IceFieldView Start(ViewContext view)
        {
            var self = new GameObject("IceField").AddComponent<IceFieldView>();
            self.view = view;
            self.height = HeightTuning.Of(view.Data).Rock;
            self.set = Resources.Load<ModelSet>(Models);
            if (!self.set) Debug.LogError($"IceField: Resources/{Models}.asset is missing: run IceSetup (Features/IceField/Editor)");
            foreach (var lane in view.Data.Get(IceLane.Topic()))   // the Map draws the lanes on its chart
                if (ColorUtility.TryParseHtmlString(lane.Tint, out var tint)) view.Hud.Lane(new LaneSketch(lane.System, lane.From, lane.To, lane.Width, tint));
            self.Draw();
            return self;
        }

        void LateUpdate() => Draw();

        /// <summary>One frame (the editmode tests and the pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            var ice = sim == null ? null : IceFieldFeature.Of(sim);
            if (ice != built) Rebuild(ice);
            var now = sim == null ? 0f : sim.Tick + view.Driver.Alpha;
            for (int i = 0; i < rocks.Count; i++)
                if (rocks[i]) rocks[i].localRotation = Quaternion.Euler(0f, turns[i] + now * 0.1f * (i % 2 == 0 ? 1f : -1f), 0f);
        }

        void Rebuild(IceSystem ice)
        {
            foreach (var r in rocks) if (r) ModelTint.Remove(r.gameObject);
            rocks.Clear(); turns.Clear();
            built = ice;
            if (ice == null || !set) return;
            var models = new List<GameObject>();
            foreach (var id in Stones) { var m = set.Find(id); if (m) models.Add(m); }
            if (models.Count == 0) { Debug.LogError($"IceField: Resources/{Models}.asset has no stones: run IceSetup"); return; }
            foreach (var lane in ice.Lanes)
            {
                ColorUtility.TryParseHtmlString(lane.Tint, out var tint);
                foreach (var rock in lane.Rocks)
                {
                    var t = Instantiate(models[rock.Shape % models.Count], transform, false).transform;
                    t.name = "Ice";
                    t.localScale = Vector3.one * (rock.Size / Width(t.gameObject));
                    t.position = SimSpace.ToWorld(rock.At) + Vector3.up * height;
                    Tint(t.gameObject, tint, lane.Glow);
                    rocks.Add(t); turns.Add(rock.Turn);
                }
            }
        }

        /// <summary>How many cells across a model is as it stands (the longer side on the plane).</summary>
        static float Width(GameObject model)
        {
            var e = ModelParts.BoundsOf(model).extents;
            var w = 2f * Mathf.Max(e.x, e.z);
            return w > 1e-3f ? w : 1f;
        }

        /// <summary>Every material of the stone becomes a copy coloured by the tint: as bright as the stone's own colour was (its dark faces stay darker), and glowing a little. Copies are shared by the stones of one lane.</summary>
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

        void OnDestroy()
        {
            foreach (var r in rocks) if (r) ModelTint.Remove(r.gameObject);
        }
    }
}
