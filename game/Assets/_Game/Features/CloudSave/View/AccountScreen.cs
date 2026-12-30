using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The inside of the Account screen (the HUD's Account button; docs/design/07-ui-controls.md → Account). Its home page is the pilot's card (AccountScreen.Pilot.cs: who, whether the game is safe, level, the numbers in groups):
    /// signed out "Saved on this device" (and the last guest copy on the server, if any) with Sign in and New account; signed in the nickname, the last cloud copy, Sign out, Sign out everywhere,
    /// Change password and Delete account; on both, Restore older copy while the device keeps one (the copy that lost a sync, or the game a restore replaced). The forms (AccountForms.cs) are labels beside fields, one action and Back, and the message under the fields (a local check's or the server's words).
    /// Built only from the kit (Kit, UiButton, UiInput, UiText); size 2 on phones; everything fits the lowest phone panel (1800 × 810 at scale 2: 295 art pixels inside).
    /// Made again when the page changes; the message, the busy state and the time change in place, so typed text stays.</summary>
    public sealed partial class AccountScreen : MonoBehaviour, IScreenRefresh, IScreenPose, IScreenGuard
    {
        Account account;
        RectTransform root;
        bool big;
        int tapMin, z, w, h, fh;
        int shownPage = -1, shownMessage = -1;
        bool shownBusy, shownSignedIn;
        string shownTime;
        float timeAt = -10;
        UiText time;
        int messageX, messageY, messageChars;
        string note;   // shown dim in the message's place while there is no message
        readonly List<UiText> message = new List<UiText>();
        readonly List<UiButton> actions = new List<UiButton>();
        readonly List<UiInput> inputs = new List<UiInput>();

        /// <summary>The page shown (the tests and pictures read it).</summary>
        public AccountPage Page => account.Page;

        /// <summary>A field of the form holds text: a press beside the Settings panel must not throw it away.</summary>
        public bool Holds
        {
            get
            {
                foreach (var f in inputs) if (f && f.Text.Length > 0) return true;
                return false;
            }
        }

        bool shownAdmin;

        /// <summary>The account became or stopped being an admin while this page is open: Settings is made again, because its tabs changed.</summary>
        void Update() { if (SessionStore.IsAdmin != shownAdmin) { shownAdmin = !shownAdmin; ScreenRemote.Open?.Invoke("Settings", -1f, Account.Screen); } }

        void OnDestroy() => page?.Close();

        internal void Init(Account owner, ViewContext context, bool isBig)
        {
            shownAdmin = SessionStore.IsAdmin;
            account = owner; view = context; tapMin = view.Hud.TapMin; big = isBig;
            root = (RectTransform)transform;
            Build();
        }

        public void Refresh()
        {
            if (account.PageVersion != shownPage || SessionStore.SignedIn != shownSignedIn) { Build(); return; }   // the token may also end by its date
            if (atHome && Saying != saying) { Build(); return; }
            if (account.MessageVersion != shownMessage) ShowMessage();
            if (account.Busy != shownBusy) ShowBusy();
            if (time != null && Time.unscaledTime - timeAt >= 1f)   // the last cloud copy changes at most every few minutes: look once a second
            {
                timeAt = Time.unscaledTime;
                var line = TimeLine();
                if (line != shownTime) ShowTime(line);
                RefreshFacts();
            }
            page?.Frame(account.Busy);
        }

        /// <summary>Pictures and scenarios: <paramref name="tab"/> names a page (Home, SignIn, NewAccount, ChangePassword, Delete); the screen has no animation.</summary>
        public void Pose(float seconds, string tab)
        {
            if (tab != null && Enum.TryParse(tab, out AccountPage page)) account.Show(page);
            Build();
        }

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) Scrap.OffAndKill(root.GetChild(i).gameObject);
            var before = page;
            page = null;
            message.Clear(); actions.Clear(); inputs.Clear(); facts.Clear(); time = null; nicknameInput = null; messageChars = 0; note = null; atHome = false;
            z = big ? 2 : 1;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            fh = big ? tapMin : 24;
            shownPage = account.PageVersion;
            var signedIn = shownSignedIn = SessionStore.SignedIn;
            switch (account.Page)
            {
                case AccountPage.SignIn when !signedIn: SignInForm(); break;
                case AccountPage.NewAccount when !signedIn: NewAccountForm(); break;
                case AccountPage.ChangePassword when signedIn: ChangeForm(); break;
                case AccountPage.Delete when signedIn: DeleteForm(); break;
                case AccountPage.Restore: RestoreForm(); break;
                default: if (signedIn) SignedInHome(); else GuestHome(); break;
            }
            before?.Close();   // unless this page's form took its HTML fields over
            ShowMessage();
            ShowBusy();
        }

        // ---- The two home pages: the head, the numbers in three groups (AccountScreen.Pilot.cs), a message, one row of keys

        void GuestHome() => Home("Saved on this device", ("New account", 1f, () => account.Show(AccountPage.NewAccount)), ("Sign in", 1f, () => account.Show(AccountPage.SignIn)));

        void SignedInHome() => Home(SessionStore.Nickname ?? "", ("Change password", 1f, () => account.Show(AccountPage.ChangePassword)), ("Sign out", 1f, account.SignOut),
            ("Sign out everywhere", 1f, account.SignOutEverywhere), ("Delete account", .7f, () => account.Show(AccountPage.Delete)));

        bool atHome, saying;   // the home page is shown; it was built with room for a message
        bool Saying => account.Message != null || note != null;

        void Home(string who, params (string label, float share, Action click)[] keys)
        {
            atHome = true;
            note = shownSignedIn ? null : Account.Notice;
            saying = Saying;
            var words = saying ? MessageHeight + 4 * z : 0;   // room for a message only while there is one: the smallest phone holds the page without
            var y = Top(PilotHeight + MessageGap + words + fh);
            PilotCard(who, y);
            y += PilotHeight + MessageGap;
            if (saying) MessageAt(w / 2, y, w - 16);
            y += words;
            var all = new List<(string label, float share, Action click)>(keys);
            if (account.OlderCopy(out _, out _)) all.Add((RestoreKey, 1f, () => account.Show(AccountPage.Restore)));
            float shares = 0f, x = 0f;
            foreach (var k in all) shares += k.share;
            var gap = 4 * z;
            var unit = (w - (all.Count - 1) * gap) / shares;
            foreach (var k in all)
            {
                HomeKey(Mathf.RoundToInt(x), y, Mathf.FloorToInt(unit * k.share), k.label, k.click);
                x += unit * k.share + gap;
            }
            if (!shownSignedIn) actions[0].SetOn(true);
        }

        /// <summary>A key of the row, its words on two lines when they are wider than the key.</summary>
        void HomeKey(int x, int y, int wide, string label, Action click)
        {
            var cut = label.LastIndexOf(' ');
            if (cut < 0 || Kit.KeyWidth(label, z) <= wide) { Button(x, y, wide, label, click); return; }
            var key = Button(x, y, wide, "", click);
            key.name = "Button " + label;
            Kit.Text(key.transform, label.Substring(0, cut), wide / 2f, fh / 2f - 2f - UiFont.Cap * z, Palette.Menu, z, .5f);
            Kit.Text(key.transform, label.Substring(cut + 1), wide / 2f, fh / 2f + 2f, Palette.Menu, z, .5f);
        }

        /// <summary>The first line of a column <paramref name="total"/> high: a little air above it, none when the column fills the room.</summary>
        int Top(int total) => Math.Min(10 * z, Math.Max(0, h - total));

        /// <summary>"Last cloud copy 2026-12-12 14:03" of the copy that applies now (the account's or the guest's), or that there is none.</summary>
        const string CopyLine = "Last cloud copy ";
        static string TimeLine()
        {
            if (TabLock.State == TabState.Theirs) return TabLock.OtherTabLine;
            var shown = CloudMemory.Shown(CloudMemory.ServerUpdated(SessionStore.UserId));
            return shown == null ? "No cloud copy yet" : CopyLine + shown;
        }

        // ---- Parts

        int ButtonWidth(string label) => Kit.KeyWidth(label, z, big ? 200 : 100);

        UiButton Button(int x, int y, int bw, string label, Action click, bool action = true)
        {
            var b = Kit.Button(root, x, y, bw, fh, label, () => click(), z);
            if (action) actions.Add(b);
            return b;
        }

        /// <summary>Where the message goes: centred on x, the top of its first line, and how wide it may be.</summary>
        void MessageAt(int x, int y, int width)
        {
            messageX = x; messageY = y;
            messageChars = Math.Max(8, (width + z) / (UiFont.Advance * z));
        }

        /// <summary>The message, or the page's note (dim) while there is none.</summary>
        void ShowMessage()
        {
            shownMessage = account.MessageVersion;
            foreach (var line in message) if (line) Scrap.OffAndKill(line.gameObject);
            message.Clear();
            if (messageChars == 0) return;   // this page has no place for it
            var said = account.Message;
            var lines = AccountRules.Wrap(said ?? note, messageChars, MessageLines);
            var color = said != null ? Palette.ChosenText : Palette.Dim;
            for (var i = 0; i < lines.Length; i++) message.Add(Kit.Text(root, lines[i], messageX, messageY + i * 11 * z, color, z, .5f));
        }

        /// <summary>Lines of the message: three on a desktop's form, two on the wide home page and on a phone (its lines are longer, its screen lower).</summary>
        int MessageLines => big || atHome ? 2 : 3;

        /// <summary>How high the message's place is: its lines 11 × size apart, the last 7 × size high.</summary>
        int MessageHeight => (MessageLines - 1) * 11 * z + 7 * z;

        void ShowBusy()
        {
            shownBusy = account.Busy;
            foreach (var b in actions) if (b) b.Interactable = !shownBusy;
            foreach (var f in inputs) if (f) f.Interactable = !shownBusy;
        }
    }
}
