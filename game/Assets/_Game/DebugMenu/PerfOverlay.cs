using GD.UI;
using Unity.Profiling;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>The Debug section's FPS counter (bottom left, over everything): frames a second, a graph of the last <see cref="Frames"/> frame times (a line at 60 and at 30 fps),
    /// and what Unity's profiler counters say this frame where the player has them (draw calls, batches, triangles, game objects, GC allocated, memory; "n/a" where the build
    /// does not count it: web release players have fewer). It exists only while it is switched on: off, the object is destroyed and costs nothing. Text changes four times a second.</summary>
    public sealed class PerfOverlay : MonoBehaviour
    {
        public const int Frames = 120;
        const int GraphH = 40, CardW = 300;
        const float MaxMs = 50f;
        const float TextEvery = 0.25f;

        static PerfOverlay shown;

        readonly float[] ms = new float[Frames];
        int next;
        float textAt;
        UiRoot root;
        UiRects graph;
        UiText line1, line2, line3;
        ProfilerRecorder drawCalls, batches, triangles, objects, gcFrame, usedMemory, gcMemory;

        public static bool On => shown;

        /// <summary>Switches the overlay on or off; returns whether it is on now.</summary>
        public static bool Toggle()
        {
            if (shown) { if (Application.isPlaying) Destroy(shown.gameObject); else DestroyImmediate(shown.gameObject); shown = null; return false; }
            var go = new GameObject("Perf overlay");
            if (Application.isPlaying) DontDestroyOnLoad(go);   // it stays on in the model viewer too
            shown = go.AddComponent<PerfOverlay>();
            return true;
        }

        void OnEnable()
        {
            root = UiRoot.Create("Perf", 50, transform);
            var card = Kit.Card(root.Art, 8, 8, CardW, GraphH + 52, 4, FrameStyle.Glass, Corner.BottomLeft);
            card.raycastTarget = true;   // dragged anywhere on it; a press on it is no flight order
            var cross = root.Big ? 40 : 16;
            UiMove.On(card.rectTransform, card.gameObject, GraphH + 52, CardW);
            graph = Kit.Rect("Graph", card.transform, 8, 8, Frames, GraphH).gameObject.AddComponent<UiRects>();
            graph.raycastTarget = false;
            line1 = Kit.Text(card.transform, "", 8, GraphH + 12, Palette.Text);
            line2 = Kit.Text(card.transform, "", 8, GraphH + 24, Palette.Dim);
            line3 = Kit.Text(card.transform, "", 8, GraphH + 36, Palette.Dim);
            Kit.Button(card.transform, CardW - 6 - cross, 6, cross, cross, null, () => Toggle(), 1, "Close", cross / 30f);
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            objects = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Game Object Count");
            gcFrame = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            usedMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        }

        void OnDisable()
        {
            drawCalls.Dispose(); batches.Dispose(); triangles.Dispose(); objects.Dispose(); gcFrame.Dispose(); usedMemory.Dispose(); gcMemory.Dispose();
            if (root) { if (Application.isPlaying) Destroy(root.gameObject); else DestroyImmediate(root.gameObject); }
        }

        void Update()
        {
            ms[next] = Time.unscaledDeltaTime * 1000f;
            next = (next + 1) % Frames;
            Graph();
            if (Time.unscaledTime < textAt) return;
            textAt = Time.unscaledTime + TextEvery;
            float sum = 0f, worst = 0f;
            foreach (var m in ms) { sum += m; if (m > worst) worst = m; }
            var avg = sum / Frames;
            line1.Text = $"{(avg > 0f ? 1000f / avg : 0f):0} FPS  {avg:0.0} MS  WORST {worst:0.0}";
            line2.Text = $"DRAWS {Count(drawCalls)}  BATCHES {Count(batches)}  TRIS {Count(triangles)}  OBJECTS {Count(objects)}";
            line3.Text = $"GC/FRAME {Bytes(gcFrame)}  GC {Bytes(gcMemory)}  USED {Bytes(usedMemory)}";
        }

        /// <summary>One bar per frame, oldest on the left: green under 60 fps, amber under 30, red slower; two faint lines at 16.7 and 33.3 ms.</summary>
        void Graph()
        {
            graph.Clear();
            Line(1000f / 60f); Line(1000f / 30f);
            for (int i = 0; i < Frames; i++)
            {
                var m = ms[(next + i) % Frames];
                var h = Mathf.Clamp(Mathf.RoundToInt(m / MaxMs * GraphH), 1, GraphH);
                var c = m <= 17.5f ? Palette.Good : m <= 34f ? Palette.Amber : Palette.Bad;
                graph.Add(i, GraphH - h, 1, h, c);
            }
        }

        void Line(float atMs)
        {
            var y = GraphH - Mathf.RoundToInt(atMs / MaxMs * GraphH);
            graph.Add(0, y, Frames, 1, new Color32(255, 255, 255, 40));
        }

        static string Count(ProfilerRecorder r) => r.Valid ? r.LastValue.ToString() : "N/A";

        static string Bytes(ProfilerRecorder r)
        {
            if (!r.Valid) return "N/A";
            var b = r.LastValue;
            return b >= 1 << 20 ? $"{b / (1024f * 1024f):0.0} MB" : b >= 1024 ? $"{b / 1024f:0.0} KB" : $"{b} B";
        }
    }
}
