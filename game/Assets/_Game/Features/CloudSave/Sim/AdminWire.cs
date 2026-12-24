using System.Collections.Generic;
using GD.Data;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>A player as the admin routes send one (server/src/admin.ts, playerOf). Times are the server's, in unix ms; 0: never.</summary>
    public sealed class AdminPlayer
    {
        public int UserId { get; }
        public string Nickname { get; }
        public string Role { get; }
        public long Created { get; }
        /// <summary>When an admin disabled the account; 0: it is not.</summary>
        public long Disabled { get; }
        /// <summary>When its player deleted the account; 0: it is not. No admin can bring it back.</summary>
        public long Deleted { get; }

        public AdminPlayer(int userId, string nickname, string role, long created, long disabled, long deleted)
        {
            UserId = userId; Nickname = nickname; Role = role; Created = created; Disabled = disabled; Deleted = deleted;
        }

        /// <summary>What sets this account apart in the list; empty for a player like any other.</summary>
        public string Mark => Deleted > 0 ? "deleted" : Disabled > 0 ? "disabled" : Role == AccountWire.Player ? "" : Role;
    }

    /// <summary>One page of the player list.</summary>
    public sealed class AdminList
    {
        public IReadOnlyList<AdminPlayer> Players { get; }
        public int Page { get; }
        public int Pages { get; }
        public long Total { get; }

        public AdminList(IReadOnlyList<AdminPlayer> players, int page, int pages, long total) { Players = players; Page = page; Pages = pages; Total = total; }

        /// <summary>The same page with this player as it is now.</summary>
        public AdminList With(AdminPlayer changed)
        {
            var players = new List<AdminPlayer>();
            foreach (var p in Players) players.Add(p.UserId == changed.UserId ? changed : p);
            return new AdminList(players, Page, Pages, Total);
        }
    }

    /// <summary>The admin menu's requests and answers as text (POST /admin/players/..., server/src/admin.ts; docs/security.md → Admins), and the checks before anything is sent. The server checks everything again:
    /// nothing here protects anything.</summary>
    public static class AdminWire
    {
        const int MaxList = 32768;   // 20 players of at most about 200 characters, and room
        public const int SearchMax = 32;
        public const string NothingToChange = "Nothing is changed yet. Type another nickname or choose another role.";

        /// <summary>The roles an admin can give, as the server knows them.</summary>
        public static string[] Roles() => new[] { AccountWire.Player, AccountWire.Admin };

        public static string ListBody(string search, int page) => Json.Obj().Add("search", Json.Of(search ?? "")).Add("page", Json.Of(page)).ToString();

        /// <summary>Only what differs from the player as it was is sent, so an old page never writes back what another admin changed.</summary>
        public static string EditBody(AdminPlayer was, string nickname, string role)
        {
            var o = Json.Obj().Add("userId", Json.Of(was.UserId));
            if (nickname != was.Nickname) o.Add("nickname", Json.Of(nickname));
            if (role != was.Role) o.Add("role", Json.Of(role));
            return o.ToString();
        }

        public static string PasswordBody(int userId, string next) => Json.Obj().Add("userId", Json.Of(userId)).Add("newPassword", Json.Of(next ?? "")).ToString();

        /// <summary>The body of disable and enable.</summary>
        public static string PlayerBody(int userId) => Json.Obj().Add("userId", Json.Of(userId)).ToString();

        public static string EditProblem(AdminPlayer was, string nickname, string role) =>
            nickname == was.Nickname && role == was.Role ? NothingToChange : nickname == was.Nickname ? null : AccountRules.NicknameProblem(nickname);

        public static string PasswordProblem(string next, string again) => AccountRules.NewPasswordProblem(next) ?? (next != again ? AccountRules.Differ : null);

        /// <summary>What the admin is asked before an edit is sent.</summary>
        public static string EditQuestion(AdminPlayer was, string nickname, string role)
        {
            var name = nickname == was.Nickname ? "" : $"Rename {was.Nickname} to {nickname}? The player signs in with the new name.";
            var given = role == was.Role ? "" : $"Make {was.Nickname} {(role == AccountWire.Admin ? "an" : "a")} {role}? The player is signed out everywhere.";
            return name.Length > 0 && given.Length > 0 ? name + " " + given : name + given;
        }

        /// <summary>The answer says this account is not an admin (any more): its menus go. 403 is also the answer to an admin who tries to demote or disable itself (own_account): that one stays an admin.</summary>
        public static bool RoleLost(long status, string body) => status == 403 && AccountWire.Text(AccountWire.Parse(body), "error") != "own_account";

        /// <summary>{players, page, pageSize, total}; false when anything is missing or strange.</summary>
        public static bool TryParseList(string body, out AdminList list)
        {
            list = null;
            var o = AccountWire.Parse(body, MaxList);
            var rows = o?["players"];
            if (rows == null || rows.Kind != JsonKind.Array) return false;
            long? page = AccountWire.Whole(o["page"]), size = AccountWire.Whole(o["pageSize"]), total = AccountWire.Whole(o["total"]);
            if (page == null || page < 1 || page > int.MaxValue || size == null || size < 1 || total == null) return false;
            var players = new List<AdminPlayer>();
            foreach (var row in rows.Items)
            {
                var player = Player(row);
                if (player == null) return false;
                players.Add(player);
            }
            var pages = System.Math.Max(1, (total.Value + size.Value - 1) / size.Value);
            list = new AdminList(players, (int)page.Value, (int)System.Math.Min(pages, int.MaxValue), total.Value);
            return true;
        }

        /// <summary>{player} of an edit, disable or enable.</summary>
        public static bool TryParsePlayer(string body, out AdminPlayer player)
        {
            player = Player(AccountWire.Parse(body)?["player"]);
            return player != null;
        }

        static AdminPlayer Player(Json o)
        {
            if (o == null || o.Kind != JsonKind.Object) return null;
            var id = AccountWire.Whole(o["userId"]);
            var nickname = AccountWire.Text(o, "nickname");
            if (id == null || id < 1 || id > int.MaxValue || AccountRules.NicknameProblem(nickname) != null) return null;
            if (!Time(o["created"], out var created) || !Time(o["disabled"], out var disabled) || !Time(o["deactivated"], out var deleted)) return null;
            return new AdminPlayer((int)id.Value, nickname, AccountWire.RoleOf(o), created, disabled, deleted);
        }

        /// <summary>A time, or null for never; a missing or strange one is refused, so a disabled account never looks like any other.</summary>
        static bool Time(Json v, out long ms)
        {
            ms = AccountWire.Whole(v) ?? 0;
            return v != null && (v.Kind == JsonKind.Null || ms > 0);
        }
    }
}
