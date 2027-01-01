using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Measures how well every enemy stands out from the sky of every system it lives in (docs/design/04-combat-death.md → What you see): the light of the ship's brighter quarter against the sky behind it, as a contrast ratio.
    /// Only on demand, <c>GD_SHOTS=ContrastShot node tools/unity.js shot</c>: the lines "CONTRAST system foe ratio" in out/unity/shot.log.</summary>
    public static class ContrastShot
    {
        const int W = 960, H = 540;

        [SnapshotShot(900)]
        public static void Measure(GameRoot old, Camera oldCam)
        {
            if (!(System.Environment.GetEnvironmentVariable("GD_SHOTS") ?? "").Contains(nameof(ContrastShot))) return;
            foreach (var system in GameData.Load().Ids("systems")) Of(system);
        }

        static void Of(string system)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var world = root.Driver.Sim.World;
            var seen = new HashSet<string>();
            var own = false;
            for (int id = 2; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id) || world.Find<Fighter>()?.Has(id) != true || !seen.Add(world.Npcs.Get(id).FoeId)) continue;
                world.Bodies.Set(1, Body.At(world.Bodies.Get(id).Pos + new Vec2(-14f, 0f)));
                Snapshot.DrawAll(root);
                var model = root.Bodies.Of(id);
                if (!model) continue;
                if (!own) { own = true; Line(system, "you", cam, root.Bodies.Of(1)); }
                Line(system, world.Npcs.Get(id).FoeId, cam, model);
            }
        }

        static void Line(string system, string who, Camera cam, Transform model)
        {
            var with = Picture(cam);
            model.gameObject.SetActive(false);
            var without = Picture(cam);
            model.gameObject.SetActive(true);
            var ship = new List<float>();
            var sky = 0f;
            for (int i = 0; i < with.Length; i++)
            {
                if (Mathf.Abs(with[i].r - without[i].r) + Mathf.Abs(with[i].g - without[i].g) + Mathf.Abs(with[i].b - without[i].b) < 6) continue;
                ship.Add(Light(with[i])); sky += Light(without[i]);
            }
            if (ship.Count < 60) { Debug.Log($"CONTRAST {system} {who} - {ship.Count}"); return; }
            ship.Sort();
            Debug.Log(System.FormattableString.Invariant($"CONTRAST {system} {who} {(ship[ship.Count * 3 / 4] + .05f) / (sky / ship.Count + .05f):0.00} {ship.Count} ship {ship[ship.Count * 3 / 4]:0.000} sky {sky / ship.Count:0.000}"));
        }

        static float Light(Color32 c) => .2126f * Mathf.GammaToLinearSpace(c.r / 255f) + .7152f * Mathf.GammaToLinearSpace(c.g / 255f) + .0722f * Mathf.GammaToLinearSpace(c.b / 255f);

        static Color32[] Picture(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(W, H, 24);
            var png = new Texture2D(W, H, TextureFormat.RGB24, false);
            var was = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = was;
            RenderTexture.active = rt;
            png.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            var all = png.GetPixels32();
            Object.DestroyImmediate(png);
            return all;
        }
    }
}
