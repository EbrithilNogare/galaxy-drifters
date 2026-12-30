using System.IO;
using System.Linq;
using UnityEditor;
using GD.App.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>Marks a static method <c>(GameRoot, Camera)</c> that takes a feature's pictures after the boot ones; lower <see cref="Order"/> first (the world goes on from one to the next). From 200 on every method opens the scene itself, so the game it is given is gone: a method that uses it needs a number below 100.</summary>
    [System.AttributeUsage(System.AttributeTargets.Method)]
    public sealed class SnapshotShotAttribute : System.Attribute
    {
        public int Order { get; }
        public SnapshotShotAttribute(int order) { Order = order; }
    }

    /// <summary>Marks a static method <c>()</c> that puts the player's choices in place; run before every feature's pictures (one may have changed them), so a picture shows what a player sees.</summary>
    [System.AttributeUsage(System.AttributeTargets.Method)]
    public sealed class SnapshotSetupAttribute : System.Attribute { }

    /// <summary>A picture of the Boot scene as the game shows it, drawn by the editor: node tools/unity.js shot
    /// → out/unity/boot.png (1280 × 720), boot-phone.png (2340 × 1080) and boot-desktop.png (1920 × 1080), and the UI kit sample, out/unity/ui-*.png (UiKitShot). Needs a graphics card, so not on GitHub.</summary>
    public static class Snapshot
    {
        public static void Boot()
        {
            DataBake.Run(); // Show() loads the baked data; in batch mode the bake on editor load may not have run yet
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);   // features that add their own world do it in the first tick (Sol: the station and the pilots)
            Object.FindAnyObjectByType<GD.Features.Sol.View.SolView>()?.Draw();
            SetUp();
            Render(cam, 1280, 720, "boot");
            Render(cam, 2340, 1080, "boot-phone");   // a phone in landscape
            Render(cam, 1920, 1080, "boot-desktop"); // Full HD
            FeatureShots(root, cam);
            var shaders = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.shader).Distinct();
            foreach (var s in shaders)
                foreach (var msg in ShaderUtil.GetShaderMessages(s))
                    Debug.LogError($"Snapshot: shader {s.name}: {msg.message} ({msg.platform}, line {msg.line})");
            UiKitShot.Run(); // the UI kit sample at three screen sizes (the run command has no graphics device)
        }

        /// <summary>Every feature's own pictures: the static methods marked <see cref="SnapshotShotAttribute"/> (in the feature's Editor assembly, so a feature
        /// removed takes its pictures with it), in their order.</summary>
        static void FeatureShots(GameRoot root, Camera cam)
        {
            var shots = TypeCache.GetMethodsWithAttribute<SnapshotShotAttribute>()
                .OrderBy(m => ((SnapshotShotAttribute)System.Attribute.GetCustomAttribute(m, typeof(SnapshotShotAttribute))).Order);
            var only = System.Environment.GetEnvironmentVariable("GD_SHOTS");   // e.g. GD_SHOTS=LabShot,TradeShot: only those classes' pictures (a quicker look)
            foreach (var m in shots)
                if (string.IsNullOrEmpty(only) || only.Split(',').Contains(m.DeclaringType.Name)) { SetUp(); m.Invoke(null, new object[] { root, cam }); }
        }

        /// <summary>Every <see cref="SnapshotSetupAttribute"/> method.</summary>
        public static void SetUp()
        {
            foreach (var m in TypeCache.GetMethodsWithAttribute<SnapshotSetupAttribute>()) m.Invoke(null, null);
        }

        /// <summary>What LateUpdate would do in play: the bodies, then every feature view that has a public <c>Draw()</c> (editor pictures run no LateUpdate).</summary>
        public static void DrawAll(GameRoot root)
        {
            root.Draw();   // the player's ship drawn as the class flown
            root.Bodies.Draw();
            foreach (var view in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var type = view.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("GD.Features", System.StringComparison.Ordinal)) continue;
                type.GetMethod("Draw", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance, null, System.Type.EmptyTypes, null)?.Invoke(view, null);
            }
        }

        /// <summary>The camera's picture at that size → out/unity/&lt;name&gt;.png.</summary>
        public static void Render(Camera cam, int width, int height, string name)
        {
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;
            cam.Render();
            RenderTexture.active = rt;
            var png = new Texture2D(width, height, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var path = Path.GetFullPath($"../out/unity/{name}.png");
            File.WriteAllBytes(path, png.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(png);
            rt.Release();
            Debug.Log($"Snapshot: {path}");
        }
    }
}
