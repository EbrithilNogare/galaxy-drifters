using System;
using GD.Core.View;
using GD.Features.CloudSave.Sim;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The pages of the Admin section.</summary>
    public enum AdminPage { List, Player, Password, Confirm }

    /// <summary>The Admin section of Settings (docs/security.md → Admins): lists the players and changes one of them. It is there only while the signed-in account is an admin, which hides it and protects nothing:
    /// the server reads the role from its database on every request. What it shows is forgotten when the role goes (a sign-out too). The bodies and answers are the Sim's (<see cref="AdminWire"/>); the requests go
    /// through the account's one queue (<see cref="AccountClient"/>). Logs hold the action and the status, never a nickname or a password. To remove it: this file, AdminScreen, AdminWire and the one call in <see cref="Account"/>.</summary>
    public sealed class AdminMenu
    {
        public const string Section = "Admin";

        static readonly AdminMenu Instance = new AdminMenu();

        CloudTuning tuning;
        AccountClient client;
        Action confirmed;   // what the question on the Confirm page is about; may hold a typed password, so it goes with the page

        public AdminPage Page { get; private set; }
        /// <summary>The last page of the list the server sent; null: none yet.</summary>
        public AdminList List { get; private set; }
        /// <summary>The player the other pages are about, as the server last sent it.</summary>
        public AdminPlayer Player { get; private set; }
        public string Message { get; private set; }
        public string Question { get; private set; }
        public string ConfirmKey { get; private set; }
        /// <summary>Goes up when anything shown changes: the screen is made again (what is typed is kept here, a password never).</summary>
        public int Version { get; private set; }

        public string TypedSearch { get; set; } = "";
        public string TypedNickname { get; set; } = "";
        public string ChosenRole { get; set; } = AccountWire.Player;
        string search = "";   // what the list shown was searched by: its page keys keep it

        public bool Busy => client && client.Busy;

        /// <summary>Something typed or chosen on the player's page that is not saved yet.</summary>
        public bool Unsaved => Page == AdminPage.Player && (TypedNickname != Player.Nickname || ChosenRole != Player.Role);

        public static void Register(CloudTuning tuning)
        {
            Instance.tuning = tuning;
            SessionStore.RoleChanged -= Instance.Follow;
            SessionStore.RoleChanged += Instance.Follow;
            Instance.Follow();
        }

        void Follow()
        {
            if (SessionStore.IsAdmin) { SettingsSections.Add(Section, Section, (pane, big) => pane.gameObject.AddComponent<AdminScreen>().Init(this, big)); return; }
            SettingsSections.Remove(Section);
            List = null; Player = null; TypedSearch = search = TypedNickname = "";
            Show(AdminPage.List);
        }

        // ---- What the keys do

        public void Show(AdminPage page, string message = null)
        {
            confirmed = null; Question = null; ConfirmKey = null;
            Page = page; Message = message;
            Version++;
        }

        public void Search() { search = TypedSearch; Load(1); }

        public void Load(int page) => Send("list", AdminWire.ListBody(search, page), a =>
        {
            if (!AdminWire.TryParseList(a.Body, out var list)) return false;
            List = list;
            Show(AdminPage.List, list.Total == 0 ? "No player has this in the nickname." : null);
            return true;
        });

        public void Pick(AdminPlayer player, string message = null)
        {
            Player = player; TypedNickname = player.Nickname; ChosenRole = player.Role;
            Show(AdminPage.Player, message);
        }

        public void Save()
        {
            string nickname = TypedNickname, role = ChosenRole;
            var problem = AdminWire.EditProblem(Player, nickname, role);
            if (problem != null) { Say(problem); return; }
            Ask(AdminWire.EditQuestion(Player, nickname, role), "Save", () => Change("edit", AdminWire.EditBody(Player, nickname, role), "Saved."));
        }

        public void SetPassword(string next, string again)
        {
            var problem = AdminWire.PasswordProblem(next, again);
            if (problem != null) { Say(problem); return; }
            Ask($"Set the new password for {Player.Nickname}? The old one stops working and the player is signed out everywhere.", "Set password",
                () => Send("password", AdminWire.PasswordBody(Player.UserId, next), _ => { Pick(Player, "The new password is set."); return true; }));
        }

        public void Disable() => Ask($"Disable {Player.Nickname}? The player is signed out everywhere and cannot sign in until an admin enables the account.", "Disable",
            () => Change("disable", AdminWire.PlayerBody(Player.UserId), "The account is disabled."));

        public void Enable() => Change("enable", AdminWire.PlayerBody(Player.UserId), "The account is enabled.");

        /// <summary>The key of the Confirm page. The page goes before the answer: a refusal is shown on the player's page.</summary>
        public void Confirm()
        {
            var act = confirmed;
            if (Busy || act == null) return;
            Show(AdminPage.Player);
            act();
        }

        void Ask(string question, string key, Action act)
        {
            Show(AdminPage.Confirm);
            Question = question; ConfirmKey = key; confirmed = act;
        }

        void Say(string message) { Message = message; Version++; }

        // ---- Requests

        /// <summary>A change whose answer is the player as it is now.</summary>
        void Change(string action, string json, string done) => Send(action, json, a =>
        {
            if (!AdminWire.TryParsePlayer(a.Body, out var now)) return false;
            List = List?.With(now);
            if (now.UserId == SessionStore.UserId) SessionStore.Update(now.Nickname, now.Role);   // the admin renamed itself
            Pick(now, done);
            return true;
        });

        /// <summary>POST /admin/players/<paramref name="action"/>; <paramref name="ok"/> takes a 200 and says whether it could read it. A refusal is shown in the server's words.</summary>
        void Send(string action, string json, Func<AccountAnswer, bool> ok)
        {
            if (Busy) return;
            var token = SessionStore.Token;
            if (token == null) { Account.Dropped(); return; }
            Say(null);
            client = AccountClient.Get(tuning);
            client.Send("POST", "/admin/players/" + action, json, token, a =>
            {
                if (SessionStore.Token != token) return;   // signed out, or somebody else, since
                if (a.Status == 200)
                {
                    Account.TokenWorked();
                    if (ok(a)) return;
                }
                Debug.LogWarning("admin " + action + " failed: " + (a.Status > 0 ? a.Status.ToString() : "no answer"));
                if (AccountSavePlan.SignedOut(a.Status)) { Account.Dropped(); return; }
                var said = a.Status == 200 ? AccountWire.Unreadable : AccountWire.MessageFor(a.Status, a.Body, a.RetryAfter);
                if (AdminWire.RoleLost(a.Status, a.Body)) Account.RoleLost(said);
                else Say(said);
            });
        }

#if UNITY_EDITOR
        /// <summary>Tests and pictures, which have no server: this list, and its player at <paramref name="picked"/> on the other pages.</summary>
        public static AdminMenu Stage(AdminList list, int picked = 0)
        {
            Instance.List = list;
            Instance.Pick(list.Players[picked]);
            return Instance;
        }
#endif
    }
}
