using System.IO;
using System.Linq;
using UnityEditor;
using GD.App.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>A picture of the Boot scene as the game shows it, drawn by the editor: node tools/unity.js shot
    /// → out/unity/boot.png (1280 × 720), and the UI kit sample, out/unity/ui-*.png (UiKitShot). Needs a graphics card, so not on GitHub.</summary>
    public static class Snapshot
    {
        public static void Boot()
        {
            DataBake.Run(); // Show() loads the baked data; in batch mode the bake on editor load may not have run yet
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var cam =Object.FindAnyObjectByType<GameRoot>().Show();
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.aspect = 1280f / 720f;
            cam.Render();
            RenderTexture.active = rt;
            var png = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            var path = Path.GetFullPath("../out/unity/boot.png");
            File.WriteAllBytes(path, png.EncodeToPNG());
            RenderTexture.active = null;
            Debug.Log($"Snapshot: {path}");
            var shaders = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.shader).Distinct();
            foreach (var s in shaders)
                foreach (var msg in ShaderUtil.GetShaderMessages(s))
                    Debug.LogError($"Snapshot: shader {s.name}: {msg.message} ({msg.platform}, line {msg.line})");
            UiKitShot.Run(); // the UI kit sample at three screen sizes (the run command has no graphics device)
        }
    }
}
