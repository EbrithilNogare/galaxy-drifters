using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GD.EditorTools
{
    /// <summary>Every model of the game with its materials, as the game draws them (docs/design/06-art-style.md → Check a model): sheets of 24 → out/unity/models-&lt;n&gt;.png, and close-ups → out/unity/close-&lt;name&gt;.png, where a picture that
    /// lies wrongly on a face shows. <c>GD_CLOSE="station_hoop@48,17@14;nano@0,0@8"</c> chooses other close-ups: the model, the place on it (cells, x to the right and y up as in Blender) how many cells are seen and, if the game draws it scaled (a station: <c>cells</c> of data/systems.json by its built width), the scale;
    /// <c>GD_SHEETS=0</c> leaves the sheets out. Needs graphics: the editor binary with <c>-batchmode -executeMethod GD.EditorTools.ModelSheetShot.Run -quit</c>, as BlenderMatchShot.</summary>
    public static class ModelSheetShot
    {
        const int W = 320, H = 270, Across = 6, Down = 4;
        const string Close = "station_hoop@48,17@13@.872;station_hoop@46.3,8.2@6@.872;station_hoop@39,33@13@.872;station_sunflower@28,12@22;station_town@62,20@18;station_piers@0,0@30;station_gate@40,10@20;nano@0,0@8;maxt@0,2@12;wenna_warship@0,0@10;astation_tesk@20,20@40";

        public static void Run()
        {
            ShaderUtil.allowAsyncCompilation = false;   // else the first picture shows the stand-in shader
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var look = LightTuning.Of(ModelSetups.Data());
            WorldLook.Apply(look);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x07, 0x08, 0x0b, 0xff);
            cam.fieldOfView = GameCamera.Fov;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 5000f;
            WorldLook.Grade(cam, look);
            WorldLook.SetGlow(GlowLevel.Off);
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(ModelSetups.Parts);
            foreach (var one in (Environment.GetEnvironmentVariable("GD_CLOSE") ?? Close).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var words = one.Split('@');
                var at = words[1].Split(',').Select(n => float.Parse(n, CultureInfo.InvariantCulture)).ToArray();
                var scale = words.Length > 3 ? float.Parse(words[3], CultureInfo.InvariantCulture) : 1f;
                var go = Stand(ModelSetups.Load(words[0]), parts);
                go.transform.localScale = Vector3.one * scale;
                var top = ModelParts.BoundsOf(go).max.y;
                Aim(cam, new Vector3(at[0] * scale, top - .5f, at[1] * scale), float.Parse(words[2], CultureInfo.InvariantCulture), 1200f / 900f);
                Snapshot.Render(cam, 1200, 900, $"close-{words[0]}-{words[1].Replace(',', '_')}");
                Object.DestroyImmediate(go);
            }
            if (Environment.GetEnvironmentVariable("GD_SHEETS") == "0") return;
            var all = AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { "Assets/_Game/Art/Models" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.EndsWith("parts.glb", StringComparison.Ordinal)).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            for (var from = 0; from < all.Length; from += Across * Down) Sheet(cam, parts, all.Skip(from).Take(Across * Down).ToArray(), from / (Across * Down) + 1);
        }

        static GameObject Stand(GameObject model, GameObject parts)
        {
            var go = Object.Instantiate(model);
            go.transform.rotation = Quaternion.Euler(0f, SimSpace.ModelYaw, 0f);
            ModelParts.Fill(go, parts);
            ModelParts.Show(go, Side.Outside, true);
            WorldLook.Finish(go);
            return go;
        }

        static void Aim(Camera cam, Vector3 at, float cells, float aspect)
        {
            var dir = new Vector3(0f, GameCamera.Height, -GameCamera.Back).normalized;
            cam.aspect = aspect;
            cam.transform.position = at + dir * (cells * .5f / Mathf.Min(1f, aspect) / Mathf.Tan(GameCamera.Fov * .5f * Mathf.Deg2Rad));
            cam.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
        }

        static void Sheet(Camera cam, GameObject parts, IReadOnlyList<string> paths, int number)
        {
            var sheet = new Texture2D(W * Across, H * Down, TextureFormat.RGB24, false);
            var rt = new RenderTexture(W, H, 24);
            for (var i = 0; i < paths.Count; i++)
            {
                var go = Stand(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]), parts);
                var b = ModelParts.BoundsOf(go);
                Aim(cam, b.center, Mathf.Max(b.size.x * H / W, b.size.z) * 1.08f + b.size.y * .5f, (float)W / H);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, W, H), i % Across * W, (Down - 1 - i / Across) * H);
                RenderTexture.active = null; cam.targetTexture = null;
                Object.DestroyImmediate(go);
            }
            var path = Path.GetFullPath($"../out/unity/models-{number}.png");
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Debug.Log($"Sheet {number}: {string.Join(" ", paths.Select(Path.GetFileNameWithoutExtension))}");
            rt.Release(); Object.DestroyImmediate(sheet);
        }
    }
}
