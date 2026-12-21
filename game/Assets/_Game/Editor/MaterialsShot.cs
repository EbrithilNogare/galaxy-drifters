using System.IO;
using System.Linq;
using GD.DebugMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.EditorTools
{
    /// <summary>The viewer's Materials page as pictures, drawn by the editor: each material on the stage (cube, sphere, torus, rock, ship), as the viewer frames it, turned a little so the light crosses them. One PNG each in
    /// out/unity/materials/ and a contact sheet, out/unity/materials-sheet.png (rows of 4, in the order of MaterialSetup.Table). Needs graphics, so not through tools/unity.js run (that is -nographics):
    /// <c>Unity.exe -batchmode -projectPath game -executeMethod GD.EditorTools.MaterialsShot.Run -quit</c>. Environment GD_MATERIALS="lava,rust" draws only those.</summary>
    public static class MaterialsShot
    {
        const int W = 1920, H = 1080, Thumb = 440;

        public static void Run()
        {
            ShaderUtil.allowAsyncCompilation = false;   // else the first pictures show the stand-in shader
            EditorSceneManager.OpenScene(DebugMenuSetup.ViewerScene, OpenSceneMode.Single);
            new GameObject("EventSystem").AddComponent<EventSystem>();   // Start would make one with DontDestroyOnLoad, which only a running game can do
            var viewer = Object.FindAnyObjectByType<ModelViewer>();
            Call(viewer, "Start");
            foreach (var root in Object.FindObjectsByType<GD.UI.UiRoot>(FindObjectsSortMode.None)) root.Apply(W, H, false);   // the list takes the width it has on a 1920 x 1080 screen
            Call(viewer, "SetPage", true);
            var ui = (ViewerUi)typeof(ModelViewer).GetField("ui", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(viewer);
            ui.SetTab(true);                                       // the tab a press would have lit
            Call(viewer, "Turn", new Vector2(50, 22));            // all five turned by the hand, so no flat face looks straight into the light
            var only = (System.Environment.GetEnvironmentVariable("GD_MATERIALS") ?? "").Split(',', System.StringSplitOptions.RemoveEmptyEntries);
            var dir = Path.GetFullPath("../out/unity/materials");
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            cam.aspect = (float)W / H;                        // the viewer frames by the screen's shape
            Debug.Log($"MaterialsShot: screen {Screen.width}x{Screen.height}, camera aspect {cam.aspect}");
            Call(viewer, "PickMaterial", System.Array.FindIndex(MaterialSetup.Table, d => d.Id == "chrome"));   // a mirror: the first reflecting draw is what makes the probe
            Call(viewer, "LateUpdate");
            DynamicGI.UpdateEnvironment();                          // the studio sky becomes the reflection probe over the first renders: draw a few and throw them away, else metal is black in the first pictures
            for (var warm = 0; warm < 4; warm++) Object.DestroyImmediate(Grab(cam));
            var table = MaterialSetup.Table;
            var thumbs = new Texture2D[table.Length];
            for (var i = 0; i < table.Length; i++)
            {
                if (only.Length > 0 && !only.Contains(table[i].Id)) continue;
                Call(viewer, "PickMaterial", i);
                Call(viewer, "LateUpdate");
                var shot = Grab(cam);
                File.WriteAllBytes(Path.Combine(dir, table[i].Id + ".png"), shot.EncodeToPNG());
                thumbs[i] = shot;
            }
            Sheet(thumbs);
            Call(viewer, "PickMaterial", System.Array.FindIndex(table, d => d.Id == "hull_plating"));
            Call(viewer, "LateUpdate");
            ViewerShot.Compose(cam, "../out/unity/viewer-materials.png");   // the whole screen: list, tabs, keys, caption
            Debug.Log("MaterialsShot: " + dir);
        }

        static Texture2D Grab(Camera cam)
        {
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt; cam.aspect = (float)W / H; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt;
            var png = new Texture2D(W, H, TextureFormat.RGBA32, false);
            png.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return png;
        }

        /// <summary>The free part of each picture (right of where the list stands) shrunk into rows of four.</summary>
        static void Sheet(Texture2D[] all)
        {
            var shots = all.Where(t => t).ToArray();                     // only the pictures made, packed
            const int cols = 4;
            var from = Mathf.RoundToInt(W * 0.26f);
            var cw = W - from;
            var th = Thumb * H / cw;
            var rows = (shots.Length + cols - 1) / cols;
            var sheet = new Texture2D(cols * Thumb, rows * th, TextureFormat.RGBA32, false);
            for (var i = 0; i < shots.Length; i++)
            {
                int ox = i % cols * Thumb, oy = (rows - 1 - i / cols) * th;
                for (var y = 0; y < th; y++)
                    for (var x = 0; x < Thumb; x++)
                        sheet.SetPixel(ox + x, oy + y, shots[i].GetPixelBilinear((from + (x + 0.5f) / Thumb * cw) / W, (y + 0.5f) / th));
            }
            sheet.Apply();
            File.WriteAllBytes(Path.GetFullPath("../out/unity/materials-sheet.png"), sheet.EncodeToPNG());
        }

        static void Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(target, args);
    }
}
