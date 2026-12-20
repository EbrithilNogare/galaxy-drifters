using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.EditorTools
{
    /// <summary>The render settings behind Core.View's <see cref="WorldLook"/> (decisions 2026-12-13: no shadow pass): the URP asset draws no shadow maps at all, and
    /// Resources/WorldLook.asset is the volume profile the game camera grades with (tone mapping, colour adjustments, bloom). It is an asset, not made at run time,
    /// because URP keeps the post-processing shader variants only for effects that some profile in the project switches on; the game sets its numbers from data/light.json.
    /// The renderer runs Forward+ (decisions 2026-12-18 "Lamps light the whole game"; the lamps: Core.View Lamps), and the URP asset prefilters the shader keywords to the one variant the game uses:
    /// the cluster light loop on, the per-object additional lights and Deferred removed (what URP's build preprocessor works out for a Forward+-only asset, written here so a build leaves the asset as it is).
    /// Run by ProjectSetup; safe to run again (it changes only what differs).</summary>
    public static class LookSetup
    {
        public const string Profile = "Assets/_Game/Core/View/Resources/" + WorldLook.Profile + ".asset";
        public const string FinishesAsset = "Assets/_Game/Core/View/Resources/" + WorldFinishes.Resource + ".asset";
        public const string FinishesFolder = "Assets/_Game/Art/Finishes";
        const string ModelsFolder = "Assets/_Game/Art/Models";

        public static void Run(string renderAsset)
        {
            NoShadows(renderAsset);
            ForwardPlus(renderAsset);
            Grade();
        }

        /// <summary>Every renderer of the URP asset in Forward+, and its keyword prefiltering for Forward+ only. Run alone: node tools/unity.js run GD.EditorTools.LookSetup.ForwardPlus</summary>
        public static void ForwardPlus() => ForwardPlus(ProjectSetup.RenderAsset);

        static void ForwardPlus(string renderAsset)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(renderAsset);
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            for (var i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is UniversalRendererData r && r.renderingMode != RenderingMode.ForwardPlus)
                {
                    r.renderingMode = RenderingMode.ForwardPlus;
                    EditorUtility.SetDirty(r);
                    Debug.Log($"LookSetup: {AssetDatabase.GetAssetPath(r)} runs Forward+");
                }
            var changed = SetInt(so, "m_PrefilteringModeForwardPlus", 2)   // SelectOnly: only the _CLUSTER_LIGHT_LOOP variant
                | SetInt(so, "m_PrefilteringModeAdditionalLight", 0)   // Remove: Forward+ never uses _ADDITIONAL_LIGHTS(_VERTEX)
                | SetInt(so, "m_PrefilteringModeDeferredRendering", 0);   // Remove
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static bool SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p == null) throw new System.InvalidOperationException($"LookSetup: the URP asset has no {name}");
            if (p.intValue == value) return false;
            p.intValue = value;
            return true;
        }

        static void NoShadows(string renderAsset)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(renderAsset));
            var changed = Set(so, "m_MainLightShadowsSupported", false) | Set(so, "m_AdditionalLightShadowsSupported", false) | Set(so, "m_SoftShadowsSupported", false);
            if (so.FindProperty("m_AnyShadowsSupported") != null) changed |= Set(so, "m_AnyShadowsSupported", false);
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool Set(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p == null) throw new System.InvalidOperationException($"LookSetup: the URP asset has no {name}");
            if (p.boolValue == value) return false;
            p.boolValue = value;
            return true;
        }

        /// <summary>The profile with the effects data/light.json switches on, in its tone mapping (URP keeps the shader variants of exactly these); the other values are placeholders, the game sets them from the data.</summary>
        static void Grade()
        {
            var look = Look();
            var mode = look.Tonemap == "aces" ? TonemappingMode.ACES : look.Tonemap == "neutral" ? TonemappingMode.Neutral : TonemappingMode.None;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Profile);
            var created = !profile;
            if (created)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, Profile);
            }
            var tone = Ensure<Tonemapping>(profile);
            var adjust = Ensure<ColorAdjustments>(profile);
            var bloom = Ensure<Bloom>(profile);
            var bloomOn = look.Bloom > 0f;
            var dirty = created || tone.mode.value != mode || tone.active != (mode != TonemappingMode.None) || !tone.mode.overrideState || !adjust.postExposure.overrideState
                || bloom.active != bloomOn || !bloom.intensity.overrideState || (bloom.intensity.value > 0f) != bloomOn;
            if (!dirty) return;
            tone.active = mode != TonemappingMode.None; tone.mode.Override(mode);
            adjust.active = true; adjust.postExposure.Override(0f); adjust.contrast.Override(0f); adjust.saturation.Override(0f);
            bloom.active = bloomOn; bloom.intensity.Override(bloomOn ? 0.3f : 0f); bloom.threshold.Override(1.1f); bloom.highQualityFiltering.Override(false);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Debug.Log($"LookSetup: {Profile} written");
        }

        static LightTuning Look() => LightTuning.Of(DataSet.Load(DataBake.Files(), FeatureList.Topics()));

        /// <summary>The materials' finish baked from data/light.json: one Art/Finishes/&lt;name&gt;.mat per material name of the models (a copy of the first imported one with
        /// <see cref="WorldLook.FinishInto"/>), and WorldFinishes.asset pairing every imported material with it. Run after the models are imported (ProjectSetup); writes only what changed.</summary>
        public static void Materials()
        {
            var look = Look();
            if (!AssetDatabase.IsValidFolder(FinishesFolder)) AssetDatabase.CreateFolder("Assets/_Game/Art", "Finishes");
            var made = new Dictionary<string, Material>();
            var pairs = new List<WorldFinishes.Pair>();
            var paths = AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { ModelsFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, System.StringComparer.Ordinal);
            foreach (var path in paths)
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().OrderBy(m => m.name, System.StringComparer.Ordinal))
                {
                    if (!made.TryGetValue(m.name, out var done)) made[m.name] = done = Bake(m, look);
                    pairs.Add(new WorldFinishes.Pair { imported = m, finished = done });
                }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { FinishesFolder }))   // a material no model has any more goes
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!made.ContainsKey(System.IO.Path.GetFileNameWithoutExtension(p))) AssetDatabase.DeleteAsset(p);
            }
            var asset = AssetDatabase.LoadAssetAtPath<WorldFinishes>(FinishesAsset);
            var created = !asset;
            if (created) asset = ScriptableObject.CreateInstance<WorldFinishes>();
            var list = pairs.ToArray();
            var same = !created && asset.pairs.Length == list.Length && asset.pairs.Zip(list, (a, b) => a.imported == b.imported && a.finished == b.finished).All(x => x);
            if (!same)
            {
                asset.pairs = list;
                if (created) AssetDatabase.CreateAsset(asset, FinishesAsset);
                else EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"LookSetup: {made.Count} finished materials, {list.Length} pairs");
        }

        /// <summary>The model shader (Art/Shaders/GDModel.shader: glTF's metal and roughness, the baked shade of COLOR_0 to a power) for every opaque material; the see-through ones keep glTFast's.</summary>
        static Shader ModelShader() => Shader.Find(WorldLook.ModelShader) ?? throw new System.InvalidOperationException($"LookSetup: shader {WorldLook.ModelShader} (Art/Shaders) is missing");

        static bool Opaque(Material m) => !m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") && (!m.HasProperty("_BUILTIN_Surface") || m.GetFloat("_BUILTIN_Surface") < 0.5f);

        static Material Bake(Material imported, LightTuning look)
        {
            var path = $"{FinishesFolder}/{imported.name}.mat";
            Material want;
            var family = Opaque(imported) && look.Of(imported.name) is { Mat: { Length: > 0 } mat } ? Family(mat, imported.name) : null;
            if (family) want = FamilyMaterial(family, imported, look);
            else if (Opaque(imported))
            {
                want = new Material(ModelShader()) { name = imported.name };   // fresh: only the four glTF numbers and the side drawn come over
                foreach (var c in new[] { "baseColorFactor", "emissiveFactor" }) if (imported.HasProperty(c)) want.SetColor(c, imported.GetColor(c));
                foreach (var f in new[] { "metallicFactor", "roughnessFactor", "_Cull" }) if (imported.HasProperty(f)) want.SetFloat(f, imported.GetFloat(f));
            }
            else want = new Material(imported) { name = imported.name };
            if (!family) WorldLook.FinishInto(want, look);
            var have = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!have) { AssetDatabase.CreateAsset(want, path); return want; }
            if (!Same(have, want, family))
            {
                EditorUtility.CopySerialized(want, have);   // whole, so the properties of a shader it no longer has go (the file and its guid stay)
                EditorUtility.SetDirty(have);
            }
            Object.DestroyImmediate(want);
            return have;
        }

        /// <summary>The family material (Art/Materials/&lt;id&gt;.mat, a row of <see cref="MaterialSetup"/>) a finish's "mat" names, made first if it is not there yet.</summary>
        static Material Family(string id, string forMaterial)
        {
            var d = System.Array.Find(MaterialSetup.Table, x => x.Id == id) ?? throw new System.InvalidOperationException($"LookSetup: data/light.json gives {forMaterial} the material \"{id}\", which is not a row of MaterialSetup.Table");
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialSetup.PathOf(d));
            if (!m) { MaterialSetup.Run(); m = AssetDatabase.LoadAssetAtPath<Material>(MaterialSetup.PathOf(d)); }
            return m;
        }

        /// <summary>A copy of the family material in the model material's own colour: the panel colour is the glTF base colour times the finish's shade, the metal under chipped paint a bit lighter. The baked shade
        /// (vertex colour) multiplies it in the shader, as in GD/Model.</summary>
        static Material FamilyMaterial(Material family, Material imported, LightTuning look)
        {
            var want = new Material(family) { name = imported.name };
            var f = look.Of(imported.name);
            var c = imported.GetColor("baseColorFactor");
            var paint = new Color(c.r * f.Shade, c.g * f.Shade, c.b * f.Shade, 1f);
            want.SetColor(PanelColor, paint);
            want.SetColor(PanelUnder, Color.Lerp(paint, Color.white, UnderLift));
            return want;
        }

        const float UnderLift = 0.18f;
        static readonly int PanelColor = Shader.PropertyToID("_Color"), PanelUnder = Shader.PropertyToID("_Under");

        static bool Same(Material a, Material b, Material family)
        {
            if (a.shader != b.shader || a.renderQueue != b.renderQueue || !a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k))) return false;
            if (family)   // a family material: every number of it, so a change of the row bakes again
            {
                for (var k = 0; k < b.shader.GetPropertyCount(); k++)
                {
                    var n = b.shader.GetPropertyName(k);
                    switch (b.shader.GetPropertyType(k))
                    {
                        case UnityEngine.Rendering.ShaderPropertyType.Color: if (a.GetColor(n) != b.GetColor(n)) return false; break;
                        case UnityEngine.Rendering.ShaderPropertyType.Float: case UnityEngine.Rendering.ShaderPropertyType.Range: if (!Mathf.Approximately(a.GetFloat(n), b.GetFloat(n))) return false; break;
                    }
                }
                return true;
            }
            foreach (var name in new[] { "baseColorFactor", "emissiveFactor" }) if (a.HasProperty(name) && a.GetColor(name) != b.GetColor(name)) return false;
            foreach (var name in new[] { "metallicFactor", "roughnessFactor", "alphaCutoff", "aoPower" }) if (a.HasProperty(name) && !Mathf.Approximately(a.GetFloat(name), b.GetFloat(name))) return false;
            return true;
        }

        static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var c)) return c;
            c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
    }
}
