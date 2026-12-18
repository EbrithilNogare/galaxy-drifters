using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GD.Proposals
{
    /// <summary>Proposal only (lights-compare): tunes the one intensity rule (intensity = K × range²) so the real-time lamps add about as much light to the picture as the baked ones.
    /// The bake's own constant (<see cref="LightsLamps.Fit"/>) is only a start: Blender's lamps have no range (they light the whole model a little), URP's fade out at their range.
    /// For a scene: the mean light of the picture (linear) the baked lamps add (baked model with and without its lamps) against what the real-time lamps add (Forward+, every lamp, with and without them);
    /// K is scaled by that ratio a few times (the grade is not linear). The rule's K is the geometric mean of both scenes'.</summary>
    internal static class LightsTune
    {
        public static float Scene(LightsScene s, Camera cam, RenderTexture rt, LightsLamps lamps, UniversalRenderPipelineAsset forwardPlus, StringBuilder report)
        {
            QualitySettings.renderPipeline = forwardPlus;
            s.Pose(cam);
            var bakedKept = LightsLook.Remember(s.Baked);
            var liveKept = LightsLook.Remember(s.Live);
            s.Baked.SetActive(true);
            LightsLook.Use(bakedKept, LightsLook.Mode.Baked, s.BakedOnly);
            LightsLook.BakeGain(0f);
            var bakedOff = Mean(cam, rt);
            LightsLook.BakeGain(1f);
            var bakedOn = Mean(cam, rt);
            LightsLook.Use(bakedKept, LightsLook.Mode.Game);
            s.Baked.SetActive(false);

            s.Live.SetActive(true);
            LightsLook.Use(liveKept, LightsLook.Mode.Lit);
            var list = lamps.Of(s.Live, s.Scale);
            var lights = lamps.Light(list);
            foreach (var l in lights) l.enabled = false;
            var liveOff = Mean(cam, rt);
            foreach (var l in lights) l.enabled = true;
            var k = lamps.K;
            var target = bakedOn - bakedOff;
            var line = $"tune {s.Id}: baked lamps add {target:0.0000} (mean linear light of the picture)";
            for (var round = 0; round < 4; round++)
            {
                foreach (var l in lights) l.intensity = k * l.range * l.range;
                var added = Mean(cam, rt) - liveOff;
                line += $"; K {k:0.0000} adds {added:0.0000}";
                if (added <= 1e-6) break;
                k *= target / added;
            }
            report.AppendLine(line + $" -> K {k:0.0000}");
            foreach (var l in lights) Object.DestroyImmediate(l.gameObject);
            LightsLook.Use(liveKept, LightsLook.Mode.Game);
            s.Live.SetActive(false);
            return k;
        }

        /// <summary>The mean linear luminance of a picture (Rec. 709 weights over sRGB pixels made linear).</summary>
        static float Mean(Camera cam, RenderTexture rt)
        {
            cam.Render();
            cam.Render();   // the first picture after a pipeline or light change can miss it
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            var px = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            var lut = new float[256];
            for (var i = 0; i < 256; i++) lut[i] = Mathf.GammaToLinearSpace(i / 255f);
            double sum = 0;
            foreach (var p in px) sum += 0.2126 * lut[p.r] + 0.7152 * lut[p.g] + 0.0722 * lut[p.b];
            return (float)(sum / px.Length);
        }
    }
}
