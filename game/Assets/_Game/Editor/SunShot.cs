using System.IO;
using System.Linq;
using GD.App.View;
using GD.Features.Sol.Sim;
using GD.Features.Sol.View;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.EditorTools
{
    /// <summary>Pictures of every sun look of data/sun.json over Sol as the game camera sees it at the start (top down, the sun and Earth behind, Earth Station
    /// near): out/unity/sun/today.png (the game's sun now) and out/unity/sun/&lt;nn&gt;-&lt;id&gt;.png, 1920 × 1080, each with its own light (SunDisc.Light).
    /// For the round 3 proposals (design/proposals.html; the webp copies in design/renders/sun/). Needs a graphics card: run it like `shot` (with graphics),
    /// not through `run` (which starts Unity without one). Changes nothing on disk but the pictures.</summary>
    public static class SunShot
    {
        public const int Width = 1920, Height = 1080;

        public static void Run()
        {
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var scale = rp ? rp.renderScale : 1f;
            if (rp) rp.renderScale = 1f;   // the Mobile asset draws at 0.8: full scale for the pictures, then back
            var async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // else the first picture shows the cyan stand-in shader
            try { Shoot(); }
            finally { if (rp) rp.renderScale = scale; UnityEditor.ShaderUtil.allowAsyncCompilation = async; }
        }

        static void Shoot()
        {
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Directory.CreateDirectory(Path.GetFullPath("../out/unity/sun"));
            Snapshot.Render(cam, Width, Height, "sun/today");   // twice: the first picture after the scene opens draws some models with stand-in materials
            Snapshot.Render(cam, Width, Height, "sun/today");

            var data = GameData.Load();
            var sol = Object.FindAnyObjectByType<SolView>();
            var old = sol ? sol.transform.Find("sun") : null;
            var spec = SolFeature.Home(data).Backdrop.FirstOrDefault(b => b.Id == "sun");
            if (!old || spec == null) { Debug.LogError("SunShot: no backdrop \"sun\" in Sol"); return; }
            foreach (var r in old.GetComponentsInChildren<Renderer>()) r.enabled = false;
            var key = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);

            var n = 0;
            foreach (var look in data.Get(SunLook.Topic()))
            {
                n++;
                var disc = SunDisc.Create(sol.transform, look, spec.Size / 2f, cam.transform.rotation);
                disc.transform.position = old.position;
                SunDisc.Light(look, key);
                Snapshot.Render(cam, Width, Height, $"sun/{n:00}-{look.Id}");
                Object.DestroyImmediate(disc);
            }
            Debug.Log($"SunShot: {n} look(s)");
        }
    }
}
