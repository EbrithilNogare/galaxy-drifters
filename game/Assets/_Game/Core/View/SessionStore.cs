using System;
using System.Globalization;
using System.Security.Cryptography;
using GD.Core.Saving;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The only place that keeps a key or a token on the device (docs/security.md → Guest saves, Sessions; tools/guard.js refuses a secret in PlayerPrefs anywhere else). PlayerPrefs on the web is IndexedDB
    /// of the page's origin, not localStorage. Nothing here is ever logged or part of a message: whoever has the key can read and write this device's guest save, whoever has the token the account's.
    /// <list type="bullet">
    /// <item>The guest save's device key: 32 random bytes from the system's cryptographic generator, made once, written base64url without padding (43 characters, the server's rule: <see cref="DeviceKey"/>).</item>
    /// <item>The sign-in (CloudSave's account): the token, when it ends, the user id, the nickname and the role. Cleared on sign-out, when the server says signed out (401) and when it has expired.
    /// Where there is no device save (the Editor and its tests: <see cref="DeviceSave.Enabled"/>) the sign-in lives in memory only, so no test run sees another's.</item>
    /// </list></summary>
    public static class SessionStore
    {
        const string Name = "gd.device.key";
        const string TokenName = "gd.account.token", ExpiresName = "gd.account.expires", UserName = "gd.account.user", NicknameName = "gd.account.nickname", RoleName = "gd.account.role";

        /// <summary>The roles as the server writes them (server/src/admin.ts); a role this game does not know is kept and opens nothing.</summary>
        public const string PlayerRole = "player", AdminRole = "admin";

        static string cached;
        static bool signInLoaded;
        static string token, nickname, role;
        static long userId, expiresMs;

        /// <summary>The device key; made and kept the first time. Null when the system cannot make one (the game then goes without the cloud save).</summary>
        public static string GetOrCreateDeviceKey()
        {
            if (cached != null) return cached;
            var kept = PlayerPrefs.GetString(Name, "");
            if (DeviceKey.IsValid(kept)) return cached = kept;
            try
            {
                var bytes = new byte[DeviceKey.Bytes];
                using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
                var made = DeviceKey.Encode(bytes);
                PlayerPrefs.SetString(Name, made);
                PlayerPrefs.Save();
                return cached = made;
            }
            catch (Exception) // any: IL2CPP and WebGL may throw types nobody lists (DllNotFoundException, ...); no key means no cloud save and the game goes on
            {
                Debug.LogWarning("no device key: the system has no random generator, the cloud save is off"); // not the exception: nothing here is worth leaking
                return null;
            }
        }

        /// <summary>The sign-in token, or null when signed out. An expired one is cleared here (the device clock decides; the server says 401 if it disagrees).</summary>
        public static string Token
        {
            get
            {
                LoadSignIn();
                if (token != null && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= expiresMs) SignOut();
                return token;
            }
        }

        public static bool SignedIn => Token != null;

        /// <summary>The nickname as the server keeps it; null when signed out.</summary>
        public static string Nickname => SignedIn ? nickname : null;

        /// <summary>The account's number; 0 when signed out.</summary>
        public static long UserId => SignedIn ? userId : 0;

        /// <summary>The account's role as the server last said it; null when signed out. It only chooses which menus are shown: anyone can change it on their own device, so it protects nothing. The server reads the
        /// role from its database on every admin request (docs/security.md → Admins).</summary>
        public static string Role => SignedIn ? role : null;

        /// <summary>The signed-in account is an admin, so its menus are shown (<see cref="Role"/>: not a protection).</summary>
        public static bool IsAdmin => Role == AdminRole;

        /// <summary>The role changed: a sign-in, a sign-out, the end of the token, or the server's word. Handlers must be static or removed (the event is static).</summary>
        public static event Action RoleChanged;

        /// <summary>When this device forgets the token (unix ms); 0 when signed out.</summary>
        public static long ExpiresMs => SignedIn ? expiresMs : 0;

        /// <summary>Keeps a sign-in (the account's answer, already checked by CloudSave).</summary>
        public static void SignIn(string newToken, long newUserId, string newNickname, long newExpiresMs, string newRole = PlayerRole)
        {
            var was = role;
            token = newToken; userId = newUserId; nickname = newNickname; expiresMs = newExpiresMs; role = newRole; signInLoaded = true;
            if (DeviceSave.Enabled)
            {
                PlayerPrefs.SetString(TokenName, newToken);
                PlayerPrefs.SetString(ExpiresName, newExpiresMs.ToString(CultureInfo.InvariantCulture)); // PlayerPrefs has no 64-bit number
                PlayerPrefs.SetString(UserName, newUserId.ToString(CultureInfo.InvariantCulture));
                PlayerPrefs.SetString(NicknameName, newNickname);
                PlayerPrefs.SetString(RoleName, newRole);
                PlayerPrefs.Save();
            }
            if (role != was) RoleChanged?.Invoke();
        }

        /// <summary>The server's word on who is signed in (an admin may have changed the nickname or the role); nothing when signed out.</summary>
        public static void Update(string newNickname, string newRole)
        {
            if (Token == null || (newNickname == nickname && newRole == role)) return;
            SignIn(token, userId, newNickname, expiresMs, newRole);
        }

        /// <summary>The server accepted the token, so it lasts at least until <paramref name="newExpiresMs"/> (CloudSave works it out); kept only when that is more than a day later than now,
        /// so a busy player writes this at most once a day.</summary>
        public static void Extend(long newExpiresMs)
        {
            if (Token == null || newExpiresMs <= expiresMs + 86_400_000L) return;
            expiresMs = newExpiresMs;
            if (!DeviceSave.Enabled) return;
            PlayerPrefs.SetString(ExpiresName, newExpiresMs.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>Forgets the sign-in on this device (the server's session is ended by whoever calls this, if it can be).</summary>
        public static void SignOut()
        {
            var was = role;
            token = null; nickname = null; role = null; userId = 0; expiresMs = 0; signInLoaded = true;
            if (DeviceSave.Enabled)
            {
                PlayerPrefs.DeleteKey(TokenName);
                PlayerPrefs.DeleteKey(ExpiresName);
                PlayerPrefs.DeleteKey(UserName);
                PlayerPrefs.DeleteKey(NicknameName);
                PlayerPrefs.DeleteKey(RoleName);
                PlayerPrefs.Save();
            }
            if (was != null) RoleChanged?.Invoke();
        }

        static void LoadSignIn()
        {
            if (signInLoaded) return;
            signInLoaded = true;
            if (!DeviceSave.Enabled) return;
            var t = PlayerPrefs.GetString(TokenName, "");
            var n = PlayerPrefs.GetString(NicknameName, "");
            var anything = t.Length > 0 || n.Length > 0 || PlayerPrefs.HasKey(ExpiresName) || PlayerPrefs.HasKey(UserName);
            if (t.Length == 0 || n.Length == 0
                || !long.TryParse(PlayerPrefs.GetString(ExpiresName, ""), NumberStyles.None, CultureInfo.InvariantCulture, out var e)
                || !long.TryParse(PlayerPrefs.GetString(UserName, ""), NumberStyles.None, CultureInfo.InvariantCulture, out var u) || u <= 0)
            {
                if (anything) SignOut();   // half a sign-in (a write cut short, a hand edit) is no sign-in: none of it stays
                return;
            }
            token = t; nickname = n; expiresMs = e; userId = u;
            role = PlayerPrefs.GetString(RoleName, PlayerRole);   // a sign-in kept by an older build has none: a player until the server answers
        }
    }
}
