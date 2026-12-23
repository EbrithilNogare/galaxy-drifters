using System.IO;
using GD.App.View;
using GD.Core.View;
using GD.DebugMenu;
using GD.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.EditorTools
{
    /// <summary>The model viewer as a picture (out/unity/viewer.png): the scene started the way the game starts it (its Start, its framing), over a model, with the list, Back, Reset view, and Outside and a key per deck.
    /// It opens the viewer scene, so it runs after every picture of the game (the last one). The model is turned and zoomed first, so the picture is of a viewer that Reset view would change.</summary>
    public static class ViewerShot
    {
        [SnapshotShot(100)]
        public static void Shot(GameRoot ignored, Camera ignoredToo)
        {
            EditorSceneManager.OpenScene(DebugMenuSetup.ViewerScene, OpenSceneMode.Single);
            new GameObject("EventSystem").AddComponent<EventSystem>();   // Start would make one with DontDestroyOnLoad, which only a running game can do
            var viewer = Object.FindAnyObjectByType<ModelViewer>();
            Call(viewer, "Start");
            var turn = typeof(ModelViewer).GetMethod("Turn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            turn.Invoke(viewer, new object[] { new Vector2(60, 20) });   // turned by the hand
            Call(viewer, "LateUpdate");
            Compose(Camera.main, "../out/unity/viewer.png");

            const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var pivot = (Transform)typeof(ModelViewer).GetField("pivot", own).GetValue(viewer);
            while (pivot.childCount > 0) Object.DestroyImmediate(pivot.GetChild(0).gameObject);   // Pick would Destroy it, which only a running game can do
            var catalog = (ModelCatalog)typeof(ModelViewer).GetField("catalog", own).GetValue(viewer);
            typeof(ModelViewer).GetMethod("Pick", own).Invoke(viewer, new object[] { System.Array.FindIndex(catalog.entries, e => e.model.name == "lab") });
            Call(viewer, "LateUpdate");
            Compose(Camera.main, "../out/unity/viewer-lab.png");   // the Lab room: one level of every machine
        }

        /// <summary>What the viewer shows at 1920 x 1080: the world drawn by <paramref name="cam"/> with the screen's UI over it, as a PNG at <paramref name="file"/> (relative to the game folder).</summary>
        public static void Compose(Camera cam, string file)
        {
            const int w = 1920, h = 1080;
            var world = new RenderTexture(w, h, 24);
            cam.targetTexture = world; cam.aspect = (float)w / h; cam.Render(); cam.targetTexture = null;

            var uiGo = new GameObject("ViewerShotCamera");
            var ui = uiGo.AddComponent<Camera>();
            ui.orthographic = true; ui.orthographicSize = h / 2f; ui.nearClipPlane = 0.1f; ui.farClipPlane = 1000f;
            ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.clear;
            const int layer = 5;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) SetLayer(canvas.transform, layer);
            ui.cullingMask = 1 << layer;
            var glass = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            ui.targetTexture = glass;
            foreach (var root in Object.FindObjectsByType<UiRoot>(FindObjectsSortMode.None)) { root.DrawThrough(ui); root.Apply(w, h, false); }
            Canvas.ForceUpdateCanvases();
            ui.Render(); Canvas.ForceUpdateCanvases(); ui.Render();
            var below = Read(world, w, h); var above = Read(glass, w, h);
            var a = above.GetPixels32(); var b = below.GetPixels32();
            for (var i = 0; i < b.Length; i++)
            {
                int k = 255 - a[i].a;
                b[i] = new Color32((byte)Mathf.Min(255, a[i].r + b[i].r * k / 255), (byte)Mathf.Min(255, a[i].g + b[i].g * k / 255), (byte)Mathf.Min(255, a[i].b + b[i].b * k / 255), 255);
            }
            below.SetPixels32(b);
            var path = Path.GetFullPath(file);
            File.WriteAllBytes(path, below.EncodeToPNG());
            Debug.Log("Snapshot: " + path);
            RenderTexture.active = null;
            Object.DestroyImmediate(uiGo); Object.DestroyImmediate(world); Object.DestroyImmediate(glass); Object.DestroyImmediate(below); Object.DestroyImmediate(above);
        }

        static void Call(object target, string method) =>
            target.GetType().GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(target, null);

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }

        static Texture2D Read(RenderTexture rt, int w, int h)
        {
            RenderTexture.active = rt;
            var png = new Texture2D(w, h, TextureFormat.RGBA32, false);
            png.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            return png;
        }
    }
}
