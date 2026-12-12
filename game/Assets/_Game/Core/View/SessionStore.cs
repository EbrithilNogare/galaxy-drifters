using System;
using System.Security.Cryptography;
using GD.Core.Saving;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The only place that keeps a key or a token on the device (docs/security.md → Guest saves; tools/guard.js refuses a secret in PlayerPrefs anywhere else). Today the guest save's device key:
    /// 32 random bytes from the system's cryptographic generator, made once, written base64url without padding (43 characters, the server's rule: <see cref="DeviceKey"/>). PlayerPrefs on the web is IndexedDB
    /// of the page's origin, not localStorage. The key is never logged and never part of a message: whoever has it can read and write this device's cloud save.</summary>
    public static class SessionStore
    {
        const string Name = "gd.device.key";

        static string cached;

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
    }
}
