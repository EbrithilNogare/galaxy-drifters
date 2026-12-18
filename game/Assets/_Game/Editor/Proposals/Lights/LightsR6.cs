using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace GD.Proposals
{
    /// <summary>Proposal only (board card lights-compare, decisions 2026-12-18 "Lamps light the whole game"): the game's lamps in six render variants, two scenes, 1920 × 1080, so the user can pick a render path.
    /// Writes out/unity/lights-compare/&lt;scene&gt;-&lt;variant&gt;.png and report.txt (lamps per mesh, render times, sizes); a node script turns them into design/renders/lights-compare/*.webp.
    /// Nothing here runs in the game: an empty scene with the game's sun, ambient and grade (data/light.json through Core.View's WorldLook), the models built as the screens build them (<see cref="LightsScene"/>).
    /// The render path is switched by setting the quality level's pipeline to a copy (<see cref="LightsLook.Pipeline"/>) and put back after. The lamps' one intensity rule is fitted to the bake
    /// (<see cref="LightsLamps.Fit"/>), then tuned so the real-time lamps add as much light to each picture as the baked ones (<see cref="LightsTune"/>).
    /// Run with graphics (not -nographics): <c>Unity -batchmode -projectPath game -executeMethod GD.Proposals.LightsR6.Render -quit</c>.</summary>
    public static class LightsR6
    {
        const int W = 1920, H = 1080, Runs = 30;

        static readonly (string id, LightsLook.Path path, bool baked, LightsLook.Mode mode, bool lamps)[] Variants =
        {
            ("1-forward-today", LightsLook.Path.Forward, false, LightsLook.Mode.Game, false),
            ("2-forward-lamps", LightsLook.Path.Forward, false, LightsLook.Mode.Lit, true),
            ("3-forward-plus", LightsLook.Path.ForwardPlus, false, LightsLook.Mode.Lit, true),
            ("4-deferred", LightsLook.Path.Deferred, false, LightsLook.Mode.Lit, true),
            ("5-baked", LightsLook.Path.Forward, true, LightsLook.Mode.Baked, false),
            ("6-baked-plus", LightsLook.Path.ForwardPlus, true, LightsLook.Mode.Baked, true),
        };

        public static void Render()
        {
            ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data = GameData.Load();
            var look = LightTuning.Of(data);
            WorldLook.Apply(look);
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4, name = "lights-compare" };   // desktop MSAA 4 (data/graphics.json): a camera drawing into a texture takes the texture's samples
            var cam = new GameObject("Lights camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.targetTexture = rt;
            WorldLook.Grade(cam, look);
            var lamps = new LightsLamps();
            one = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var dir = Path.GetFullPath("../out/unity/lights-compare");
            Directory.CreateDirectory(dir);
            var report = new StringBuilder();
            var before = QualitySettings.renderPipeline;
            var pipelines = new Dictionary<LightsLook.Path, UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>();
            foreach (LightsLook.Path p in System.Enum.GetValues(typeof(LightsLook.Path))) pipelines[p] = LightsLook.Pipeline(p);
            try
            {
                var scenes = new[] { LightsScene.Lab(data, cam, lamps), LightsScene.Ship(data, cam, lamps) };
                foreach (var s in scenes) { s.Live.SetActive(false); s.Baked.SetActive(false); }   // one model at a time: both scenes stand at the origin
                Calibrate(scenes, lamps, report);
                var kLab = LightsTune.Scene(scenes[0], cam, rt, lamps, pipelines[LightsLook.Path.ForwardPlus], report);
                var kShip = LightsTune.Scene(scenes[1], cam, rt, lamps, pipelines[LightsLook.Path.ForwardPlus], report);
                lamps.K = Mathf.Sqrt(kLab * kShip);
                report.AppendLine($"rule: intensity = {lamps.K:0.0000} x range^2 (range in world units = metres / {lamps.Cell:0.00} x cell size), the geometric mean of both scenes' K");
                foreach (var s in scenes)
                {
                    var liveKept = LightsLook.Remember(s.Live);
                    var bakedKept = LightsLook.Remember(s.Baked);
                    report.AppendLine($"\n== {s.Id} (one cell = {s.Scale:0.###} units)");
                    report.AppendLine($"triangles drawn: live {Triangles(s.Live)}, baked {Triangles(s.Baked)}");
                    foreach (var v in Variants)
                    {
                        var shipLike5 = s.Id == "ship" && v.id.StartsWith("6");
                        var path = shipLike5 ? LightsLook.Path.Forward : v.path;
                        var model = v.baked ? s.Baked : s.Live;
                        model.SetActive(true);
                        LightsLook.Use(v.baked ? bakedKept : liveKept, v.mode, s.BakedOnly);
                        Dictionary<MeshFilter, Mesh> meshes = null;
                        var list = new List<LightsLamps.Lamp>();
                        if (v.lamps && !shipLike5)
                        {
                            var gasOnly = v.baked;   // 6: only what changes is real time (the lab's gas glows follow the tank level)
                            list = lamps.Of(model, s.Scale, gasOnly);
                            if (gasOnly) meshes = lamps.WithoutGas(model, lamps.Of(model, s.Scale, true), s.BakeK);
                        }
                        var lights = lamps.Light(list);
                        QualitySettings.renderPipeline = pipelines[path];
                        s.Pose(cam);
                        for (var i = 0; i < 3; i++) Draw(cam, rt);
                        var ms = Time(cam, rt);
                        Save(rt, Path.Combine(dir, s.Id + "-" + v.id + ".png"));
                        report.AppendLine($"{v.id}: path {path} (renderer used {LightsLook.ActualMode(pipelines[path])}), real-time lamps {lights.Count}, median {ms:0.00} ms over {Runs} renders" + (shipLike5 ? " (ship: nothing moves, drawn as 5)" : ""));
                        if (v.id.StartsWith("2")) PerMesh(model, list, s.Biggest, report);
                        foreach (var l in lights) Object.DestroyImmediate(l.gameObject);
                        if (meshes != null) foreach (var pair in meshes) { Object.DestroyImmediate(pair.Key.sharedMesh); pair.Key.sharedMesh = pair.Value; }
                        LightsLook.Use(v.baked ? bakedKept : liveKept, LightsLook.Mode.Game);
                        model.SetActive(false);
                    }
                }
                foreach (var f in new[] { "lab_baked.glb", "nano_floor_0_baked.glb" }) report.AppendLine($"file {f}: {new FileInfo(LightsLamps.Dir + f).Length / 1024} KB");
                report.AppendLine($"file lab.glb: {new FileInfo("Assets/_Game/Art/Models/Lab/lab.glb").Length / 1024} KB, nano.glb: {new FileInfo("Assets/_Game/Art/Models/Ships/nano.glb").Length / 1024} KB");
                report.AppendLine($"graphics: {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}");
            }
            finally
            {
                QualitySettings.renderPipeline = before;
                cam.Render();   // makes the game's pipeline again now: URP writes its asset's MSAA into the quality settings when it starts, and a copy's 4 would stay in ProjectSettings otherwise
                cam.targetTexture = null;
                rt.Release();
            }
            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            Debug.Log("Lights: done\n" + report);
        }

        /// <summary>One rule for every real-time lamp: K fitted to both bakes as one (least squares).</summary>
        static void Calibrate(LightsScene[] scenes, LightsLamps lamps, StringBuilder report)
        {
            double xy = 0, xx = 0;
            foreach (var s in scenes)
            {
                s.Baked.SetActive(true);
                var fit = LightsLamps.Fit(s.Baked, lamps.Of(s.Baked, s.Scale), s.BakedOnly);
                s.BakeK = (float)(fit.xy / fit.xx);
                report.AppendLine($"fit {s.Id}: K {fit.xy / fit.xx:0.0000} from {fit.used} corners, relative error {fit.error:P1}");
                xy += fit.xy; xx += fit.xx;
                s.Baked.SetActive(false);
            }
            lamps.K = (float)(xy / xx);
            report.AppendLine($"bake factor (both models as one): {lamps.K:0.0000}");
        }

        static void PerMesh(GameObject model, List<LightsLamps.Lamp> list, string biggest, StringBuilder report)
        {
            int over = 0, count = 0, most = 0;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                count++;
                var n = LightsLamps.Touching(r, list);
                most = Mathf.Max(most, n);
                if (n > 8) over++;
                if (r.name == biggest) report.AppendLine($"  {r.name}: {n} of {list.Count} lamps reach its box; Forward lights it with {Mathf.Min(n, 8)} (8 per object at most)");
            }
            report.AppendLine($"  {count} meshes drawn, {over} reached by more than 8 lamps (Forward drops the rest), most {most}");
        }

        /// <summary>The triangles of every drawn mesh of the model (every submesh).</summary>
        static int Triangles(GameObject model)
        {
            model.SetActive(true);
            long n = 0;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                if (f.sharedMesh && f.TryGetComponent<Renderer>(out var r) && r.enabled)
                    for (var s = 0; s < f.sharedMesh.subMeshCount; s++) n += f.sharedMesh.GetIndexCount(s) / 3;
            model.SetActive(false);
            return (int)n;
        }

        static Texture2D one;

        /// <summary>Draws and waits for the GPU (a one-pixel read back).</summary>
        static void Draw(Camera cam, RenderTexture rt)
        {
            cam.Render();
            RenderTexture.active = rt;
            one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = null;
        }

        static double Time(Camera cam, RenderTexture rt)
        {
            var times = new List<double>();
            var clock = new Stopwatch();
            for (var i = 0; i < Runs; i++) { clock.Restart(); Draw(cam, rt); times.Add(clock.Elapsed.TotalMilliseconds); }
            times.Sort();
            return times[times.Count / 2];
        }

        static void Save(RenderTexture rt, string file)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("Lights: " + file);
        }
    }
}
