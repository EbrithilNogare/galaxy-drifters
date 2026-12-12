using System;
using System.Collections.Generic;

namespace GD.Core.Saving
{
    /// <summary>The device key of the guest save (docs/security.md → Guest saves): 32 random bytes written as base64url without padding, 43 characters. <see cref="IsValid"/> is the server's rule
    /// (server/src/save.ts checkKey), so a key the game keeps is never one the server answers 400 to.</summary>
    public static class DeviceKey
    {
        public const int Bytes = 32;

        /// <summary>base64url, no padding, of exactly <see cref="Bytes"/> bytes.</summary>
        public static string Encode(byte[] bytes)
        {
            if (bytes == null || bytes.Length != Bytes) throw new ArgumentException($"a device key is {Bytes} bytes");
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>The server's check: 43 to 128 characters of A-Z a-z 0-9 - _, a key of hex digits only has 64, and at least 10 different characters.</summary>
        public static bool IsValid(string key)
        {
            if (key == null || key.Length < 43 || key.Length > 128) return false;
            var hex = true;
            var distinct = new HashSet<char>();
            foreach (var c in key)
            {
                var digit = c >= '0' && c <= '9';
                if (!(digit || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '-' || c == '_')) return false;
                if (!(digit || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) hex = false;
                distinct.Add(c);
            }
            if (hex && key.Length < 64) return false;
            return distinct.Count >= 10;
        }
    }
}
