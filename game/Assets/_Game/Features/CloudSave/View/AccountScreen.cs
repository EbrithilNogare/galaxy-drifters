using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The inside of the Account screen (the HUD's Account button; docs/design/07-ui-controls.md → Account). The largest thing answers "is my game safe?", and under it stands the pilot's card (AccountScreen.Pilot.cs: rank, level and the numbers of the game so far):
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
            if (account.MessageVersion != shownMessage) ShowMessage();
            if (account.Busy != shownBusy) ShowBusy();
            if (time != null && Time.unscaledTime - timeAt >= 1f)   // the last cloud copy changes at most every few minutes: look once a second
            {
                timeAt = Time.unscaledTime;
                var line = TimeLine();
                if (line != shownTime) time.Text = shownTime = line;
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
            message.Clear(); actions.Clear(); inputs.Clear(); facts.Clear(); time = null; nicknameInput = null; messageChars = 0; note = null;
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

        // ---- The two home pages: a column in the middle, right under the top

        void GuestHome()
        {
            int line = 7 * z, notice = Account.Notice != null ? 6 * z + line : 0, total = HeadHeight + HeadGap + PilotHeight + 6 * z + line + notice + 8 * z + fh + 8 * z + MessageHeight;
            int y = Top(total);
            Headline("Saved on this device", y);
            y += HeadHeight + HeadGap;
            PilotCard(y);
            y += PilotHeight + 6 * z;
            time = Kit.Text(root, shownTime = TimeLine(), w / 2f, y, Palette.Dim, z, .5f);
            if (notice > 0) Kit.Text(root, Account.Notice, w / 2f, y + line + 6 * z, Palette.ChosenText, z, .5f);
            y += line + notice + 8 * z;
            if (account.OlderCopy(out _, out _)) Row(y, ("Sign in", () => account.Show(AccountPage.SignIn)), ("New account", () => account.Show(AccountPage.NewAccount)), (RestoreKey, () => account.Show(AccountPage.Restore)));
            else Row(y, ("Sign in", () => account.Show(AccountPage.SignIn)), ("New account", () => account.Show(AccountPage.NewAccount)));
            MessageAt(w / 2, y + fh + 8 * z, w - 16);
        }

        void SignedInHome()
        {
            int gap = big ? 5 : 8, total = HeadHeight + HeadGap + PilotHeight + gap + 7 * z + gap + MessageHeight + 4 + fh + 6 + fh;
            int y = Top(total);
            Headline(SessionStore.Nickname ?? "", y);
            y += HeadHeight + HeadGap;
            PilotCard(y);
            y += PilotHeight + gap;
            time = Kit.Text(root, shownTime = TimeLine(), w / 2f, y, Palette.Dim, z, .5f);
            y += 7 * z + gap;
            MessageAt(w / 2, y, w - 16);
            y += MessageHeight + 4;
            Row(y, ("Sign out", account.SignOut), ("Sign out everywhere", account.SignOutEverywhere));
            if (account.OlderCopy(out _, out _)) Row(y + fh + 6, ("Change password", () => account.Show(AccountPage.ChangePassword)), ("Delete account", () => account.Show(AccountPage.Delete)), (RestoreKey, () => account.Show(AccountPage.Restore)));
            else Row(y + fh + 6, ("Change password", () => account.Show(AccountPage.ChangePassword)), ("Delete account", () => account.Show(AccountPage.Delete)));
        }

        /// <summary>The first line of a column <paramref name="total"/> high: a little air above it, none when the column fills the room.</summary>
        int Top(int total) => Math.Min(10 * z, Math.Max(0, h - total));

        /// <summary>The largest line's size, and how high it is.</summary>
        const float HeadSize = 4f;
        const int HeadHeight = 28;
        int HeadGap => big ? 6 : 12;

        /// <summary>The largest line of a page: smaller when the words are wider than the page (a long nickname).</summary>
        void Headline(string words, int y) => Kit.Text(root, words, w / 2f, y, Palette.Text, Mathf.Min(HeadSize, (w - 8) / Mathf.Max(1f, UiFont.Width(words, 1))), .5f);

        /// <summary>"Last cloud copy 2026-12-12 14:03" of the copy that applies now (the account's or the guest's), or that there is none.</summary>
        static string TimeLine()
        {
            if (TabLock.State == TabState.Theirs) return TabLock.OtherTabLine;
            var shown = CloudMemory.Shown(CloudMemory.ServerUpdated(SessionStore.UserId));
            return shown == null ? "No cloud copy yet" : "Last cloud copy " + shown;
        }

        // ---- Parts

        /// <summary>Buttons side by side, all as wide as the widest label needs, centred.</summary>
        void Row(int y, params (string label, Action click)[] buttons)
        {
            int bw = 0, gap = 8 * z;
            foreach (var b in buttons) bw = Math.Max(bw, ButtonWidth(b.label));
            int x = (w - buttons.Length * bw - (buttons.Length - 1) * gap) / 2;
            foreach (var b in buttons) { Button(x, y, bw, b.label, b.click); x += bw + gap; }
        }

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

        /// <summary>Lines of the message: three on desktop, two on a phone (its lines are longer, its screen lower).</summary>
        int MessageLines => big ? 2 : 3;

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
