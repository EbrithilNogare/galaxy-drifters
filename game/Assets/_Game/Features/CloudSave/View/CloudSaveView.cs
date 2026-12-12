using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace GD.Features.CloudSave.View
{
    /// <summary>CloudSave's View (docs/architecture.md → Save, Server → Guest save): copies the device save (<see cref="DeviceSave"/>) to the server's guest save and, at start, takes the server's copy when it is the newer.
    /// All rules are in the Sim half (<see cref="SyncDecision"/>, <see cref="UploadPlan"/>, <see cref="SaveWire"/>); this class moves bytes with one UnityWebRequest at a time, polled in Update (no coroutine).
    /// At start it asks the server (GET) while the game holds its device writes; the answer decides: take the server copy (the game starts again from it, once), upload, or nothing. Later it uploads by the schedule:
    /// after a change, every few minutes, and at once when the page or app is left. The device key goes only in the Authorization header, never in a log. Failures are quiet: one warning a reason a session.
    /// What was last the same on both sides (the device's written time, the server's updated time, the clock difference) is kept in PlayerPrefs; none of it is secret.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class CloudSaveView : MonoBehaviour
    {
        const string SyncDeviceKey = "gd.cloud.device", SyncServerKey = "gd.cloud.server", SkewKey = "gd.cloud.skew";

        static bool tookServerCopy; // a static survives the scene reload: the server's copy is taken once per game start, whatever happens, so it can never loop

        CloudTuning tuning;
        string key;
        string url;
        UnityWebRequest request;
        bool starting, holding;
        string putText;
        long putDeviceMs;
        SaveRules rules;
        long lastUploadMs, lastChangeMs, blockedUntilMs;
        long deadlineMs;
        bool changed, leaving, uploadsAllowed;
        readonly HashSet<string> warned = new HashSet<string>();

        public static CloudSaveView Start(ViewContext view)
        {
            if (!DeviceSave.Enabled) return null; // the Editor and its tests: no device save, no network
            var key = SessionStore.GetOrCreateDeviceKey();
            if (key == null) return null;
            var self = new GameObject("CloudSave").AddComponent<CloudSaveView>();
            self.tuning = CloudTuning.Of(view.Data);
            self.key = key;
            self.url = self.tuning.Url + "/save";
            self.rules = GameSave.Rules(view.Data);
            self.lastUploadMs = Steady();
            DeviceSave.Changed += self.OnChanged;
            self.Ask();
            return self;
        }

        static long Steady() => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);
        static long WallMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // ---- Start: ask the server what it has

        void Ask()
        {
            DeviceSave.Hold();
            holding = true;
            starting = true;
            request = Make(UnityWebRequest.Get(url));
            deadlineMs = UploadPlan.DeadlineMs(Steady(), tuning);
            request.SendWebRequest();
        }

        UnityWebRequest Make(UnityWebRequest r)
        {
            r.timeout = tuning.TimeoutSeconds;
            r.SetRequestHeader("Authorization", "Bearer " + key);
            r.SetRequestHeader("X-Session-Id", LogService.SessionId);
            return r;
        }

        void StartAnswered(long status, byte[] bytes, long? updated, string retryAfter)
        {
            StopHolding();
            starting = false;
            string text = null;
            var readable = status == 200 && SaveWire.TryDecode(bytes, rules, out text);
            var answer = StartPlan.Decide(status, updated, readable, DeviceSave.WrittenMs, Stored(SyncDeviceKey), Stored(SyncServerKey), Stored(SkewKey), tookServerCopy);
            uploadsAllowed = answer.UploadsAllowed;
            switch (answer.Note)
            {
                case StartNote.GetFailed:
                    var result = UploadPlan.Classify(status);
                    blockedUntilMs = UploadPlan.BlockedUntil(result, Steady(), UploadPlan.ParseRetryAfter(retryAfter), tuning);
                    Failed(result, status, "get"); // the device keeps playing; nothing is uploaded this session
                    break;
                case StartNote.AnswerUnreadable: Warn("cloud save answer unreadable, nothing is uploaded this session", "get-answer"); break;
                case StartNote.ServerCopyRefused: Warn("cloud save: the server copy is not a save this game reads, it is kept and nothing is uploaded this session", "bad-copy"); break;
                case StartNote.AlreadyTaken: Warn("cloud save: the server copy was already taken this start, nothing is uploaded this session", "take-twice"); break;
            }
            if (answer.Action == SyncAction.TakeServer)
            {
                tookServerCopy = true;
                Remember(updated.Value, updated.Value);
                Debug.Log("cloud save loaded");
                DeviceSave.KeepBackup(DeviceSave.Text); // nothing the player made is destroyed: the replaced save stays under the backup key
                DeviceSave.Replace(text, updated.Value); // the scene starts again and GameRoot reads it
            }
            else if (answer.Action == SyncAction.Upload)
            {
                changed = true;
                lastChangeMs = Steady();
                Put(); // at start: at once
            }
        }

        static long Stored(string name) => PlayerPrefs.GetString(name, "0").AsLong();

        // ---- Later: upload by the schedule

        void OnChanged()
        {
            changed = true;
            lastChangeMs = Steady();
            if (leaving) TryPut(true); // the device save written because the page is being left: send it now
        }

        void Update()
        {
            if (request != null)
            {
                var expired = !request.isDone && Steady() >= deadlineMs; // the web layer's own timeout is not trusted: the hold and the in-flight flag never outlive the deadline
                if (request.isDone || expired) Complete(expired);
                return;
            }
            TryPut(false);
        }

        void OnApplicationFocus(bool focused) { leaving = !focused; if (!focused) TryPut(true); }

        void OnApplicationPause(bool paused) { leaving = paused; if (paused) TryPut(true); }

        void TryPut(bool hidden)
        {
            if (!uploadsAllowed || !UploadPlan.ShouldUpload(Steady(), lastUploadMs, changed, lastChangeMs, request != null, blockedUntilMs, hidden, tuning)) return;
            Put();
        }

        void Put()
        {
            var text = DeviceSave.Text;
            var written = DeviceSave.WrittenMs;
            if (text == null || written == null) { changed = false; return; }
            var bytes = SaveWire.Encode(text);
            lastUploadMs = Steady(); // an attempt counts, a refusal below too
            if (bytes == null)
            {
                changed = false;
                if (warned.Add("too-big")) Debug.LogError("cloud save not sent: the save is over the size limit");
                return;
            }
            putText = text; putDeviceMs = written.Value;
            var r = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT)
            {
                uploadHandler = new UploadHandlerRaw(bytes) { contentType = "application/octet-stream" },
                downloadHandler = new DownloadHandlerBuffer(),
            };
            Make(r).SetRequestHeader("X-Save-Version", SaveWire.VersionOf(putText).ToString(CultureInfo.InvariantCulture));
            request = r;
            deadlineMs = UploadPlan.DeadlineMs(Steady(), tuning);
            r.SendWebRequest();
        }

        /// <summary>The request is done or past its deadline (then it is aborted and counts as no answer): hands its numbers to the start or upload step.</summary>
        void Complete(bool expired)
        {
            var r = request;
            request = null;
            long status = 0;
            byte[] bytes = null;
            string body = null, retryAfter = null;
            long? updated = null;
            if (expired) r.Abort();
            else
            {
                status = r.responseCode;
                bytes = r.downloadHandler?.data;
                body = r.downloadHandler?.text;
                retryAfter = r.GetResponseHeader("Retry-After");
                updated = SaveWire.ParseLong(r.GetResponseHeader("X-Updated"));
            }
            r.Dispose();
            if (starting) StartAnswered(status, bytes, updated, retryAfter);
            else PutAnswered(status, body, retryAfter);
        }

        void PutAnswered(long status, string body, string retryAfter)
        {
            var now = Steady();
            var result = UploadPlan.Classify(status);
            if (result != UploadResult.Stored)
            {
                blockedUntilMs = UploadPlan.BlockedUntil(result, now, UploadPlan.ParseRetryAfter(retryAfter), tuning);
                Failed(result, status, "put");
                return;
            }
            blockedUntilMs = 0;
            var updated = SaveWire.ParseUpdated(body) ?? WallMs();
            PlayerPrefs.SetString(SkewKey, (updated - WallMs()).ToString(CultureInfo.InvariantCulture)); // the server's clock minus the device's, to the accuracy of one round trip
            Remember(putDeviceMs, updated);
            changed = DeviceSave.WrittenMs != putDeviceMs; // the game may have written again while this went up
            Debug.Log("cloud save uploaded");
        }

        void Failed(UploadResult result, long status, string what)
        {
            if (result == UploadResult.TooBig) { if (warned.Add("413")) Debug.LogError(UploadPlan.Warning(result, status)); return; }
            Warn(UploadPlan.Warning(result, status), what + result);
        }

        void Warn(string message, string reason)
        {
            if (warned.Add(reason)) Debug.LogWarning(message); // one line per reason a session; never the key, never the save
        }

        static void Remember(long deviceMs, long serverUpdated)
        {
            PlayerPrefs.SetString(SyncDeviceKey, deviceMs.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(SyncServerKey, serverUpdated.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        void StopHolding()
        {
            if (!holding) return;
            holding = false;
            DeviceSave.Release();
        }

        void OnDestroy()
        {
            DeviceSave.Changed -= OnChanged;
            StopHolding();
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
        }
    }

    static class SyncText
    {
        /// <summary>A stored whole number (a time in ms), 0 when it is missing or broken.</summary>
        public static long AsLong(this string text) => long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : 0; // the clock difference may be negative
    }
}
