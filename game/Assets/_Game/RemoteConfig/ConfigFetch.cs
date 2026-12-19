using System;
using UnityEngine;
using UnityEngine.Networking;

namespace GD.RemoteConfig
{
    /// <summary>One GET of the server's /config with a hard deadline: calls <c>done</c> once, in a frame (the game does not wait for it), with the answer's text when the status is 200, else null (no network, a refused connection, a
    /// status other than 200, or no answer by the deadline). The web layer's own timeout is not trusted, so a clock of ours aborts the request too (the account client does the same).
    /// It logs nothing and never throws into the game.</summary>
    sealed class ConfigFetch : MonoBehaviour
    {
        UnityWebRequest request;
        Action<string> done;
        double deadline;

        public static void Begin(string url, float seconds, Action<string> done)
        {
            var go = new GameObject("RemoteConfig");
            DontDestroyOnLoad(go);
            var self = go.AddComponent<ConfigFetch>();
            self.done = done;
            self.deadline = Time.realtimeSinceStartupAsDouble + seconds;
            try
            {
                self.request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerBuffer(), timeout = Mathf.Max(1, Mathf.CeilToInt(seconds)) };
                self.request.SendWebRequest();
            }
            catch (Exception) { self.Finish(null); }   // a platform that cannot even start a request: the bundled numbers
        }

        void Update()
        {
            if (request == null) return;
            var expired = !request.isDone && Time.realtimeSinceStartupAsDouble >= deadline;
            if (!request.isDone && !expired) return;
            string text = null;
            if (expired) request.Abort();
            else if (request.result == UnityWebRequest.Result.Success && request.responseCode == 200) text = request.downloadHandler.text;
            Finish(text);
        }

        void Finish(string text)
        {
            request?.Dispose();
            request = null;
            var callback = done;
            done = null;
            Destroy(gameObject);
            callback?.Invoke(text);
        }

        void OnDestroy()
        {
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            var callback = done;   // destroyed before an answer (the player quit): the caller is told there is none
            done = null;
            callback?.Invoke(null);
        }
    }
}
