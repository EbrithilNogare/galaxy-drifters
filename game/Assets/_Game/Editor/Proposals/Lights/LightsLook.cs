using System.Collections.Generic;
using System.IO;
using GD.Core.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GD.Proposals
{
    /// <summary>Proposal only (lights-compare): the render paths and the materials of the comparison. The pipeline copies (RP_&lt;path&gt;.asset with its Renderer_&lt;path&gt;.asset, beside this file) are Unity's own copies of
    /// Settings/Mobile_RPAsset and Mobile_Renderer with only these changed: the rendering mode, 8 additional lights per object (URP's most in Forward), MSAA 4 and render scale 1 (the desktop settings of data/graphics.json).
    /// The game's assets are only read.</summary>
    internal static class LightsLook
    {
        public enum Path { Forward, ForwardPlus, Deferred }
        public enum Mode { Game, Lit, Baked }

        public const string ShaderName = "Proposals/GD Model Lights";
        static readonly Dictionary<(Material, Mode), Material> made = new Dictionary<(Material, Mode), Material>();

        /// <summary>The pipeline copy of a path, made by Unity's CopyAsset when missing and set to the values above (written only when something differs).</summary>
        public static UniversalRenderPipelineAsset Pipeline(Path path)
        {
            string rpPath = LightsLamps.Dir + "RP_" + path + ".asset", rdPath = LightsLamps.Dir + "Renderer_" + path + ".asset";
            if (!File.Exists(rdPath)) AssetDatabase.CopyAsset("Assets/Settings/Mobile_Renderer.asset", rdPath);
            if (!File.Exists(rpPath)) AssetDatabase.CopyAsset("Assets/Settings/Mobile_RPAsset.asset", rpPath);
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rdPath);
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            var mode = path == Path.Forward ? RenderingMode.Forward : path == Path.ForwardPlus ? RenderingMode.ForwardPlus : RenderingMode.Deferred;
            if (rd.renderingMode != mode) { rd.renderingMode = mode; EditorUtility.SetDirty(rd); }
            var so = new SerializedObject(rp);
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            so.FindProperty("m_MSAA").intValue = 4;
            so.FindProperty("m_RenderScale").floatValue = 1f;
            if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(rp);
            AssetDatabase.SaveAssetIfDirty(rd);
            AssetDatabase.SaveAssetIfDirty(rp);
            return rp;
        }

        /// <summary>The finished material (Art/Finishes, Resources/WorldFinishes.asset) of every imported material of a model by its name, so the baked files (their own imports) get the game's finish.
        /// A per-gas copy (lab_liquid_neon) gets its base material's (lab_liquid).</summary>
        public static void FinishByName(GameObject model, IReadOnlyList<string> gases)
        {
            var finishes = Resources.Load<WorldFinishes>(WorldFinishes.Resource);
            var byName = new Dictionary<string, Material>();
            foreach (var p in finishes.pairs) if (p.imported && p.finished) byName[p.imported.name] = p.finished;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var name = mats[i].name;
                    if (WorldLook.Finished(mats[i]) is { } f) { mats[i] = f; continue; }
                    if (!byName.ContainsKey(name))
                        foreach (var g in gases) if (name.EndsWith("_" + g)) name = name.Substring(0, name.Length - g.Length - 1);
                    if (byName.TryGetValue(name, out var done)) mats[i] = done;
                    else Debug.LogWarning("Lights: no finish for " + mats[i].name);
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>Remembers the finished materials of every renderer, to switch between the modes.</summary>
        public static Dictionary<Renderer, Material[]> Remember(GameObject model)
        {
            var kept = new Dictionary<Renderer, Material[]>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) kept[r] = r.sharedMaterials;
            return kept;
        }

        /// <summary>Game: the finished materials as they are (GD/Model). Lit: GD/Model's materials on the proposal copy with the lamp loop. Baked: the copy reading COLOR_0 as the baked lamps.
        /// Materials on another shader (glass, liquids: glTFast's) stay. With <paramref name="bakedOnly"/>, Baked applies only to those renderers.</summary>
        public static void Use(Dictionary<Renderer, Material[]> kept, Mode mode, HashSet<Renderer> bakedOnly = null)
        {
            var shader = Shader.Find(ShaderName);
            foreach (var pair in kept)
            {
                var mats = (Material[])pair.Value.Clone();
                var own = mode == Mode.Baked && bakedOnly != null && !bakedOnly.Contains(pair.Key) ? Mode.Game : mode;   // what the bake did not cover (the ship's hull) keeps the game's look
                if (own != Mode.Game)
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (!m || m.shader.name != WorldLook.ModelShader) continue;
                        if (!made.TryGetValue((m, own), out var copy))
                        {
                            copy = new Material(shader) { name = m.name };
                            copy.CopyPropertiesFromMaterial(m);
                            if (own == Mode.Baked) { copy.EnableKeyword("_BAKED_LAMPS"); copy.SetFloat("_Baked", 1f); }
                            made[(m, own)] = copy;
                        }
                        mats[i] = copy;
                    }
                pair.Key.sharedMaterials = mats;
            }
        }

        /// <summary>Sets the gain of the baked lamps on every baked-mode material made so far (0 shows the baked model without its lamps).</summary>
        public static void BakeGain(float gain)
        {
            foreach (var pair in made) if (pair.Key.Item2 == Mode.Baked) pair.Value.SetFloat("_BakeGain", gain);
        }

        static readonly int BaseId =Shader.PropertyToID("baseColorFactor"), EmissiveId = Shader.PropertyToID("emissiveFactor");

        /// <summary>The Lab screen's tint (Features/Lab/View/LabPicture.Tint): a gas's liquid, its surface and its lamps take the gas's colour through a property block; the liquid is dimmed by
        /// liquidBase and glows at most liquidGlow, the lamps at most lampGlow (data/labview.json).</summary>
        public static void Tint(GameObject model, string gas, Color c, float liquidBase, float liquidGlow, float lampGlow)
        {
            var block = new MaterialPropertyBlock();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "lab_collector_" + gas) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (!m) continue;
                        var lamp = m.name == "lab_gas_lit";
                        if (!lamp && m.name != "lab_liquid" && m.name != "lab_liquid_top") continue;
                        var baseColour = m.HasProperty(BaseId) ? m.GetColor(BaseId) : Color.white;
                        var glow = m.HasProperty(EmissiveId) ? m.GetColor(EmissiveId) : Color.black;
                        r.GetPropertyBlock(block, i);
                        var b = lamp ? 1f : liquidBase;
                        block.SetColor(BaseId, new Color(baseColour.r * c.r * b, baseColour.g * c.g * b, baseColour.b * c.b * b, baseColour.a));
                        var k = Mathf.Min(lamp ? lampGlow : liquidGlow, glow.maxColorComponent);
                        block.SetColor(EmissiveId, new Color(k * c.r, k * c.g, k * c.b, 1f));
                        r.SetPropertyBlock(block, i);
                    }
                }
            }
        }

        /// <summary>The rendering mode the renderer really used (URP falls back, e.g. Deferred → Forward on OpenGL), read from its internal property.</summary>
        public static string ActualMode(UniversalRenderPipelineAsset rp)
        {
            try
            {
                var renderer = rp.GetRenderer(0);
                var p = renderer.GetType().GetProperty("renderingModeActual", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return p == null ? "?" : p.GetValue(renderer).ToString();
            }
            catch (System.Exception e) { return "? " + e.GetType().Name; }
        }
    }
}
