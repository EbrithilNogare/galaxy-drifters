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
    /// <summary>CloudSave's View (docs/architecture.md → Save, Server): copies the device save (<see cref="DeviceSave"/>) to the server and, at start, takes the server's copy when it is the newer.
    /// Signed out it is the guest save (the device key); signed in (<see cref="SessionStore.Token"/>) the account save. Both have revisions (CloudSaveView.Account.cs). Only one browser tab syncs (<see cref="TabLock"/>). The Account screen is <see cref="AccountScreen"/>.
    /// All rules are in the Sim half (<see cref="SyncDecision"/>, <see cref="StartPlan"/>, <see cref="AccountSavePlan"/>, <see cref="UploadPlan"/>, <see cref="SaveWire"/>); this class moves bytes with one UnityWebRequest at a time, polled in Update.
    /// At start it asks the server (GET) while the game holds its device writes; the answer decides: take the server copy (the game starts again from it, once), upload, or nothing. Later it uploads by the schedule:
    /// after a change, every few minutes, and at once when the page or app is left. A sign-in or sign-out starts it again with the other copy (<see cref="Switch"/>), after the device save is the right one (<see cref="LocalGameStore"/>). The key or token goes only in the Authorization header,
    /// never in a log. Failures are quiet: one warning a reason a session. What was last the same on both sides is <see cref="CloudMemory"/>.</summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class CloudSaveView : MonoBehaviour
    {
        enum Step { None, Start, Put, ConflictGet }

        static bool tookServerCopy; // a static survives the scene reload: the server's copy is taken once per game start (or sign-in), so it can never loop

        /// <summary>The live one, or null (the Editor, no device key): the account starts it again after a sign-in or sign-out.</summary>
        public static CloudSaveView Current { get; private set; }

        CloudTuning tuning;
        string deviceKey;
        string url;
        string auth;          // what this round sends: the device key (guest) or the token (account)
        bool account;
        long owner;           // whose copy: 0 the guest save, else the account's user id (CloudMemory keeps a last sync for each)
        UnityWebRequest request;
        Step step;
        bool holding;
        long putDeviceMs;
        SaveRules rules;
        long lastUploadMs, lastChangeMs, blockedUntilMs;
        long deadlineMs;
        bool changed, leaving, uploadsAllowed, startDecided;
        int startTries;
        readonly HashSet<string> warned = new HashSet<string>();

        public static CloudSaveView Start(ViewContext view)
        {
            var tuning = CloudTuning.Of(view.Data);
            Account.Register(view, tuning); // always: without a device save (the Editor) the screen still shows and signs in
            if (!DeviceSave.Enabled) return null; // the Editor and its tests: no device save, no network
            var key = SessionStore.GetOrCreateDeviceKey();
            if (key == null) return null;
            var self = new GameObject("CloudSave").AddComponent<CloudSaveView>();
            self.tuning = tuning;
            self.deviceKey = key;
            self.url = tuning.Url + "/save";
            self.rules = GameSave.Rules(view.Data);
            self.lastUploadMs = UploadPlan.NoUpload;
            DeviceSave.Changed += self.OnChanged;
            Current = self;
            self.Ask();
            Account.AskRole();
            return self;
        }

        static long Steady() => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);
        static long WallMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // ---- Start: ask the server what it has

        void Ask()
        {
            var token = SessionStore.Token;
            if (LocalGameStore.Settle(SessionStore.UserId, rules)) { tookServerCopy = false; return; }   // the scene starts again from another game: the new view asks
            if (!holding) { DeviceSave.Hold(); holding = true; }
            var tab = TabLock.State;
            if (tab == TabState.Asking) return;   // Update asks again
            if (tab == TabState.Theirs) { StopHolding(); startDecided = true; return; }   // another tab keeps the cloud copy: this one plays and sends nothing
            account = token != null;
            owner = account ? SessionStore.UserId : 0;
            auth = account ? token : deviceKey;
            startTries++;
            Send(Step.Start, UnityWebRequest.Get(url));
        }

        void Send(Step what, UnityWebRequest r)
        {
            r.timeout = tuning.TimeoutSeconds;
            r.SetRequestHeader("Authorization", "Bearer " + auth);
            r.SetRequestHeader("X-Session-Id", LogService.SessionId);
            step = what;
            request = r;
            deadlineMs = UploadPlan.DeadlineMs(Steady(), tuning);
            r.SendWebRequest();
        }

        void StartAnswered(long status, byte[] bytes, long? updated, long? revision, string retryAfter)
        {
            StopHolding();
            if (account && AccountSavePlan.SignedOut(status)) { TokenDied(); return; }
            string text = null;
            var readable = status == 200 && SaveWire.TryDecode(bytes, rules, out text);
            StartAnswer answer;
            var last = CloudMemory.LastSync(owner);
            if (account)
            {
                var start = AccountSavePlan.Start(status, updated, revision, readable, DeviceSave.WrittenMs, last.device, last.server, CloudMemory.SkewMs, tookServerCopy);
                answer = start.Answer;
                baseRevision = start.BaseRevision;
            }
            else
            {
                answer = StartPlan.Decide(status, updated, readable, DeviceSave.WrittenMs, last.device, last.server, CloudMemory.SkewMs, tookServerCopy);
                baseRevision = StartPlan.GuestBase(status, revision, updated);
            }
            answer = StartPlan.Late(answer, status, startTries > 1);
            uploadsAllowed = answer.UploadsAllowed;
            startDecided = answer.Note != StartNote.GetFailed; // a failed GET is asked again later; every other answer is final
            switch (answer.Note)
            {
                case StartNote.GetFailed:
                    var result = UploadPlan.Classify(status);
                    blockedUntilMs = UploadPlan.BlockedUntil(result, Steady(), UploadPlan.ParseRetryAfter(retryAfter), tuning);
                    Failed(result, status, "get"); // the device keeps playing; nothing is uploaded this session
                    break;
                case StartNote.AnswerUnreadable: Warn("cloud save answer unreadable, nothing is uploaded this session", "get-answer"); break;
                case StartNote.ServerCopyRefused: Warn("cloud save: the server copy is not a save this game reads, it is kept and nothing is uploaded this session", "bad-copy"); break;
                case StartNote.LateServerCopy: Warn("cloud save: the server has a copy and the start was late, the game keeps running and nothing is uploaded this session", "late-copy"); break;
                case StartNote.AlreadyTaken: Warn("cloud save: the server copy was already taken this start, nothing is uploaded this session", "take-twice"); break;
            }
            if (answer.Action == SyncAction.TakeServer) TakeServer(text, updated.Value);
            else if (answer.Action == SyncAction.Upload)
            {
                if (StartPlan.ServerCopyLost(answer.Action, readable, updated, last.server)) { DeviceSave.Backup(text); Debug.Log("cloud save: the older server copy is kept as the backup"); }
                changed = true;
                lastChangeMs = Steady();
                Put(); // at start: at once
            }
        }

        /// <summary>The server copy wins: the device text goes under the backup key (nothing the player made is destroyed) and the game starts again from the server's.</summary>
        void TakeServer(string text, long updated)
        {
            tookServerCopy = true;
            if (account) LocalGameStore.Taken();
            CloudMemory.CopyTaken();   // first: the pairs of every other copy now describe a save this device no longer holds
            CloudMemory.Remember(owner, updated, updated);
            Debug.Log("cloud save loaded");
            DeviceSave.KeepBackup(DeviceSave.Text);
            DeviceSave.Replace(text, updated); // the scene starts again and GameRoot reads it
        }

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
            if (DeviceSave.Reloading) return;   // this scene is over: the next one goes on
            if (switching && uploaded == null) { SwitchNow(); return; }
            if (!startDecided && UploadPlan.ShouldRetryStart(Steady(), startDecided, startTries, false, blockedUntilMs)) { Ask(); return; }
            TryPut(false);
        }

        void OnApplicationFocus(bool focused) { leaving = !focused; if (!focused) TryPut(true); }

        void OnApplicationPause(bool paused) { leaving = paused; if (paused) TryPut(true); }

        void TryPut(bool hidden)
        {
            if (!uploadsAllowed || switching || !UploadPlan.ShouldUpload(Steady(), lastUploadMs, changed, lastChangeMs, request != null, blockedUntilMs, hidden, tuning)) return;
            Put();
        }

        /// <summary>Sends the device save; false when nothing went (no save, too big, or the sign-in ended by its date: then this device's own game comes back, unless a sign-out is uploading).</summary>
        bool Put()
        {
            if (TokenEnded()) return false;
            var text = DeviceSave.Text;
            var written = DeviceSave.WrittenMs;
            if (text == null || written == null) { changed = false; return false; }
            var bytes = SaveWire.Encode(text);
            lastUploadMs = Steady(); // an attempt counts, a refusal below too
            if (bytes == null)
            {
                changed = false;
                if (warned.Add("too-big")) Debug.LogError("cloud save not sent: the save is over the size limit");
                return false;
            }
            putDeviceMs = written.Value;
            var r = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT)
            {
                uploadHandler = new UploadHandlerRaw(bytes) { contentType = "application/octet-stream" },
                downloadHandler = new DownloadHandlerBuffer(),
            };
            r.SetRequestHeader("X-Save-Version", SaveWire.VersionOf(text).ToString(CultureInfo.InvariantCulture));
            r.SetRequestHeader("X-Base-Revision", baseRevision.ToString(CultureInfo.InvariantCulture));
            Send(Step.Put, r);
            return true;
        }

        /// <summary>The request is done or past its deadline (then it is aborted and counts as no answer): hands its numbers to the step that sent it.</summary>
        void Complete(bool expired)
        {
            var r = request;
            var what = step;
            request = null;
            step = Step.None;
            long status = 0;
            byte[] bytes = null;
            string body = null, retryAfter = null;
            long? updated = null, revision = null;
            if (expired) r.Abort();
            else
            {
                status = r.responseCode;
                bytes = r.downloadHandler?.data;
                body = r.downloadHandler?.text;
                retryAfter = r.GetResponseHeader("Retry-After");
                updated = SaveWire.ParseLong(r.GetResponseHeader("X-Updated"));
                revision = SaveWire.ParseLong(r.GetResponseHeader("X-Revision"));
            }
            r.Dispose();
            if (account && (status == 200 || status == 201 || status == 404 || status == 409)) Account.TokenWorked(); // these answers come after the server's token check
            if (Settling) { Settle(what, status, body); return; }   // a sign-in or sign-out was waiting for this answer
            if (what == Step.Start) StartAnswered(status, bytes, updated, revision, retryAfter);
            else if (what == Step.ConflictGet) ConflictAnswered(status, bytes, updated, revision, retryAfter);
            else PutAnswered(status, body, retryAfter);
        }

        /// <summary>A PUT was stored at <paramref name="updated"/> (server time).</summary>
        void Stored(long updated)
        {
            blockedUntilMs = 0;
            CloudMemory.LearnSkew(updated);
            CloudMemory.Remember(owner, putDeviceMs, updated);
            if (account) LocalGameStore.Stored();
            changed = DeviceSave.WrittenMs != putDeviceMs; // the game may have written again while this went up
            Debug.Log("cloud save uploaded");
        }

        void PutFailed(UploadResult result, long status, string retryAfter)
        {
            blockedUntilMs = UploadPlan.BlockedUntil(result, Steady(), UploadPlan.ParseRetryAfter(retryAfter), tuning);
            Failed(result, status, "put");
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

        void StopHolding()
        {
            if (!holding) return;
            holding = false;
            DeviceSave.Release();
        }

        void OnDestroy()   // the scene ends (a server copy taken, the game closed): nothing can wait for the answer any more
        {
            if (Current == this) Current = null;
            DeviceSave.Changed -= OnChanged;
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            StopHolding();
            var waiting = uploaded;   // a sign-out waiting for its last upload goes on without it
            uploaded = null;
            waiting?.Invoke();
        }
    }
}
