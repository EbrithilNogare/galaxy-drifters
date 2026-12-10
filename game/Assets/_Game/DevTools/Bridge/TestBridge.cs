using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Scripting;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.DevTools.Bridge
{
    /// <summary>The TestBridge (docs/testing.md): window.gd in dev web builds, so tools drive and read the game.
    /// Built today: ready, state(), command(json), step(ticks), frames(n), log(). Compiles only with GD_DEV (dev builds) and in the
    /// editor (where it only keeps the log); nothing refers to it, it starts itself. The JavaScript side is TestBridge.jslib:
    /// it calls the methods below by SendMessage, and each answers with one JSON text through GDBridge_Return.</summary>
    public sealed class TestBridge : MonoBehaviour
    {
        const int LogLines = 300;

        readonly Queue<string> log = new Queue<string>();
        TickDriver driver;
        bool ready;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void GDBridge_Start(string target);
        [DllImport("__Internal")] static extern void GDBridge_Return(string json);
        [DllImport("__Internal")] static extern void GDBridge_Ready();
        [DllImport("__Internal")] static extern void GDBridge_Frame();
#else
        static void GDBridge_Start(string target) { }
        static void GDBridge_Return(string json) { }
        static void GDBridge_Ready() { }
        static void GDBridge_Frame() { }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<TestBridge>()) return;
            var go = new GameObject("TestBridge");
            DontDestroyOnLoad(go);
            go.AddComponent<TestBridge>();
        }

        void Awake()
        {
            Application.logMessageReceived += Keep;
            GDBridge_Start(gameObject.name);
        }

        void OnDestroy() => Application.logMessageReceived -= Keep;

        void Keep(string message, string stack, LogType type)
        {
            log.Enqueue(type == LogType.Log ? message : $"{type}: {message}");
            while (log.Count > LogLines) log.Dequeue();
        }

        void LateUpdate()
        {
            if (!driver) driver = FindAnyObjectByType<TickDriver>();
            if (!ready && driver && driver.Sim != null) { ready = true; GDBridge_Ready(); }
            GDBridge_Frame();
        }

        // Called from JavaScript by SendMessage (so the linker must keep them). Each answers once, with JSON.
        [Preserve] public void OnState(string _) => Answer(() => StateJson());

        [Preserve] public void OnCommand(string json) => Answer(() =>
        {
            var c = JsonUtility.FromJson<CommandJson>(json);
            if (string.IsNullOrEmpty(c.type)) throw new ArgumentException("a command needs a type");
            var point = c.point != null && c.point.Length == 2 ? new Vec2(c.point[0], c.point[1]) : default;
            driver.Sim.Send(new Command(c.type, c.entity, point));
            return $"{{\"queued\":{Str(c.type)},\"tick\":{driver.Sim.Tick}}}";
        });

        /// <summary>Stops the clock for good (time then moves only by step) and runs the ticks; answers the state.</summary>
        [Preserve] public void OnStep(string ticks) => Answer(() =>
        {
            driver.Freeze();
            driver.Step(Math.Max(0, int.Parse(string.IsNullOrEmpty(ticks) ? "1" : ticks, CultureInfo.InvariantCulture)));
            return StateJson();
        });

        [Preserve] public void OnLog(string _) => Answer(() =>
        {
            var sb = new StringBuilder("[");
            foreach (var line in log) sb.Append(sb.Length > 1 ? "," : "").Append(Str(line));
            return sb.Append(']').ToString();
        });

        void Answer(Func<string> make)
        {
            string json;
            try
            {
                if (!ready) throw new InvalidOperationException("the game is not ready yet (wait for gd.ready)");
                json = make();
            }
            catch (Exception e) { json = $"{{\"error\":{Str(e.Message)}}}"; }
            GDBridge_Return(json);
        }

        /// <summary>The Core state: tick, the Sim's hash, the clock, every entity and its body, the commands of the last tick.</summary>
        string StateJson()
        {
            var sim = driver.Sim;
            var sb = new StringBuilder();
            sb.Append("{\"tick\":").Append(sim.Tick).Append(",\"hash\":\"").Append(sim.Hash().ToString("x16")).Append('"')
              .Append(",\"frozen\":").Append(driver.Frozen ? "true" : "false").Append(",\"entities\":[");
            var first = true;
            for (var id = 1; id < sim.World.NextId; id++)
            {
                if (!sim.World.Alive(id)) continue;
                sb.Append(first ? "" : ",").Append("{\"id\":").Append(id);
                first = false;
                if (sim.World.Bodies.Has(id))
                {
                    ref var b = ref sim.World.Bodies.Get(id);
                    sb.Append(",\"pos\":").Append(Vec(b.Pos)).Append(",\"vel\":").Append(Vec(b.Vel));
                }
                sb.Append('}');
            }
            sb.Append("],\"commands\":["); // those the last tick ran
            first = true;
            foreach (var c in sim.Commands)
            {
                sb.Append(first ? "" : ",").Append("{\"type\":").Append(Str(c.Type)).Append(",\"entity\":").Append(c.Entity).Append(",\"point\":").Append(Vec(c.Point)).Append('}');
                first = false;
            }
            return sb.Append("]}").ToString();
        }

        static string Vec(Vec2 v) => $"[{Num(v.X)},{Num(v.Y)}]";
        static string Num(float f) => float.IsFinite(f) ? f.ToString("R", CultureInfo.InvariantCulture) : "null";

        static string Str(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (var ch in s)
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4")); else sb.Append(ch); break;
                }
            return sb.Append('"').ToString();
        }

        [Serializable]
        sealed class CommandJson
        {
            public string type;
            public int entity;
            public float[] point;
        }
    }
}
