using System.Collections.Generic;
using System.IO;
using GD.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GD.EditorTools
{
    /// <summary>The UI kit's assets, written from the font file: node tools/unity.js run GD.EditorTools.UiKitSetup.Run (ProjectSetup runs it). Safe to run again.
    /// Six TextMesh Pro font assets in UI/Resources: Departure Mono at 11, 22 and 44 points (sizes 1, 2 and 4), each plain and "-rim" (its atlas thickened by
    /// one pixel all round, drawn black under the text). Hinted raster atlases, Point filter, the Bitmap shader: no distance field, so the edges are whole pixels.
    /// And "TMP Settings", which TextMesh Pro asks for (its own importer would add a folder of sample fonts and shaders; this holds only what we use).</summary>
    public static class UiKitSetup
    {
        public const string FontFile = "Assets/_Game/UI/Fonts/DepartureMono-Regular.otf";
        public const string OutDir = "Assets/_Game/UI/Resources";
        const int Padding = 2;   // room round a letter for the rim: one pixel, and a spare

        /// <summary>After the font file changed: makes every font asset again.</summary>
        public static void Rebuild()
        {
            foreach (var size in PixelFont.Sizes)
                foreach (var rim in new[] { false, true }) AssetDatabase.DeleteAsset($"{OutDir}/{PixelFont.AssetName(size, rim)}.asset");
            Run();
        }

        public static void Run()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontFile) ?? throw new FileNotFoundException(FontFile);
            Directory.CreateDirectory(OutDir);
            Essentials();
            foreach (var size in PixelFont.Sizes)
                foreach (var rim in new[] { false, true })
                {
                    Make(font, size, rim);
                }
            Settings(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{OutDir}/{PixelFont.AssetName(1, false)}.asset"));
            AssetDatabase.SaveAssets();
            Debug.Log("UiKitSetup: done");
        }

        /// <summary>TextMesh Pro keeps its shaders and settings in a package inside the UI package, which a project normally imports whole (Window > TextMeshPro > Import TMP Essential Resources:
        /// a folder with 20 shaders, a sample font and emoji). We copied out only what we use, once: the Bitmap shader (UI/TextMeshPro), the style sheet and the line-breaking lists (UI/Resources).</summary>
        static void Essentials()
        {
            if (!Shader.Find("TextMeshPro/Mobile/Bitmap")) throw new InvalidDataException("UI/TextMeshPro/TMP_Bitmap-Mobile.shader is missing or did not import");
        }

        static TMP_FontAsset Make(Font font, int size, bool rim)
        {
            var path = $"{OutDir}/{PixelFont.AssetName(size, rim)}.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)) return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); // kept, so a run changes nothing (Rebuild after a new font file)
            int pt = PixelFont.Em * size, atlas = size == 1 ? 256 : size == 2 ? 256 : 512;
            var asset = TMP_FontAsset.CreateFontAsset(font, pt, Padding, GlyphRenderMode.RASTER_HINTED, atlas, atlas, AtlasPopulationMode.Dynamic, false);
            if (!asset.TryAddCharacters(PixelFont.Characters, out var missing)) throw new InvalidDataException($"{path}: the font has no {missing}");
            var texture = asset.atlasTexture;
            texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
            if (rim) Thicken(texture);
            asset.name = PixelFont.AssetName(size, rim);
            asset.atlasPopulationMode = AtlasPopulationMode.Static; // what is in is final: nothing is drawn from the font file at run time
            AssetDatabase.CreateAsset(asset, path);
            texture.name = asset.name + " Atlas";
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(texture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Every pixel becomes the largest of itself and its eight neighbours (an Alpha8 atlas): the rim of hud.js text, 1 pixel wide at every size.</summary>
        static void Thicken(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            var src = tex.GetRawTextureData<byte>().ToArray();
            var dst = new byte[src.Length];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    byte m = 0;
                    for (var dy = -1; dy <= 1; dy++)
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < w && ny < h && src[ny * w + nx] > m) m = src[ny * w + nx];
                        }
                    dst[y * w + x] = m;
                }
            tex.SetPixelData(dst, 0);
            tex.Apply(false, false);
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
