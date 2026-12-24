using System;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace GD.Features.CloudSave.View
{
    /// <summary>The revisions and the account's half of <see cref="CloudSaveView"/> (<see cref="AccountSavePlan"/>): each PUT, guest or account, names the revision last seen; a 409 brings the server copy
    /// and the newest wins silently, with one PUT again. A 401 of an account, or the sign-in's end by its date, drops the token and gives this device its own game back. A sign-in or sign-out waits for the request in flight (a PUT is never
    /// cancelled) and then starts again with the other copy; a sign-out first sends the account what this device has, once (<see cref="UploadThen"/>).</summary>
    public sealed partial class CloudSaveView
    {
        long baseRevision;   // the revision of the server copy this device saw last (X-Base-Revision); 0: none
        bool retried;        // this PUT is the one sent again after a conflict
        bool switching;      // a sign-in or sign-out is waiting for the answer in flight
        Action uploaded;     // a sign-out waiting for its last upload; called once when it is over
        bool lastPutSent;

        bool Settling => switching || uploaded != null;

        /// <summary>A sign-in or sign-out has happened and its game is not in place yet.</summary>
        public bool Switching => switching;

        /// <summary>A sign-in or sign-out happened: once the request in flight has answered (or passed its deadline), the start runs again with the copy that now applies (account or guest).
        /// Always from Update, which runs after the game's own scripts: never in the frame in which a jump has already put its save in place.</summary>
        public void Switch() => switching = true;

        /// <summary>Before a sign-out: when the device save changed since the last upload of the account copy, it is uploaded once (after the request in flight, each with its deadline),
        /// then <paramref name="done"/> runs, whatever the answer. Signed out already, or nothing new: at once.</summary>
        public void UploadThen(Action done)
        {
            if (!account || uploaded != null) { done(); return; }
            uploaded = done;
            lastPutSent = false;
            if (request == null) LastUpload();
        }

        void LastUpload()
        {
            if (!lastPutSent && uploadsAllowed && changed && SessionStore.Token != null)
            {
                lastPutSent = true;
                if (Put()) return;   // its answer comes back through Settle
            }
            var done = uploaded;
            uploaded = null;
            done();
        }

        void SwitchNow()
        {
            switching = false;
            StopHolding();
            uploadsAllowed = false; changed = false; retried = false; blockedUntilMs = 0; baseRevision = 0; startDecided = false; startTries = 0;
            tookServerCopy = false; // another copy: it may be taken once again
            warned.Clear();
            Ask();
        }

        /// <summary>An answer that came while a sign-in or sign-out was waiting: a stored PUT is remembered, anything else is left (the next start looks again).</summary>
        void Settle(Step what, long status, string body)
        {
            if (what == Step.Start) StopHolding();
            if (what == Step.Put && UploadPlan.Classify(status) == UploadResult.Stored)
            {
                if (!account) Stored(SaveWire.ParseUpdated(body) ?? WallMs());
                else if (AccountWire.TryParseStored(body, out var updated, out var revision)) { baseRevision = revision; Stored(updated); }
            }
            if (uploaded != null) LastUpload();   // else Update switches
        }

        void PutAnswered(long status, string body, string retryAfter)
        {
            var wasRetry = retried;
            retried = false;
            switch (AccountSavePlan.AfterPut(status, wasRetry))
            {
                case PutStep.Stored:
                    if (AccountWire.TryParseStored(body, out var updated, out var revision)) baseRevision = revision;
                    else { updated = SaveWire.ParseUpdated(body) ?? WallMs(); Warn("cloud save answer unreadable: the next upload finds the revision again", "put-answer"); } // a wrong base costs one conflict, then it is known
                    Stored(updated);
                    break;
                case PutStep.FetchServer:
                    if (!TokenEnded()) Send(Step.ConflictGet, UnityWebRequest.Get(url)); // another device saved first: look at its copy
                    break;
                case PutStep.WaitForSlot:
                    blockedUntilMs = Steady() + tuning.UploadEverySeconds * 1000L;
                    Warn("cloud save: another device saved again, waiting for the next upload", "conflict-again");
                    break;
                case PutStep.SignedOut when account:
                    TokenDied();
                    break;
                default:
                    PutFailed(UploadPlan.Classify(status), status, retryAfter);
                    break;
            }
        }

        void ConflictAnswered(long status, byte[] bytes, long? updated, long? revision, string retryAfter)
        {
            string text = null;
            var readable = status == 200 && SaveWire.TryDecode(bytes, rules, out text);
            var next = AccountSavePlan.AfterConflictGet(status, updated, revision, readable, DeviceSave.WrittenMs, CloudMemory.SkewMs, tookServerCopy, readable && text == DeviceSave.Text);
            switch (next.Step)
            {
                case ConflictStep.TakeServer:
                    TakeServer(text, updated.Value);
                    break;
                case ConflictStep.PutAgain:
                    if (next.KeepServerCopy) DeviceSave.Backup(text);   // the other device's copy loses to this one: it stays on this device as the backup
                    baseRevision = next.BaseRevision;
                    retried = true;
                    Put(); // the device's copy is the newer: over the server's, once
                    break;
                case ConflictStep.Stop:
                    uploadsAllowed = false;
                    Warn("cloud save: the server copy cannot be taken, it is kept and nothing is uploaded this session", "conflict-stop");
                    break;
                case ConflictStep.AlreadyThere:   // the answer of an upload that was stored got lost
                    baseRevision = next.BaseRevision;
                    CloudMemory.Remember(owner, DeviceSave.WrittenMs ?? 0, updated.Value);   // not Stored: that time is not now, it says nothing about the clocks
                    if (account) LocalGameStore.Stored();
                    changed = false;
                    break;
                case ConflictStep.SignedOut when account:
                    TokenDied();
                    break;
                default:
                    var result = UploadPlan.Classify(status);
                    PutFailed(result == UploadResult.Stored ? UploadResult.Unreachable : result, status, retryAfter); // waits for the next slot (a 429 for its Retry-After)
                    break;
            }
        }

        /// <summary>The sign-in has ended by this device's clock (<see cref="SessionStore.Token"/> is the one source): the token is not sent again and this device's own game comes back.
        /// During a sign-out's last upload nothing more is needed: the sign-out goes on.</summary>
        bool TokenEnded()
        {
            if (!account || SessionStore.Token != null) return false;
            if (uploaded != null) return true;
            Debug.Log("signed out: the sign-in has expired");
            Account.DroppedHere();
            Switch();
            return true;
        }

        /// <summary>The server said signed out (401): the token is dead. It is dropped silently, the Account screen says so, and this device's own game comes back.</summary>
        void TokenDied()
        {
            Debug.Log("signed out by the server: 401");
            Account.DroppedHere();
            Switch();
        }
    }
}
