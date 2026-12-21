using System.IO;
using GD.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GD.EditorTools
{
    /// <summary>The UI kit's assets, written from the font file: node tools/unity.js run GD.EditorTools.UiKitSetup.Run (ProjectSetup runs it). Safe to run again.
    /// One TextMesh Pro font asset in UI/Resources: Chakra Petch SemiBold as a signed distance field (sharp at every size), with its plain material and two siblings, the soft dark rim
    /// for text over the world and the cyan glow (<see cref="TextLook"/>). And "TMP Settings", which TextMesh Pro asks for (its own importer would add a folder of sample fonts and shaders; this holds only what we use).</summary>
    public static class UiKitSetup
    {
        public const string FontFile = "Assets/_Game/UI/Fonts/ChakraPetch-SemiBold.ttf";
        public const string OutDir = "Assets/_Game/UI/Resources";
        const int SamplingSize = 56, Padding = 7, Atlas = 1024;

        static string AssetPath => $"{OutDir}/{UiFont.AssetName}.asset";

        /// <summary>After the font file or the looks changed: makes the font asset again.</summary>
        public static void Rebuild()
        {
            AssetDatabase.DeleteAsset(AssetPath);
            Run();
        }

        public static void Run()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontFile) ?? throw new FileNotFoundException(FontFile);
            Directory.CreateDirectory(OutDir);
            Essentials();
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) ?? Make(font);   // kept, so a run changes nothing (Rebuild after a new font file)
            Settings(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("UiKitSetup: done");
        }

        /// <summary>TextMesh Pro keeps its shaders in a package inside the UI package, which a project normally imports whole (Window > TextMeshPro > Import TMP Essential Resources:
        /// a folder with 20 shaders, a sample font and emoji). We copied out only what we use, once: the mobile distance-field shader and its properties (UI/TextMeshPro).</summary>
        static void Essentials()
        {
            if (!Shader.Find("TextMeshPro/Mobile/Distance Field")) throw new InvalidDataException("UI/TextMeshPro/TMP_SDF-Mobile.shader is missing or did not import");
        }

        static TMP_FontAsset Make(Font font)
        {
            var asset = TMP_FontAsset.CreateFontAsset(font, SamplingSize, Padding, GlyphRenderMode.SDFAA, Atlas, Atlas, AtlasPopulationMode.Dynamic, false);
            if (!asset.TryAddCharacters(UiFont.Characters, out var missing)) throw new InvalidDataException($"{FontFile}: the font has no {missing}");
            asset.name = UiFont.AssetName;
            asset.atlasPopulationMode = AtlasPopulationMode.Static; // what is in is final: nothing is drawn from the font file at run time
            AssetDatabase.CreateAsset(asset, AssetPath);
            var texture = asset.atlasTexture;
            texture.name = asset.name + " Atlas";
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(texture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            Look(asset, TextLook.Rim, Palette.A(Palette.Space, .9f), 0.5f, 0.75f);
            Look(asset, TextLook.Glow, Palette.A(Palette.Holo, .5f), 0.9f, 0.35f);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>A sibling material with a soft underlay: a dark rim that keeps text readable over a pale station, or the hologram's glow.</summary>
        static void Look(TMP_FontAsset asset, TextLook look, Color colour, float softness, float dilate)
        {
            var m = new Material(asset.material) { name = UiFont.MaterialName(look) };
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", colour);
            m.SetFloat("_UnderlaySoftness", softness);
            m.SetFloat("_UnderlayDilate", dilate);
            ShaderUtilities.UpdateShaderRatios(m);
            AssetDatabase.AddObjectToAsset(m, asset);
        }

        static void Settings(TMP_FontAsset defaultFont)
        {
            var path = $"{OutDir}/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(path);
            if (!settings)
            {
                settings = ScriptableObject.CreateInstance<TMP_Settings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            var so = new SerializedObject(settings);
            so.FindProperty("assetVersion").stringValue = "2";   // what TextMesh Pro's own importer writes; without it the editor offers to import
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = defaultFont;
            so.FindProperty("m_defaultFontAssetPath").stringValue = "";
            so.FindProperty("m_defaultStyleSheet").objectReferenceValue = null;   // none: the kit uses no styles
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }
}
