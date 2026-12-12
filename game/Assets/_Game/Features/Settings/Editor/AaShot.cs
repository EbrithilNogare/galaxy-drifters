using System.IO;
using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Settings.Editor
{
    /// <summary>Proof that the anti-aliasing choices of Settings do something (out/unity/aa.png): the same station rim, magnified, drawn with Off, FXAA and MSAA 4x side by side. FXAA is the camera's setting with post-processing on,
    /// MSAA the render pipeline asset's sample count (put back after). out/unity/aa.txt says how many pixels of each crop differ from the Off one (an anti-aliased edge is made of different, in-between pixels).</summary>
    public static class AaShot
    {
        [SnapshotShot(22)]
        public static void Shot(GameRoot root, Camera cam)
        {
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!rp) { Debug.LogError("Snapshot: no URP asset"); return; }
            var data = cam.GetUniversalAdditionalCameraData();
            var (samples, scale, fxaa, post) = (rp.msaaSampleCount, rp.renderScale, data.antialiasing, data.renderPostProcessing);
            var game = Object.FindAnyObjectByType<GD.Core.View.GameCamera>();
            game.LookAt(root.Bodies.Of(1).position);
            var tiles = new Texture2D[3];
            var report = "";
            Color[] off = null;
            try
            {
                rp.renderScale = 1f;
                for (var mode = 0; mode < 3; mode++)
                {
                    rp.msaaSampleCount = mode == 2 ? 4 : 1;
                    data.antialiasing = mode == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
                    data.renderPostProcessing = mode == 1;
                    var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = mode == 2 ? 4 : 1 };   // a camera that draws into a texture takes its samples from the texture: the screen takes the asset's
                    cam.targetTexture = rt; cam.aspect = 1920f / 1080f; cam.Render(); cam.targetTexture = null;
                    RenderTexture.active = rt;
                    var full = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    full.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    RenderTexture.active = null;
                    // the rim of the station against space (bright against black), 200 x 120 pixels: the same crop of every mode
                    var crop = full.GetPixels(1560, 560, 200, 120);
                    if (mode == 0) off = crop;
                    var differ = 0;
                    for (var i = 0; i < crop.Length; i++) if (Mathf.Abs(crop[i].r - off[i].r) + Mathf.Abs(crop[i].g - off[i].g) + Mathf.Abs(crop[i].b - off[i].b) > 0.06f) differ++;
                    report += $"{new[] { "off", "fxaa", "msaa4" }[mode]}: {differ} of {crop.Length} pixels differ from Off\n";
                    var tile = new Texture2D(200 * 4, 120 * 4, TextureFormat.RGB24, false);
                    for (var y = 0; y < 480; y++) for (var x = 0; x < 800; x++) tile.SetPixel(x, y, crop[(y / 4) * 200 + x / 4]);
                    tiles[mode] = tile;
                    Object.DestroyImmediate(full); Object.DestroyImmediate(rt);
                }
            }
            finally { rp.msaaSampleCount = samples; rp.renderScale = scale; data.antialiasing = fxaa; data.renderPostProcessing = post; }
            var sheet = new Texture2D(800 * 3 + 8, 480, TextureFormat.RGB24, false);
            for (var m = 0; m < 3; m++) sheet.SetPixels(m * 804, 0, 800, 480, tiles[m].GetPixels());
            File.WriteAllBytes(Path.GetFullPath("../out/unity/aa.png"), sheet.EncodeToPNG());
            File.WriteAllText(Path.GetFullPath("../out/unity/aa.txt"), report);
            Debug.Log("Snapshot: aa.png\n" + report);
        }
    }
}
