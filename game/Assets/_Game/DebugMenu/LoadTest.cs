using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using Unity.Profiling;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>The Debug section's load test (bottom left, over everything, above the FPS counter): it asks the game to make the world 1, 2, 4 ... times as full as the normal Sol world (the command <see cref="WorldLoad.Name"/>: the
    /// real spawners of every feature that fills the world add more of what they add, and nothing else is changed) and finds how much the game carries at the target frame rate. Every <see cref="LoadTuning.IntervalSeconds"/> it judges the frame
    /// rate (<see cref="LoadSearch"/>: up while it holds, down while it does not, the step narrowing each time the direction turns) until it settles, then it keeps that load and says so; the numbers are data/loadtest.json.
    /// The readout shows the frame rate, the triangles and draw calls (the profiler's counters where the build has them; release players do not, so then the triangles of the visible renderers' meshes and their materials, worked out once
    /// per judgement just after the frame rate was measured, shown with a "~"; N/A when even that finds nothing, never 0), the ships and the ore in the world and the factor. Stop puts the normal world back (it is also
    /// put back when the object goes away). Debug only: what the load makes is never saved and pays nothing (Core's <see cref="WorldLoad"/>).</summary>
    public sealed class LoadTest : MonoBehaviour
    {
        const int CardW = 300, CardH = 70, Lift = 106;   // above the FPS counter's card (8 up, 92 tall)
        const float TextEvery = 0.25f;

        static LoadTest shown;

        LoadTuning tuning;
        LoadSearch search;
        TickDriver driver;
        UiRoot root;
        UiText line1, line2, line3, line4;
        ProfilerRecorder triangles, drawCalls;
        float t, measured, textIn, liveFps;
        int frames;
        float bestFactor = 1f, bestFps;
        string result;
        string trisText = "N/A", drawsText = "N/A";
        readonly Dictionary<Mesh, int> meshTriangles = new Dictionary<Mesh, int>();
        readonly List<Material> materials = new List<Material>();

        public static bool On => shown;

        /// <summary>Starts the test, or stops it when it is running; returns whether it runs now. Nothing starts without a game (the model viewer's scene).</summary>
        public static bool Toggle()
        {
            if (shown) { Stop(); return false; }
            var data = SettingsSections.Data;
            var driver = FindAnyObjectByType<TickDriver>();
            if (data == null || driver == null || driver.Sim == null) { Debug.LogWarning("load test: there is no game running"); return false; }
            var go = new GameObject("Load test");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            shown = go.AddComponent<LoadTest>();
            shown.Begin(data, driver);
            return true;
        }

        /// <summary>Ends the test and puts the normal world back.</summary>
        public static void Stop()
        {
            if (!shown) return;
            shown.Restore();
            var go = shown.gameObject;
            shown = null;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }

        /// <summary>What the last settled run found, for a test or a picture: the factor it settled on, and null while it still searches.</summary>
        public static float? SettledFactor => shown && shown.search != null && shown.search.Settled ? shown.search.Factor : (float?)null;

        public static float Factor => shown && shown.search != null ? shown.search.Factor : 1f;

        void Begin(GD.Data.DataSet data, TickDriver driver)
        {
            this.driver = driver;
            tuning = LoadTuning.Of(data);
            search = new LoadSearch(tuning);
            root = UiRoot.Create("Load test", 51, transform);
            var card = Kit.Card(root.Art, 8, Lift, CardW, CardH, 4, FrameStyle.Glass, Corner.BottomLeft);
            card.raycastTarget = true;   // a press on it is the GUI's, never a move of the ship
            UiMove.On(card.rectTransform, card.gameObject, CardH, CardW);
            line1 = Kit.Text(card.transform, "", 8, 8, Palette.Text);
            line2 = Kit.Text(card.transform, "", 8, 22, Palette.Dim);
            line3 = Kit.Text(card.transform, "", 8, 34, Palette.Dim);
            line4 = Kit.Text(card.transform, "", 8, 52, Palette.Amber);
            Kit.Button(card.transform, CardW - 8 - 48, 6, 48, 16, "Stop", () => Stop(), 1);
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            liveFps = 60f;
            Geometry();
            Debug.Log($"load test: started, x1 (target {tuning.TargetFps} fps, judged every {tuning.IntervalSeconds} s)");
        }

        /// <summary>The normal world again (the edit mode runs no OnDestroy, so Stop asks for it too).</summary>
        void Restore() { if (driver && driver.Sim != null) DebugMenu.Send(WorldLoad.Name, new Vec2(1f, 0f)); }

        void OnDestroy()
        {
            triangles.Dispose(); drawCalls.Dispose();
            Restore();
            if (root) { if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject); }
            if (shown == this) shown = null;
        }

        void Update()
        {
            if (!driver) { Stop(); return; }   // the game is gone (the model viewer's scene): nothing to test
            Frame(Time.unscaledDeltaTime);
        }

        /// <summary>The test running now, or null.</summary>
        public static LoadTest Current => shown;
        public UiRoot Root => root;
        public bool Settled => search != null && search.Settled;

        /// <summary>One frame that took <paramref name="dt"/> seconds (<see cref="Update"/> calls it; the editor's pictures call it with the time their own frames take, as no player loop runs there).</summary>
        public void Frame(float dt)
        {
            if (search == null) return;
            t += dt;
            if (dt > 0f) liveFps = Mathf.Lerp(liveFps, 1f / dt, .08f);
            if (t > tuning.WarmupSeconds) { frames++; measured += dt; }   // the new load is made in the first part of an interval: its hitches are not judged
            if (t >= tuning.IntervalSeconds && !search.Settled) Judge();
            textIn -= dt;   // the frames' own time, not the player's clock: the editor's pictures run no player loop
            if (textIn <= 0f) { textIn = TextEvery; Draw(); }
        }

        void Judge()
        {
            var fps = measured > 0f ? frames / measured : 0f;
            var before = search.Factor;
            var next = search.Judge(fps);
            if (search.Holds(fps) && before >= bestFactor) { bestFactor = before; bestFps = fps; }
            t = 0f; frames = 0; measured = 0f;
            DebugMenu.Send(WorldLoad.Name, new Vec2(next, 0f));
            Geometry();   // after the measurement: its cost lands in the next interval's warm-up, which is not judged
            Debug.Log($"load test: {fps:0} fps at x{before.ToString("0.##", CultureInfo.InvariantCulture)}, now x{next.ToString("0.##", CultureInfo.InvariantCulture)}");
            if (!search.Settled) return;
            Counts(out var ships, out var ore);
            result = $"SETTLED X{search.Factor.ToString("0.#", CultureInfo.InvariantCulture)} AT {bestFps:0} FPS";
            Draw();
            Debug.Log($"load test: settled at x{search.Factor.ToString("0.##", CultureInfo.InvariantCulture)} ({bestFps:0} fps, {ships} ships, {ore} ore, {trisText} triangles, {drawsText} draws)");
        }

        void Draw()
        {
            Counts(out var ships, out var ore);
            var f = search.Factor.ToString("0.#", CultureInfo.InvariantCulture);
            line1.Text = $"LOAD TEST  X{f}  ({(search.Settled ? "SETTLED" : "SEARCHING")})";
            line2.Text = $"{liveFps:0} FPS  TRIS {trisText}  DRAWS {drawsText}";
            line3.Text = $"SHIPS {ships}  ORE {ore}  TARGET {tuning.TargetFps:0} FPS";
            line4.Text = result ?? $"NEXT JUDGEMENT IN {Mathf.Max(0f, tuning.IntervalSeconds - t):0} S  STEP X{search.Step.ToString("0.##", CultureInfo.InvariantCulture)}";
        }

        /// <summary>The ships (the player's, the pilots, the traffic in the system's space) and the ore pickups in the world now, as the Sim holds them.</summary>
        void Counts(out int ships, out int ore)
        {
            ships = ore = 0;
            var sim = driver ? driver.Sim : null;
            if (sim == null) return;
            var w = sim.World;
            for (int id = 1; id < w.NextId; id++)
            {
                if (!w.Alive(id) || !w.Bodies.Has(id)) continue;
                if (w.Ships.Has(id) || w.Npcs.Has(id)) ships++;
                else if (w.Pickups.Has(id) && w.Pickups.Get(id).Taken == 0) ore++;
            }
        }

        /// <summary>The triangles and draw calls of the world now: the profiler's counters where they have a value, else the visible renderers' meshes and materials (one draw per material of a renderer, so batching is not
        /// counted: an upper estimate, shown with "~"). Never 0: where nothing can be told it says N/A.</summary>
        void Geometry()
        {
            long tris = triangles.Valid ? triangles.LastValue : 0, draws = drawCalls.Valid ? drawCalls.LastValue : 0;
            var exactTris = tris > 0;
            var exactDraws = draws > 0;
            if (!exactTris || !exactDraws)
            {
                long t = 0, d = 0;
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.isVisible) continue;
                    var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                    if (!mesh) continue;
                    if (!meshTriangles.TryGetValue(mesh, out var n))
                    {
                        for (int i = 0; i < mesh.subMeshCount; i++) n += (int)(mesh.GetIndexCount(i) / 3);
                        meshTriangles[mesh] = n;
                    }
                    t += n;
                    r.GetSharedMaterials(materials);
                    d += Mathf.Min(Mathf.Max(1, materials.Count), Mathf.Max(1, mesh.subMeshCount));
                }
                if (!exactTris) tris = t;
                if (!exactDraws) draws = d;
            }
            trisText = Short(tris, exactTris);
            drawsText = Short(draws, exactDraws);
        }

        static string Short(long v, bool exact)
        {
            if (v <= 0) return "N/A";
            var s = v >= 1000000 ? (v / 1000000f).ToString("0.0", CultureInfo.InvariantCulture) + "M" : v >= 1000 ? (v / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "K" : v.ToString(CultureInfo.InvariantCulture);
            return exact ? s : "~" + s;
        }
    }
}
