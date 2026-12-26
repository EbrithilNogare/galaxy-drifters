using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GD.Core.Sim;
using GD.Core.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.EditorTools
{
    /// <summary>The game's side of the Blender look check (art/kit.py → the Unity look, docs/design/06-art-style.md → Check a model): four models alone in an empty scene, lit and graded by
    /// <see cref="WorldLook"/> from data/light.json, each turned to face north as the game turns ships, seen from the game camera's angle and framed on its own bounds, 960 × 720 →
    /// out/unity/match-&lt;name&gt;.png, without the soft glow and the dark corners (they belong to the screen, not to the model); the cameras → out/unity/match.json, which art/unity_match.py renders the same in Blender. Needs graphics: the editor binary with
    /// <c>-batchmode -executeMethod GD.EditorTools.BlenderMatchShot.Run -quit</c> (not <c>tools/unity.js run</c>, which is -nographics).</summary>
    public static class BlenderMatchShot
    {
        const int W = 960, H = 720;

        public static void Run()
        {
            ShaderUtil.allowAsyncCompilation = false;   // else the first picture shows the stand-in shader
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data = ModelSetups.Data();
            var look = LightTuning.Of(data);
            WorldLook.Apply(look);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x07, 0x08, 0x0b, 0xff);
            cam.fieldOfView = GameCamera.Fov;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 5000f;
            WorldLook.Grade(cam, look);
            WorldLook.SetGlow(GlowLevel.Off);
            if (cam.GetComponentInChildren<Volume>().sharedProfile.TryGet<Vignette>(out var corners)) corners.active = false;
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(ModelSetups.Parts);
            var cobalt = Color.magenta;
            foreach (var r in data.Get(Resource.Topic())) if (r.Id == "cobalt") ColorUtility.TryParseHtmlString(r.Color, out cobalt);
            var lines = new List<string>();
            foreach (var (id, name) in new[] { ("nano", "nano"), ("station_hoop", "earth-station"), ("ore_nodule_3", "cobalt-rock"), ("wenna_warship", "wenna") })
            {
                var model = ModelSetups.Load(id);
                if (!model) { Debug.LogError("BlenderMatchShot: no model " + id); continue; }
                var go = Object.Instantiate(model);
                go.transform.rotation = Quaternion.Euler(0f, SimSpace.ModelYaw, 0f);
                ModelParts.Fill(go, parts);
                ModelParts.Show(go, Side.Outside, true);   // the player's ship: with its detail layer
                WorldLook.Finish(go);
                if (name == "cobalt-rock") Veins(go, cobalt);
                var b = ModelParts.BoundsOf(go);
                var dir = new Vector3(0f, GameCamera.Height, -GameCamera.Back).normalized;
                var dist = b.extents.magnitude / Mathf.Sin(GameCamera.Fov * 0.5f * Mathf.Deg2Rad) * 1.02f;
                cam.transform.position = b.center + dir * dist;
                cam.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                cam.aspect = (float)W / H;
                LookShot.Warm(cam);
                Snapshot.Render(cam, W, H, "match-" + name);
                lines.Add(string.Format(CultureInfo.InvariantCulture, "  {{\"name\": \"{0}\", \"id\": \"{1}\", \"camera\": [{2}, {3}, {4}], \"target\": [{5}, {6}, {7}], \"fov\": {8}, \"size\": [{9}, {10}]}}",
                    name, id, cam.transform.position.x, cam.transform.position.y, cam.transform.position.z, b.center.x, b.center.y, b.center.z, GameCamera.Fov, W, H));
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.GetFullPath("../out/unity/match.json"), "[\n" + string.Join(",\n", lines) + "\n]\n");
        }

        /// <summary>The veins of a rock at full glow in the mineral's colour, as Mining's RockView tints them.</summary>
        static void Veins(GameObject rock, Color glow)
        {
            var veins = ModelTint.Own(rock, "vein", "vein_hot", "vein_dark");
            if (veins.TryGetValue("vein", out var v)) { ModelTint.Glow(v, glow); ModelTint.Surface(v, glow * 0.06f); }
            if (veins.TryGetValue("vein_hot", out var h)) { var hot = Color.Lerp(glow, Color.white, 0.12f); ModelTint.Glow(h, hot); ModelTint.Surface(h, hot * 0.06f); }
            if (veins.TryGetValue("vein_dark", out var d)) { ModelTint.Glow(d, glow * 0.35f); ModelTint.Surface(d, glow * 0.1f); }
        }
    }
}
