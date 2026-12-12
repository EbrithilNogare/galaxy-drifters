using System;
using System.Text;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>The checks of the Account screen's fields before anything is sent: the server's own rules (server/src/password.ts; docs/security.md → Accounts and passwords), so the player
    /// hears at once what the server would say. Each returns null when the input is fine, else the message to show under the fields (the server's words where it has them). The server checks again.</summary>
    public static class AccountRules
    {
        public const int NicknameMin = 3, NicknameMax = 20, PasswordMin = 12, PasswordMax = 128;

        public const string BadNickname = "A nickname has 3 to 20 characters: letters A-Z, digits, _ and -. Pick another.";
        public const string BadPassword = "A password has 12 to 128 characters; any letters, digits, spaces or symbols. A short sentence works well.";
        public const string NoPassword = "Type your password.";
        public const string Differ = "The two new passwords differ. Type the same one twice.";

        /// <summary>A character a nickname may hold: A-Z a-z 0-9 _ -.</summary>
        public static bool NicknameChar(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';

        public static string NicknameProblem(string nickname)
        {
            if (nickname == null || nickname.Length < NicknameMin || nickname.Length > NicknameMax) return BadNickname;
            foreach (var c in nickname) if (!NicknameChar(c)) return BadNickname;
            return null;
        }

        /// <summary>The length the server counts: code points (a pair of surrogates is one) of the NFKC form. Where the runtime cannot normalise, the text as typed (the server still decides).</summary>
        public static int PasswordLength(string password)
        {
            if (string.IsNullOrEmpty(password)) return 0;
            string normal;
            try { normal = password.Normalize(NormalizationForm.FormKC); }
            catch (Exception) { normal = password; } // any: a web build's runtime may lack the tables (ArgumentException for a lone surrogate, NotImplemented...)
            var n = 0;
            for (var i = 0; i < normal.Length; i++)
            {
                if (char.IsHighSurrogate(normal[i]) && i + 1 < normal.Length && char.IsLowSurrogate(normal[i + 1])) i++;
                n++;
            }
            return n;
        }

        /// <summary>The rule for a new password: 12 to 128 characters after NFKC, nothing else.</summary>
        public static string NewPasswordProblem(string password)
        {
            var n = PasswordLength(password);
            return n < PasswordMin || n > PasswordMax ? BadPassword : null;
        }

        public static string SignInProblem(string nickname, string password) =>
            NicknameProblem(nickname) ?? (string.IsNullOrEmpty(password) ? NoPassword : null);

        public static string NewAccountProblem(string nickname, string password, string again) =>
            NicknameProblem(nickname) ?? NewPasswordProblem(password) ?? (password != again ? Differ : null);

        public static string ChangeProblem(string current, string next, string again) =>
            (string.IsNullOrEmpty(current) ? NoPassword : null) ?? NewPasswordProblem(next) ?? (next != again ? Differ : null);

        public static string DeleteProblem(string password) => string.IsNullOrEmpty(password) ? NoPassword : null;

        /// <summary>Days a token surely still has after the server accepted it: the server renews it to 90 days whenever fewer than 80 are left (server/src/session.ts).</summary>
        public const int TokenDaysAfterUse = 80;

        /// <summary>When this device forgets the token, after the server accepted it at <paramref name="nowMs"/>: never earlier than before, and at least 80 days on, so a player who keeps
        /// playing is never signed out by this device's clock while the server still knows the token.</summary>
        public static long ExpiryAfterUse(long expiresMs, long nowMs)
        {
            var kept = nowMs + TokenDaysAfterUse * 86_400_000L;
            return kept > expiresMs ? kept : expiresMs;
        }

        /// <summary>Breaks a message into lines of at most <paramref name="width"/> characters at spaces (a longer word is cut); at most <paramref name="maxLines"/>, the last one ends in "..." when text was left over.</summary>
        public static string[] Wrap(string text, int width, int maxLines)
        {
            if (string.IsNullOrEmpty(text) || width < 4 || maxLines < 1) return new string[0];
            var lines = new System.Collections.Generic.List<string>();
            var line = new StringBuilder();
            foreach (var raw in text.Split(' '))
            {
                var word = raw;
                while (word.Length > width) { Flush(lines, line); lines.Add(word.Substring(0, width)); word = word.Substring(width); }
                if (word.Length == 0) continue;
                if (line.Length > 0 && line.Length + 1 + word.Length > width) Flush(lines, line);
                if (line.Length > 0) line.Append(' ');
                line.Append(word);
            }
            Flush(lines, line);
            if (lines.Count <= maxLines) return lines.ToArray();
            var kept = lines.GetRange(0, maxLines);
            var last = kept[maxLines - 1];
            kept[maxLines - 1] = (last.Length > width - 3 ? last.Substring(0, width - 3) : last) + "...";
            return kept.ToArray();
        }

        static void Flush(System.Collections.Generic.List<string> lines, StringBuilder line)
        {
            if (line.Length == 0) return;
            lines.Add(line.ToString());
            line.Clear();
        }
    }
}
