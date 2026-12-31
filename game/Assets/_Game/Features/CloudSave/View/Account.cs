using GD.Core.Sim;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The pages of the Account screen.</summary>
    public enum AccountPage { Home, SignIn, NewAccount, ChangePassword, Delete, Restore }

    /// <summary>The account (docs/architecture.md → Server → Accounts; docs/security.md → Accounts, Sessions): make one, sign in and out (here or everywhere), change the password, delete it. Optional: the game
    /// never suggests it, it lives only under the Account icon (docs/decisions.md 2026-12-07). The field checks and the wire are the Sim's (<see cref="AccountRules"/>, <see cref="AccountWire"/>); the token is kept by
    /// <see cref="SessionStore"/>; after every sign-in or sign-out the cloud save starts again with the copy that now applies (<see cref="CloudSaveView.Switch"/>),
    /// and a sign-out gives this device its own game back (<see cref="LocalGameStore"/>). One object for the whole run: the screen is made
    /// again on every resize and the game may start again from a server copy, but what the player is doing stays. Logs say what happened and the HTTP status, never the nickname, password, token or save.</summary>
    sealed class Account
    {
        public const string Screen = "Account";
        public const string SignedOutHere = "Signed out on this device.";
        const string Deleted = "Account deleted. This device is back to its own game.";
        const string Changed = "Password changed. Your other devices are signed out.";

        static Account instance;
        static string notice;   // said once on the home page (a signed-out token, a deleted account); survives the reload

        CloudTuning tuning;
        SaveRules rules;

        public AccountPage Page { get; private set; }
        /// <summary>The message under the fields: a local check's or the server's.</summary>
        public string Message { get; private set; }
        /// <summary>Goes up when the page changes (the screen is made again) and when the message changes (only its lines are).</summary>
        public int PageVersion { get; private set; }
        public int MessageVersion { get; private set; }
        /// <summary>The nickname typed in a form, kept when the screen is made again (never stored, never logged).</summary>
        public string TypedNickname { get; set; } = "";
        public static string Notice => notice;

        /// <summary>A request runs, a sign-out waits for its last upload, or the games are about to be swapped: the action buttons and fields are off.</summary>
        public bool Busy => leaving || (client && client.Busy) || (CloudSaveView.Current && CloudSaveView.Current.Switching);
        AccountClient client;
        bool leaving;

        /// <summary>Puts the Account screen on the HUD's Account button (CloudSave's; without the feature the button shows the HUD's placeholder text).</summary>
        public static void Register(ViewContext view, CloudTuning tuning)
        {
            instance ??= new Account();
            instance.tuning = tuning;
            instance.rules = GameSave.Rules(view.Data);
            var account = instance;
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<AccountScreen>().Init(account, view, big));
            view.Hud.Section(Screen, Screen);   // a section of the Settings screen (the gear), not a button of its own
            AdminMenu.Register(tuning);
        }

        /// <summary>Asks the server who is signed in (GET /auth/me), once a start of the game: an admin may have changed the nickname, and a sign-in kept by an older build has no role.
        /// No answer leaves what this device knew; a dead token goes as everywhere (401).</summary>
        public static void AskRole()
        {
            var token = SessionStore.Token;
            if (roleAsked || token == null) return;
            roleAsked = true;
            instance.Client.Send("GET", "/auth/me", null, token, a =>
            {
                if (SessionStore.Token != token) return;   // signed out, or somebody else, since
                if (AccountSavePlan.SignedOut(a.Status)) { Dropped(); return; }
                if (a.Status != 200 || !AccountWire.TryParseMe(a.Body, out var user, out var nickname, out var role) || user != SessionStore.UserId) return;
                TokenWorked();
                SessionStore.Update(nickname, role);
            });
        }

        static bool roleAsked;

        /// <summary>The server said signed out (401) to a request outside the cloud save: the token goes, and this device's own game comes back.</summary>
        public static void Dropped() { DroppedHere(); Restart(); }

        /// <summary>The server said this account is no admin (403): the admin's menus go, and the account's page shows the server's words.</summary>
        public static void RoleLost(string message)
        {
            SessionStore.Update(SessionStore.Nickname, AccountWire.Player);
            if (instance == null) return;
            instance.Show(AccountPage.Home);
            instance.Say(message);
        }

        /// <summary>The server said signed out (401): the token is forgotten silently and the home page says so. The caller starts the cloud save again.</summary>
        public static void DroppedHere()
        {
            Forget(SignedOutHere);
            instance?.Show(AccountPage.Home);
        }

        public void Show(AccountPage page)
        {
            if (page != AccountPage.Home) notice = null;
            Page = page;
            Message = null;
            PageVersion++;
        }

        void Say(string message) { Message = message; MessageVersion++; }

        AccountClient Client => client ? client : client = AccountClient.Get(tuning);

        // ---- What the buttons do

        public void SignIn(string nickname, string password)
        {
            var problem = AccountRules.SignInProblem(nickname, password);
            if (problem != null) { Say(problem); return; }
            Send("POST", "/auth/login", AccountWire.SignInBody(nickname, password, DeviceKey()), null, a => SignInAnswered(a, false, "sign in"));
        }

        public void Create(string nickname, string password, string again)
        {
            var problem = AccountRules.NewAccountProblem(nickname, password, again);
            if (problem != null) { Say(problem); return; }
            Send("POST", "/auth/register", AccountWire.SignInBody(nickname, password, DeviceKey()), null, a => SignInAnswered(a, true, "new account"));
        }

        /// <summary>The account copy first gets what this device has (once, <see cref="CloudSaveView.UploadThen"/>), then the server's session ends (POST /auth/logout, queued after any
        /// request; its answer does not matter), the token is forgotten here and this device's own game comes back. A quit while it waits for the upload signs out here all the same, without the POST.</summary>
        public void SignOut()
        {
            if (Busy) return;
            if (SessionStore.Token == null) { DroppedHere(); Restart(); return; }
            Say(null);
            UploadFirst(() =>
            {
                var token = SessionStore.Token;
                if (token != null && !AccountClient.Quitting) Client.Send("POST", "/auth/logout", null, token, _ => { });
                Debug.Log("signed out");
                Forget(null);
                Show(AccountPage.Home);
                Restart();
            });
        }

        public void SignOutEverywhere()
        {
            if (Busy) return;
            Say(null);
            UploadFirst(() => WithToken("POST", "/auth/logout-all", null, "sign out everywhere", 204, () =>
            {
                Debug.Log("signed out");
                Forget(null);
                Show(AccountPage.Home);
                Restart();
            }));
        }

        /// <summary>Runs <paramref name="then"/> once the account copy holds this device's save (or the upload failed, or there is no cloud save: the Editor).</summary>
        void UploadFirst(System.Action then)
        {
            var sync = CloudSaveView.Current;
            if (!sync) { then(); return; }
            leaving = true;
            sync.UploadThen(() => { leaving = false; then(); });
        }

        public void ChangePassword(string current, string next, string again)
        {
            var problem = AccountRules.ChangeProblem(current, next, again);
            if (problem != null) { Say(problem); return; }
            WithToken("POST", "/auth/password", AccountWire.ChangeBody(current, next), "change", 200, () =>
            {
                Debug.Log("password changed"); // guard:allow fixed words, nothing of the player's
                Show(AccountPage.Home);
                Say(Changed);
            });
        }

        public void Delete(string password)
        {
            var problem = AccountRules.DeleteProblem(password);
            if (problem != null) { Say(problem); return; }
            WithToken("DELETE", "/account", AccountWire.DeleteBody(password), "delete", 204, () =>
            {
                Debug.Log("account deleted");
                LocalGameStore.AccountDeleted();
                Forget(Deleted);
                Show(AccountPage.Home);
                Restart();
            });
        }

        /// <summary>The older copy on this device (the copy that lost to a newer one, <see cref="DeviceSave.Backup"/>): when it was saved and its level; false when there is none or it is not a save
        /// this game reads (then there is nothing to restore).</summary>
        public bool OlderCopy(out string when, out int level)
        {
            when = null; level = 0;
            var text = DeviceSave.BackupText;
            if (text == null) return false;
            try
            {
                var save = Save.Read(text, rules);
                when = CloudMemory.Shown(save.Lab.Saved * 1000L) ?? "an unknown day";
                level = save.Level;
                return true;
            }
            catch (System.FormatException) { return false; }
        }

        /// <summary>The player confirmed Restore older copy: the older copy and the game swap places (the game becomes the older copy) and the game starts again from it; signed in, it is the newest now and goes up.</summary>
        public void Restore()
        {
            if (Busy || !OlderCopy(out _, out _)) return;
            Debug.Log("older copy restored");
            Show(AccountPage.Home);
            DeviceSave.RestoreBackup(NowMs());
        }

        // ---- Answers

        void SignInAnswered(AccountAnswer a, bool created, string what)
        {
            if ((a.Status == 200 || a.Status == 201) && AccountWire.TryParseSignedIn(a.Body, out var signedIn))
            {
                var guest = CloudMemory.GuestPair;
                var carried = AccountSavePlan.AfterAdoption(signedIn.Adopted, guest.device, guest.server);
                if (carried != null) CloudMemory.Remember(signedIn.UserId, carried.Value.device, carried.Value.server); // the adopted copy is this device's own guest copy: the usual check
                if (CloudSaveView.Current) LocalGameStore.SetAside(signedIn);   // right before the sign-in is kept: both reach the disk together
                SessionStore.SignIn(signedIn.Token, signedIn.UserId, signedIn.Nickname, AccountRules.ExpiryAfterUse(0, NowMs()), signedIn.Role);   // by this device's clock only: never mixed with the server's
                notice = null;
                Debug.Log(created ? "account created" : "signed in");
                TypedNickname = "";
                Show(AccountPage.Home);
                Restart(); // the cloud save now uses the account save, at once
                return;
            }
            Failed(a, what);
        }

        /// <summary>A request that needs the token; on <paramref name="okStatus"/> runs <paramref name="ok"/>, on 401 drops the token, else shows the server's message.</summary>
        void WithToken(string method, string path, string json, string what, long okStatus, System.Action ok)
        {
            var token = SessionStore.Token;
            if (token == null) { DroppedHere(); Restart(); return; }
            Send(method, path, json, token, a =>
            {
                if (a.Status == okStatus) { TokenWorked(); ok(); }
                else if (AccountSavePlan.SignedOut(a.Status)) { DroppedHere(); Restart(); }
                else Failed(a, what);
            });
        }

        void Send(string method, string path, string json, string token, System.Action<AccountAnswer> answered)
        {
            if (Busy || AccountClient.Quitting) return;
            Say(null);
            Client.Send(method, path, json, token, answered);
        }

        void Failed(AccountAnswer a, string what)
        {
            Say(a.Status == 200 || a.Status == 201 ? AccountWire.Unreadable : AccountWire.MessageFor(a.Status, a.Body, a.RetryAfter));
            Debug.LogWarning("account " + what + " failed: " + (a.Status > 0 ? a.Status.ToString() : "no answer"));
        }

        /// <summary>The server accepted the token just now: this device keeps it at least <see cref="AccountRules.TokenDaysAfterUse"/> days more (the server renews it on use).</summary>
        public static void TokenWorked() => SessionStore.Extend(AccountRules.ExpiryAfterUse(SessionStore.ExpiresMs, NowMs()));

        static long NowMs() => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        static string DeviceKey() => DeviceSave.Enabled ? SessionStore.GetOrCreateDeviceKey() : null; // the guest save to adopt; none in the Editor

        static void Forget(string why)
        {
            SessionStore.SignOut();   // the account's last sync stays (CloudMemory): signing back in here gets the usual check
            notice = why;
        }

        static void Restart()
        {
            var sync = CloudSaveView.Current;
            if (sync) sync.Switch();
        }
    }
}
