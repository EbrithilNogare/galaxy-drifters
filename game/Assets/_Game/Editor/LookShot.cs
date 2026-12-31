using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The world's look at three zooms (out/unity/look-out.png, look-start.png, look-in.png, 1920 × 1080; look-closest.png: the closest zoom with the camera on the player): the dust and scrap below the plane, the light and the models'
    /// finish (data/layers.json, data/light.json), with the player's ship and a crew ship side by side near Earth Station. Part of <c>node tools/unity.js shot</c>;
    /// <see cref="Run"/> takes only these (a quicker check of a light change).</summary>
    public static class LookShot
    {
        public static void Run()
        {
            var root = Open(out var cam);
            Shots(root, cam);
        }

        /// <summary>Earth Station (data/systems.json) at the farthest and the closest zoom, on the landing pad, and the closest on a module of the ring: out/unity/station-out.png, station-in.png, station-rim.png (needs graphics, so not tools/unity.js run: Unity.exe -batchmode -projectPath game -executeMethod GD.EditorTools.LookShot.Station -quit).</summary>
        public static void Station()
        {
            var root = Open(out var cam);
            var at = GD.Features.Sol.Sim.SolFeature.Home(GameData.Load()).Stations[0].At;
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(at);
            root.Driver.Step(1);
            var view = Object.FindAnyObjectByType<GameCamera>();
            Frame(root, cam, view.ZoomMax, "station-out", at, Vec2.Zero);
            Frame(root, cam, view.ZoomMin, "station-in", at, Vec2.Zero);
            Frame(root, cam, view.ZoomMin, "station-rim", at, new Vec2(24f, 24f));
            Back(root);
        }

        static GameRoot Open(out Camera cam)
        {
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // else the first picture shows the stand-in shader
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            Warm(cam);
            return root;
        }

        [SnapshotShot(1)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var at = Place(root);
            var view = Object.FindAnyObjectByType<GameCamera>();
            foreach (var (zoom, name) in new[] { (view.ZoomMax, "look-out"), (1f, "look-start"), (view.ZoomMin, "look-in") }) Frame(root, cam, zoom, name, at);
            Frame(root, cam, view.ZoomMin, "look-closest", at, new Vec2(0f, 0f));   // the camera follows the player: at the closest zoom the ship's length fills data/camera.json "fill" of the height
            Back(root);
        }

        /// <summary>The Drain with the ship on the black hole (out/unity/look-hole-out.png, look-hole-06.png, look-hole-closest.png): fully out, at 0.6 and at the closest zoom. It runs last (the game is built afresh in the Drain from a save through GameRoot's carry-over).</summary>
        [SnapshotShot(210)]
        public static void Hole(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "drain" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            Warm(cam);
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);   // the middle of the Drain: the hole
            root.Driver.Step(1);
            var view = Object.FindAnyObjectByType<GameCamera>();
            view.LookAt(SimSpace.ToWorld(Vec2.Zero));   // before the first DrawAll: the sky is placed by where the camera looks
            foreach (var (zoom, name) in new[] { (view.ZoomMax, "look-hole-out"), (0.6f, "look-hole-06"), (view.ZoomMin, "look-hole-closest") }) Frame(root, cam, zoom, name, Vec2.Zero, Vec2.Zero);
        }

        /// <summary>One picture drawn and thrown away: the first one after loading shows stand-in materials.</summary>
        public static void Warm(Camera cam)
        {
            var rt = new RenderTexture(64, 36, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            rt.Release();
        }

        /// <summary>The player's ship and a crew ship side by side near the station; returns where the player is.</summary>
        public static Vec2 Place(GameRoot root)
        {
            var sim = root.Driver.Sim;
            var at = new Vec2(30f, -8f);
            sim.World.Bodies.Get(1) = Body.At(at);
            var crew = 0;
            for (int id = 2; id < sim.World.NextId && crew == 0; id++) if (sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id)) crew = id;
            if (crew != 0) sim.World.Bodies.Get(crew) = Body.At(at + new Vec2(7f, 3f));
            root.Driver.Step(1);
            if (crew != 0) sim.World.Bodies.Get(crew) = Body.At(at + new Vec2(7f, 3f));
            root.Driver.Step(1);
            return at;
        }

        /// <summary>One picture at that zoom, looking between the two ships.</summary>
        public static void Frame(GameRoot root, Camera cam, float zoom, string name, Vec2 at, Vec2? look = null)
        {
            var view = Object.FindAnyObjectByType<GameCamera>();
            view.SetZoom(zoom);
            Snapshot.DrawAll(root);
            view.LookAt(SimSpace.ToWorld(at + (look ?? new Vec2(3.5f, 1.5f))));
            cam.aspect = 1920f / 1080f;
            Layers();
            Snapshot.Render(cam, 1920, 1080, name);
        }

        static void Back(GameRoot root)
        {
            var sim = root.Driver.Sim;
            Object.FindAnyObjectByType<GameCamera>().SetZoom(1f);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }

        /// <summary>What the background layers do in LateUpdate (editor pictures run none): whichever of them the build has.</summary>
        static void Layers()
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var t = mb.GetType();
                if (t.Namespace != "GD.Core.View") continue;
                var draw = t.GetMethod("Draw", any, null, System.Type.EmptyTypes, null) ?? (t.Name == "Motes" || t.Name == "Debris" ? t.GetMethod("LateUpdate", any) : null);
                if (draw == null || !(t.Name == "Dust" || t.Name == "Motes" || t.Name == "Debris")) continue;
                draw.Invoke(mb, null);
                Debug.Log($"LookShot: {mb.name} count {t.GetProperty("Count")?.GetValue(mb)}");
            }
        }
    }
}
