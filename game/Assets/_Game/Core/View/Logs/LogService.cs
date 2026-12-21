using System;
using System.Text;
using GD.Core.Logs;
using UnityEngine;
using UnityEngine.Networking;

namespace GD.Core.View
{
    /// <summary>Sends the game's own log lines to New Relic, like the server does (docs/operations.md → Logs): no browser agent, no SDK.
    /// It starts itself before the first scene, listens to Application.logMessageReceived (Debug.Log → info, LogWarning → warn,
    /// LogError, Assert and exceptions → error with the stack frames) and posts batches to New Relic's browser logs endpoint with the
    /// browser key of the build (BuildInfo). The rules (levels per build, batching, the limit) live in GD.Core.Logs.LogOutbox.
    /// Without a key (the editor, local builds) nothing is sent: the Unity console is all there is.
    /// What is logged must be fit for the public: a log line leaves the device, so never log a token, a save or a password.
    /// This class never logs itself (a failed send is dropped silently): that would loop.</summary>
    public sealed class LogService : MonoBehaviour
    {
        const string Url = "https://bam.eu01.nr-data.net/browser/logs?browser_monitoring_key=";
        const int TimeoutSeconds = 10;

#if UNITY_WEBGL
        const LogPlatform Platform = LogPlatform.Web;
#else
        const LogPlatform Platform = LogPlatform.App;
#endif

        static string sessionId;

        /// <summary>One random id per game start (32 hex characters, not the sign-in token): the cloud save sends it as X-Session-Id so server lines carry it too.</summary>
        public static string SessionId => sessionId ??= Guid.NewGuid().ToString("N");

        LogOutbox outbox;
        string key;
        LogEnvironment environment;
        string device;
        UnityWebRequest sending; // one sender at a time, no coroutine: Update looks at it
        bool inside;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            sessionId = Guid.NewGuid().ToString("N"); // a new game start, also in the editor where the domain is not reloaded
            if (FindAnyObjectByType<LogService>()) return;
            var go = new GameObject("LogService");
            DontDestroyOnLoad(go);
            go.AddComponent<LogService>();
        }

        void Awake()
        {
            key = BuildInfo.NewRelicKey;
            if (string.IsNullOrEmpty(key)) { enabled = false; return; } // no key: the Unity console only
            environment = IsDev() ? LogEnvironment.Dev : LogEnvironment.Prod;
            device = SystemInfo.deviceType == DeviceType.Desktop ? "desktop" : SystemInfo.deviceType == DeviceType.Handheld ? "handheld" : "other";
            outbox = new LogOutbox(new LogCommon(Platform, environment, BuildInfo.Version, BuildInfo.Commit, SessionId));
            Application.logMessageReceived += OnLog;
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        /// <summary>dev = the editor, a development build, or a page on this computer; every other build is prod.</summary>
        static bool IsDev()
        {
            if (Application.isEditor || Debug.isDebugBuild) return true;
            return Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var page) && (page.Host == "localhost" || page.Host == "127.0.0.1" || page.Host == "[::1]");
        }

        static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        void OnLog(string condition, string stack, LogType type)
        {
            if (inside) return;
            inside = true;
            try
            {
                var level = type == LogType.Log ? LogLevel.Info : type == LogType.Warning ? LogLevel.Warn : LogLevel.Error;
                if (!LogOutbox.Sends(environment, level)) return;
                var message = type == LogType.Exception ? LogText.ExceptionName(condition) : condition; // an exception's message could hold a value: only its type goes out
                var now = Now();
                int? fps = Time.unscaledDeltaTime > 0f ? Mathf.RoundToInt(1f / Time.unscaledDeltaTime) : (int?)null;
                outbox.Add(new LogLine(level, message, now, fps: fps, device: device, stack: stack), now);
            }
            finally { inside = false; }
        }

        void Update()
        {
            if (sending != null)
            {
                if (!sending.isDone) return;
                sending.Dispose(); // the answer is ignored: one try, never repeated
                sending = null;
            }
            if (outbox != null && outbox.HasPending && outbox.ShouldFlush(Now())) Flush();
        }

        void Flush()
        {
            if (sending != null || outbox == null) return;
            var body = outbox.Take(Now());
            if (body == null) return;
            // content-type text/plain and no other header: a CORS "simple request", so the browser sends no preflight.
            var request = new UnityWebRequest(Url + key, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "text/plain" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            request.SendWebRequest();
            sending = request;
        }

        void OnApplicationPause(bool paused) { if (paused) Flush(); }

        void OnApplicationFocus(bool focused) { if (!focused) Flush(); }

        void OnApplicationQuit() => Flush();
    }
}
