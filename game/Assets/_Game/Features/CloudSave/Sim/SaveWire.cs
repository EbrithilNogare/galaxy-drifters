using System;
using System.Globalization;
using System.Text;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>The save as it crosses the wire: the bytes of a PUT and of a GET, and the answers' numbers. Pure functions; the View only moves the bytes.</summary>
    public static class SaveWire
    {
        /// <summary>The bytes to send (UTF-8, no byte order mark); null when the text is empty or over <see cref="Save.MaxBytes"/> (the server would answer 413).</summary>
        public static byte[] Encode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text.Length > Save.MaxBytes) return null;   // a character is at least one byte
            var bytes = new UTF8Encoding(false).GetBytes(text);
            return bytes.Length > Save.MaxBytes ? null : bytes;
        }

        /// <summary>The save text of the server's bytes, or false when they are not valid UTF-8, are over <see cref="Save.MaxBytes"/> or are not a save this game reads (<see cref="Save.Read"/>).</summary>
        public static bool TryDecode(byte[] bytes, SaveRules rules, out string text)
        {
            text = null;
            if (bytes == null || bytes.Length == 0 || bytes.Length > Save.MaxBytes) return false;
            string decoded;
            try { decoded = new UTF8Encoding(false, true).GetString(bytes); }
            catch (ArgumentException) { return false; }   // the invalid-bytes exception is an ArgumentException
            if (decoded.Length > 0 && decoded[0] == '﻿') return false;
            try { Save.Read(decoded, rules); }
            catch (FormatException) { return false; }
            text = decoded;
            return true;
        }

        /// <summary>The format version of a save text (X-Save-Version), or -1 when it has none.</summary>
        public static int VersionOf(string text)
        {
            try { return Json.Parse(text, maxLength: Save.MaxBytes).Need("v").AsInt(); }
            catch (FormatException) { return -1; }
        }

        /// <summary><c>updated</c> (server time, ms: too big for the JSON tree's int) of the body of a 200 or 201, or null when it is not there.</summary>
        public static long? ParseUpdated(string body)
        {
            try
            {
                var number = Json.Parse(body ?? "", maxLength: 4096).Need("updated");
                return number.Kind == JsonKind.Number ? ParseLong(number.ToString()) : null;
            }
            catch (FormatException) { return null; }
        }

        /// <summary>A whole number of milliseconds from a header (X-Updated) or the text of a JSON number; null when it is anything else.</summary>
        public static long? ParseLong(string text) =>
            long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : (long?)null;
    }
}
