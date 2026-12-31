using System;
using System.Collections.Generic;
using System.Text;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;
using UnityEngine.Networking;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GD.Features.CloudSave.View.Tests")]

namespace GD.Features.CloudSave.View
{
    /// <summary>An answer of the account's server: the status (0: none came, or past the deadline), the body text and Retry-After.</summary>
    readonly struct AccountAnswer
    {
        public readonly long Status;
        public readonly string Body, RetryAfter;

        public AccountAnswer(long status, string body, string retryAfter) { Status = status; Body = body; RetryAfter = retryAfter; }
    }

    /// <summary>Sends the account's requests (/auth/…, /account), one at a time in the order asked (a sign-out's logout waits behind a running request instead of being skipped), polled in Update like the cloud save's. It lives across scene reloads (a sign-in may make the game start again from the
    /// server copy while a request is still out), so the answer always reaches <see cref="Account"/>. JSON bodies in UTF-8; the token only in the Authorization header. It logs nothing itself.</summary>
    sealed class AccountClient : MonoBehaviour
    {
        static AccountClient instance;

        UnityWebRequest request;
        Action<AccountAnswer> done;
        long deadlineMs;
        CloudTuning tuning;

        readonly Queue<(string method, string path, string json, string token, Action<AccountAnswer> answered)> waiting = new();

        public bool Busy => request != null || waiting.Count > 0;

        /// <summary>The game is closing: nothing is sent any more, as no answer can come and an object made now would outlive the scene (Unity logs it as not cleaned up).</summary>
        internal static bool Quitting { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void WatchTheEnd()
        {
            Quitting = false;   // the Editor keeps statics from one play to the next
            Application.quitting -= Quit;
            Application.quitting += Quit;
        }

        static void Quit() => Quitting = true;

        public static AccountClient Get(CloudTuning tuning)
        {
            if (!instance)
            {
                var go = new GameObject("Account");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AccountClient>();
            }
            instance.tuning = tuning;
            return instance;
        }

        /// <summary>Sends <paramref name="method"/> to <paramref name="path"/> (with the JSON body, and the token when given), after the requests asked before it.</summary>
        public void Send(string method, string path, string json, string token, Action<AccountAnswer> answered)
        {
            waiting.Enqueue((method, path, json, token, answered));
            if (request == null) Next();
        }

        void Next()
        {
            if (waiting.Count == 0) return;
            var (method, path, json, token, answered) = waiting.Dequeue();
            var r = new UnityWebRequest(tuning.Url + path, method) { downloadHandler = new DownloadHandlerBuffer() };
            if (json != null) r.uploadHandler = new UploadHandlerRaw(new UTF8Encoding(false).GetBytes(json)) { contentType = "application/json" };
            r.timeout = tuning.TimeoutSeconds;
            if (token != null) r.SetRequestHeader("Authorization", "Bearer " + token);
            r.SetRequestHeader("X-Session-Id", LogService.SessionId);
            request = r;
            done = answered;
            deadlineMs = UploadPlan.DeadlineMs(Steady(), tuning);   // the web layer's own timeout is not trusted
            r.SendWebRequest();
        }

        static long Steady() => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);

        void Update()
        {
            if (request == null) return;
            var expired = !request.isDone && Steady() >= deadlineMs;
            if (!request.isDone && !expired) return;
            var r = request;
            var answered = done;
            request = null; done = null;
            var answer = new AccountAnswer(0, null, null);
            if (expired) r.Abort();
            else answer = new AccountAnswer(r.responseCode, r.downloadHandler?.text, r.GetResponseHeader("Retry-After"));
            r.Dispose();
            answered?.Invoke(answer);
            if (request == null) Next();
        }

        void OnDestroy()
        {
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            waiting.Clear();
            if (instance == this) instance = null;
        }
    }
}
