using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The inside of the Admin section (<see cref="AdminMenu"/>): a search field with the page keys and the players of one page, a row each; a press on a row opens the player (nickname, role, new password,
    /// disable or enable), and every change that costs the player something is asked again on its own page. Made again when anything shown changes; the typed words are the menu's, a typed password is gone then.
    /// Built only from the kit; size 2 and finger-high keys on a phone; a page longer than the screen scrolls with the Settings page.</summary>
    public sealed class AdminScreen : MonoBehaviour, IScreenRefresh, IScreenGuard
    {
        AdminMenu menu;
        RectTransform root;
        bool big, shownBusy;
        int z, w, kh, gap, shown = -1;
        readonly List<UiButton> keys = new List<UiButton>();
        readonly List<UiInput> inputs = new List<UiInput>();

        /// <summary>A half-typed change: a press beside the Settings panel must not throw it away.</summary>
        public bool Holds
        {
            get
            {
                if (menu.Unsaved || menu.Page == AdminPage.Confirm) return true;
                if (menu.Page == AdminPage.Password) foreach (var f in inputs) if (f && f.Text.Length > 0) return true;
                return false;
            }
        }

        internal void Init(AdminMenu owner, bool isBig)
        {
            menu = owner; big = isBig; root = (RectTransform)transform;
            z = big ? 2 : 1; w = (int)root.sizeDelta.x; kh = big ? SettingsSections.TapMin : 24; gap = 4 * z;
            UiLift.On(root, () => AccountScreen.TypedIn(inputs));
            Build();
            if (Application.isPlaying && menu.List == null && !menu.Busy) menu.Search();   // the first look asks the server by itself; after a failure the Search key asks again
        }

        public void Refresh()
        {
            if (menu.Version != shown) Build();
            else if (menu.Busy != shownBusy) ShowBusy();
        }

        /// <summary>The role went while this page is open: Settings is made again without this section, on the account's page.</summary>
        void Update() { if (!SessionStore.IsAdmin) ScreenRemote.Open?.Invoke("Settings", -1f, Account.Screen); }

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) Scrap.OffAndKill(root.GetChild(i).gameObject);
            keys.Clear(); inputs.Clear();
            shown = menu.Version;
            switch (menu.Page)
            {
                case AdminPage.Player: PlayerPage(); break;
                case AdminPage.Password: PasswordPage(); break;
                case AdminPage.Confirm: ConfirmPage(); break;
                default: ListPage(); break;
            }
            ShowBusy();
        }

        // ---- The list

        void ListPage()
        {
            var list = menu.List;
            int searchW = Kit.KeyWidth("Search", z), pageW = list != null && list.Pages > 1 ? 2 * (kh + gap) : 0;
            var field = Field(0, 0, w - searchW - gap - pageW, UiInputKind.Text, AdminWire.SearchMax, menu.TypedSearch, s => menu.TypedSearch = s, AccountRules.NicknameChar);
            field.Submitted += menu.Search;
            var x = w - pageW - searchW;
            Key(x, 0, searchW, "Search", menu.Search);
            if (pageW > 0)
            {
                Key(w - 2 * kh - gap, 0, kh, "<", () => menu.Load(list.Page - 1), list.Page > 1);
                Key(w - kh, 0, kh, ">", () => menu.Load(list.Page + 1), list.Page < list.Pages);
            }
            var y = Said(kh + 2 * gap);
            if (list == null) return;
            Kit.Text(root, $"{list.Total} player{(list.Total == 1 ? "" : "s")}, page {list.Page} of {list.Pages}", 0, y, Palette.Dim, z);
            y += 7 * z + 2 * gap;
            foreach (var player in list.Players) { Row(player, y); y += kh + gap; }
        }

        /// <summary>A player in the list: the nickname on the left, what sets the account apart on the right.</summary>
        void Row(AdminPlayer player, int y)
        {
            var key = Key(0, y, w, "", () => menu.Pick(player));
            key.name = "Player " + player.Nickname;
            float ty = (kh - 7 * z) / 2f;
            var name = Kit.Text(key.transform, "", 8 * z, ty, player.Disabled > 0 || player.Deleted > 0 ? Palette.Dim : Palette.White, z);
            name.Written = true; name.Text = player.Nickname;
            Kit.Text(key.transform, player.Mark, w - 8 * z, ty, MarkColor(player), z, 1f);
        }

        static Color32 MarkColor(AdminPlayer player) => player.Disabled > 0 || player.Deleted > 0 ? Palette.Bad : Palette.Label;

        // ---- One player

        void PlayerPage()
        {
            var player = menu.Player;
            var y = Head(player.Nickname);
            Kit.Text(root, $"Number {player.UserId}, since {Day(player.Created)}", 0, y, Palette.Dim, z);
            y += 7 * z + gap;
            if (player.Disabled > 0) { Kit.Text(root, "Disabled on " + Day(player.Disabled), 0, y, Palette.Bad, z); y += 7 * z + gap; }
            if (player.Deleted > 0) { Kit.Text(root, "Deleted by the player on " + Day(player.Deleted), 0, y, Palette.Bad, z); y += 7 * z + gap; }
            y += gap;
            int left = UiFont.WidthUnits("Nickname", z) + 3 * gap;
            Label("Nickname", y);
            Field(left, y, Mathf.Min(w - left, 230 * z), UiInputKind.Text, AccountRules.NicknameMax, menu.TypedNickname, s => menu.TypedNickname = s, AccountRules.NicknameChar).Submitted += menu.Save;
            y += kh + gap;
            Label("Role", y);
            var roles = AdminWire.Roles();
            keys.AddRange(Kit.Tabs(root, left, y, kh, roles, Array.IndexOf(roles, menu.ChosenRole), i => menu.ChosenRole = roles[i], z, gap));
            y += kh + 2 * gap;
            y = Said(y);
            var x = 0;
            foreach (var (label, act) in new (string, Action)[]
            {
                ("Save", menu.Save), ("New password", () => menu.Show(AdminPage.Password)),
                player.Disabled > 0 ? ("Enable", menu.Enable) : ("Disable", (Action)menu.Disable), ("Back", () => menu.Show(AdminPage.List)),
            })
            {
                var kw = Kit.KeyWidth(label, z, 2 * kh);
                if (x > 0 && x + kw > w) { x = 0; y += kh + gap; }
                Key(x, y, kw, label, act);
                x += kw + gap;
            }
        }

        void PasswordPage()
        {
            var y = Head("New password for " + menu.Player.Nickname);
            int left = UiFont.WidthUnits("New password", z) + 3 * gap, wide = Mathf.Min(w - left, 230 * z);
            Label("New password", y);
            var next = Field(left, y, wide, UiInputKind.Password, 2 * AccountRules.PasswordMax, "", null);
            y += kh + gap;
            Label("New again", y);
            var again = Field(left, y, wide, UiInputKind.Password, 2 * AccountRules.PasswordMax, "", null);
            y += kh + 2 * gap;
            y = Said(y);
            void Submit() { if (!menu.Busy) menu.SetPassword(next.Text, again.Text); }
            next.Submitted += Submit; again.Submitted += Submit;
            Pair(y, "Set password", Submit, () => menu.Show(AdminPage.Player));
        }

        void ConfirmPage()
        {
            var y = Head("Are you sure?");
            foreach (var line in Lines(menu.Question, 5)) { Kit.Text(root, line, 0, y, Palette.ChosenText, z); y += 11 * z; }
            Pair(y + 2 * gap, menu.ConfirmKey, menu.Confirm, () => menu.Show(AdminPage.Player));
        }

        // ---- Parts

        /// <summary>The page's largest line, smaller when the words are wider than the page; returns where the next line goes.</summary>
        int Head(string words)
        {
            var size = Mathf.Min(big ? 3f : 2f, (w - 4) / Mathf.Max(1f, UiFont.Width(words, 1)));
            Kit.Text(root, words, 0, gap, Palette.Text, size);
            return gap + Mathf.CeilToInt(UiFont.Cap * size) + 2 * gap;
        }

        /// <summary>The message (a local check's or the server's) at y; returns where the next thing goes.</summary>
        int Said(int y)
        {
            if (menu.Message == null) return y;
            foreach (var line in Lines(menu.Message, 4)) { Kit.Text(root, line, 0, y, Palette.ChosenText, z); y += 11 * z; }
            return y + gap;
        }

        void Label(string words, int y) => Kit.Text(root, words, 0, y + (kh - 7 * z) / 2f, Palette.Dim, z);

        void Pair(int y, string label, Action act, Action back)
        {
            var kw = Kit.KeyWidth(label, z, 2 * kh);
            Key(0, y, kw, label, act);
            Key(kw + 2 * gap, y, Kit.KeyWidth("Back", z, 2 * kh), "Back", back);
        }

        UiButton Key(int x, int y, int kw, string label, Action click, bool on = true)
        {
            var key = Kit.Button(root, x, y, kw, kh, label, () => click(), z);
            if (on) keys.Add(key); else key.Interactable = false;
            return key;
        }

        UiInput Field(int x, int y, int fw, UiInputKind kind, int most, string text, Action<string> typed, Func<char, bool> allowed = null)
        {
            var field = UiInput.Make(root, x, y, fw, kh, z, kind, most, allowed);
            field.Text = text;
            if (typed != null) field.Field.onValueChanged.AddListener(s => typed(s));
            inputs.Add(field);
            return field;
        }

        int Chars => Mathf.Max(8, (w + z) / (UiFont.Advance * z));

        /// <summary>Words wrapped by their drawn width: the font's letters are not all as wide as <see cref="UiFont.Advance"/>.</summary>
        string[] Lines(string words, int most)
        {
            var chars = Chars;
            var lines = AccountRules.Wrap(words, chars, most);
            while (chars > 8 && System.Array.Exists(lines, l => UiFont.Width(l, z) > w)) lines = AccountRules.Wrap(words, --chars, most);
            return lines;
        }

        static string Day(long ms) => CloudMemory.Shown(ms) ?? "an unknown day";

        void ShowBusy()
        {
            shownBusy = menu.Busy;
            foreach (var k in keys) if (k) k.Interactable = !shownBusy;
            foreach (var f in inputs) if (f) f.Interactable = !shownBusy;
        }
    }
}
