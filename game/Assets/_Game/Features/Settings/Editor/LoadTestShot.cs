using System.Diagnostics;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.DebugMenu;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Settings.Editor
{
    /// <summary>The Debug menu's load test in the editor (<c>node tools/unity.js shot</c>, out/unity/loadtest-*.png and a result line in the log: "LoadTestShot: best fit xN ..."): the test is started as the Debug button starts it
    /// and fed the frames of a loop that runs one Sim tick, draws the views and renders the game camera at 960 × 540 (read back, so the graphics card's time is in the frame), timed with a stopwatch. The editor has no
    /// player loop and no browser, so the frame rate is this Mac's editor, not the web build's: the proof that the search, the spawners and the readout work end to end. The world is shared with every later picture,
    /// so the shot ends with the normal world again: the extras are taken away, the views drawn without them (out/unity/loadtest-after.png), and it says so as an error when any is left.</summary>
    public static class LoadTestShot
    {
        [SnapshotShot(21)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { UnityEngine.Debug.LogError("Snapshot: no HudView in the game"); return; }
            SettingsSections.Data = GameData.Load();
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, false);
                var sim = root.Driver.Sim;
                int ships = Ships(sim), ore = Ore(sim);
                var drawn = root.Bodies.Count;
                if (!LoadTest.Toggle()) { UnityEngine.Debug.LogError("LoadTestShot: the test did not start"); return; }
                var watch = new Stopwatch();
                var target = new RenderTexture(960, 540, 24);
                var pixel = new Texture2D(1, 1);
                var was = cam.targetTexture;
                int rounds = 0, shots = 0;
                double last = 0;
                var total = Stopwatch.StartNew();
                while (total.Elapsed.TotalSeconds < 60)   // it never ends by itself
                {
                    watch.Restart();
                    root.Driver.Step(1);
                    Snapshot.DrawAll(root);
                    cam.targetTexture = target;
                    cam.Render();
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // waits for the card to finish the picture
                    RenderTexture.active = null;
                    cam.targetTexture = was;
                    var dt = (float)watch.Elapsed.TotalSeconds;
                    LoadTest.Current.Frame(dt);
                    rounds++;
                    if (total.Elapsed.TotalSeconds - last > 12 && shots < 3)
                    {
                        last = total.Elapsed.TotalSeconds; shots++;
                        Picture(root, cam, hud, "loadtest-" + shots);
                    }
                }
                Picture(root, cam, hud, "loadtest-fit");
                UnityEngine.Debug.Log($"LoadTestShot: best fit x{LoadTest.Current.Search.Fit:0.##} after {LoadTest.Current.Judged} judgements, {rounds} frames and {total.Elapsed.TotalSeconds:0} s; the world: {Ships(sim)} ships, {Ore(sim)} ore (before: {ships} and {ore})");
                LoadTest.Stop();
                Object.DestroyImmediate(target); Object.DestroyImmediate(pixel);
                for (var i = 0; i < 40 && (Ships(sim) > ships || Ore(sim) > ore); i++) root.Driver.Step(20);   // the extras go a few dozen a tick
                HudShot.Go(root, hud, false);   // draws every view again: the objects of the extras go with them
                HudShot.Take(root, cam, hud, 1920, 1080, false, "loadtest-after");
                var left = $"LoadTestShot: stopped: {Ships(sim)} ships, {Ore(sim)} ore, {root.Bodies.Count} bodies drawn (before: {ships}, {ore}, {drawn})";
                if (Ships(sim) > ships || Ore(sim) > ore) UnityEngine.Debug.LogError(left); else UnityEngine.Debug.Log(left);
            });
        }

        /// <summary>The HUD picture with the card in it, at the card's own order (51, over the pilots' tags at 5): the picture draws the canvases at or under the HUD's order, so the HUD's is raised to 52 for it (nothing of the HUD lies where the card is).</summary>
        static void Picture(GameRoot root, Camera cam, HudView hud, string name)
        {
            var was = hud.Root.Canvas.sortingOrder;
            hud.Root.Canvas.sortingOrder = 52;
            HudShot.Take(root, cam, hud, 1920, 1080, false, name);
            hud.Root.Canvas.sortingOrder = was;
        }

        static int Ships(Simulation sim) { var n = 0; for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Alive(id) && (sim.World.Npcs.Has(id) || sim.World.Ships.Has(id))) n++; return n; }
        static int Ore(Simulation sim) { var n = 0; for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Alive(id) && sim.World.Pickups.Has(id) && sim.World.Pickups.Get(id).Taken == 0) n++; return n; }
    }
}
