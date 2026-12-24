using System;
using System.Globalization;
using GD.Data;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>What the game keeps of a sign-in answer (POST /auth/register, /auth/login; server/src/auth.ts): the token, who it is, and whether the guest save was adopted.</summary>
    public readonly struct SignedIn
    {
        public string Token { get; }
        public long UserId { get; }
        public string Nickname { get; }
        /// <summary>The device's guest save became the account's save (the deviceKey was sent and the account had none).</summary>
        public bool Adopted { get; }

        /// <summary>The account has a save on the server (an adopted one too).</summary>
        public bool HasSave { get; }

        /// <summary>What the account may see (<see cref="AccountWire.RoleOf"/>); the server alone decides what it may do.</summary>
        public string Role { get; }

        public SignedIn(string token, long userId, string nickname, bool adopted, bool hasSave, string role = AccountWire.Player)
        {
            Role = role; Token = token; UserId = userId; Nickname = nickname; Adopted = adopted; HasSave = hasSave;
        }
    }

    /// <summary>The account's requests and answers as text (docs/architecture.md → Server → Accounts). Bodies are written with GD.Data's JSON writer, so quotes, backslashes and any Unicode
    /// in a password arrive as typed. Numbers of the server (revisions, times) are around 1.8e12: always long. Pure functions; the View only moves the bytes.</summary>
    public static class AccountWire
    {
        const int MaxAnswer = 4096;

        /// <summary>The roles the server has now (server/src/admin.ts).</summary>
        public const string Player = "player", Admin = "admin";

        public const string NoAnswer = "No answer from the server. Check the connection and try again; your game keeps saving on this device.";
        public const string ServerTrouble = "The server has trouble right now. Try again later; your game keeps saving on this device.";
        public const string Unreadable = "The server's answer was unreadable. Try again later.";

        /// <summary>The body of /auth/register and /auth/login: {nickname, password, deviceKey?}; the device key is left out when there is none.</summary>
        public static string SignInBody(string nickname, string password, string deviceKey)
        {
            var o = Json.Obj().Add("nickname", Json.Of(nickname ?? "")).Add("password", Json.Of(password ?? ""));
            if (!string.IsNullOrEmpty(deviceKey)) o.Add("deviceKey", Json.Of(deviceKey));
            return o.ToString();
        }

        /// <summary>The body of POST /auth/password: {password, newPassword}.</summary>
        public static string ChangeBody(string current, string next) => Json.Obj().Add("password", Json.Of(current ?? "")).Add("newPassword", Json.Of(next ?? "")).ToString();

        /// <summary>The body of DELETE /account: {password}.</summary>
        public static string DeleteBody(string password) => Json.Obj().Add("password", Json.Of(password ?? "")).ToString();

        /// <summary>A sign-in answer; false when anything is missing or not what the server sends (a token "s1." and 43 base64url characters, a nickname by the rules, times above 0).</summary>
        public static bool TryParseSignedIn(string body, out SignedIn signedIn)
        {
            signedIn = default;
            var o = Parse(body);
            if (o == null) return false;
            var token = Text(o, "token");
            var nickname = Text(o, "nickname");
            var userId = Whole(o["userId"]);
            var expires = Whole(o["expires"]);   // checked, not kept: the device keeps its own expiry by its own clock (AccountRules.ExpiryAfterUse)
            if (!TokenShape(token) || AccountRules.NicknameProblem(nickname) != null || userId == null || userId <= 0 || expires == null || expires <= 0) return false;
            var save = o["save"];
            if (save != null && save.Kind == JsonKind.Object)
            {
                if (Whole(save["revision"]) == null || Whole(save["updated"]) == null) return false;   // checked only: the first GET brings both (X-Revision, X-Updated)
            }
            else if (save != null && save.Kind != JsonKind.Null) return false;
            var adopted = o["adopted"];
            signedIn = new SignedIn(token, userId.Value, nickname, adopted != null && adopted.Kind == JsonKind.Bool && adopted.AsBool(), save != null && save.Kind == JsonKind.Object, RoleOf(o));
            return true;
        }

        /// <summary>The "role" of an answer: a short word of small letters (also one this game does not know yet); anything else, or none, is a player.</summary>
        internal static string RoleOf(Json o)
        {
            var role = Text(o, "role");
            if (string.IsNullOrEmpty(role) || role.Length > 32) return Player;
            foreach (var c in role) if ((c < 'a' || c > 'z') && c != '_') return Player;
            return role;
        }

        /// <summary>The answer of GET /auth/me: who the token belongs to, as the server knows them now.</summary>
        public static bool TryParseMe(string body, out long userId, out string nickname, out string role)
        {
            var o = Parse(body);
            userId = (o == null ? null : Whole(o["userId"])) ?? 0;
            nickname = Text(o, "nickname");
            role = o == null ? Player : RoleOf(o);
            return userId > 0 && AccountRules.NicknameProblem(nickname) == null;
        }

        /// <summary>The server's token: "s1." then 43 characters of A-Z a-z 0-9 - _ (server/src/session.ts).</summary>
        public static bool TokenShape(string token)
        {
            if (token == null || token.Length != 46 || !token.StartsWith("s1.", StringComparison.Ordinal)) return false;
            for (var i = 3; i < token.Length; i++)
            {
                var c = token[i];
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) return false;
            }
            return true;
        }

        /// <summary>Accounts are closed on the server (no pepper set yet): not a fault, the game keeps saving on the device.</summary>
        public const string AccountsClosed = "Accounts are not open yet. Keep playing: your game saves on this device.";

        /// <summary>What the player reads after a failed request: the server's message (it says what to do) when it sent a sane one, else a sentence for the status (0 or less: no answer);
        /// a 429 without one waits for its Retry-After (<paramref name="retryAfter"/>, the header as sent).</summary>
        public static string MessageFor(long status, string body, string retryAfter = null)
        {
            if (Text(Parse(body), "error") == "accounts_closed") return AccountsClosed;   // the server has not opened accounts yet (503): always this sentence, whatever else it sent
            var message = Text(Parse(body), "message");
            if (message != null && message.Length > 0 && message.Length <= 300 && Printable(message)) return message;
            if (status <= 0) return NoAnswer;
            if (status == 429) return Wait(UploadPlan.ParseRetryAfter(retryAfter));
            if (status >= 500) return ServerTrouble;
            return Unreadable;
        }

        /// <summary>"Too many tries. Wait 2 seconds, then try again." (minutes from 120 seconds up).</summary>
        public static string Wait(int seconds) => seconds >= 120
            ? $"Too many tries. Wait {(seconds + 59) / 60} minutes, then try again."
            : $"Too many tries. Wait {seconds} second{(seconds == 1 ? "" : "s")}, then try again.";

        /// <summary>{ok, updated, revision} of a stored account save (200, 201).</summary>
        public static bool TryParseStored(string body, out long updated, out long revision)
        {
            updated = 0; revision = 0;
            var o = Parse(body);
            var u = o == null ? null : Whole(o["updated"]);
            var r = o == null ? null : Whole(o["revision"]);
            if (u == null || r == null || u <= 0 || r <= 0) return false;
            updated = u.Value; revision = r.Value;
            return true;
        }

        internal static Json Parse(string body, int most = MaxAnswer)
        {
            if (string.IsNullOrEmpty(body) || body.Length > most) return null;
            try
            {
                var o = Json.Parse(body, maxLength: most);
                return o.Kind == JsonKind.Object ? o : null;
            }
            catch (FormatException) { return null; }
        }

        internal static string Text(Json o, string key)
        {
            var v = o?[key];
            return v != null && v.Kind == JsonKind.String ? v.AsString() : null;
        }

        /// <summary>A whole number of at most 15 digits (the server's numbers are JavaScript's safe whole numbers), 0 or more; null when it is not one.</summary>
        internal static long? Whole(Json v)
        {
            if (v == null || v.Kind != JsonKind.Number) return null;
            var s = v.ToString();
            return s.Length <= 15 && long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (long?)null;
        }

        static bool Printable(string s)
        {
            foreach (var c in s) if (c < ' ' || c == (char)0x7f) return false;
            return true;
        }
    }
}
