using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Data;

namespace GD.Core.Sim
{
    static partial class SaveSteps
    {
        /// <summary>Version 24: the Prism Plate (letter L) has one level, its M3, and a ship carries one. Every plate owned or fitted becomes that one; a fitting with two or more keeps the first, the others are only taken off
        /// (they are still owned), and the pilot gets the difference in price for each M4 plate, which cost more. Frozen: the letter and the prices of version 23 (an M4 2250000 Lode against 250000 for an M3) are written here.
        /// What is no fitting, no stock or no pilot is left for the reader to refuse.</summary>
        public static void V23ToV24(Json save)
        {
            if (save["setups"] is { Kind: JsonKind.Array } setups)
                foreach (var s in setups.Items)
                {
                    if (s.Kind != JsonKind.Object || s["fit"] is not { Kind: JsonKind.String } fit || fit.AsString().Length % 4 != 0) continue;
                    var text = fit.AsString();
                    var kept = new System.Text.StringBuilder(text.Length);
                    var fitted = false;
                    for (var i = 0; i < text.Length; i += 4)   // kind, mark and two digits of the cell, which may be an l as well
                    {
                        if (text[i] != 'L' && text[i] != 'l') { kept.Append(text, i, 4); continue; }
                        if (!fitted) kept.Append(text[i]).Append('3').Append(text, i + 2, 2);
                        fitted = true;
                    }
                    s.Set("fit", Json.Of(kept.ToString()));
                }
            if (save["stock"] is not { Kind: JsonKind.String } stock) return;
            var owned = new List<string>(stock.AsString().Split(' '));
            var seen = new HashSet<char>();
            long plates = 0, paid = 0;
            var at = -1;
            for (var i = 0; i < owned.Count; i++)
            {
                var entry = owned[i];
                if (!entry.StartsWith("L", StringComparison.Ordinal)) continue;
                if (entry.Length < 3 || entry[1] < '1' || entry[1] > '4' || entry[2] == '0' || !seen.Add(entry[1])
                    || !int.TryParse(entry.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count > 10_000_000) return;
                plates += count;
                if (entry[1] == '4') paid += count * (2_250_000L - 250_000L);
                if (at < 0) at = i; else owned.RemoveAt(i--);
            }
            if (at < 0) return;
            owned[at] = "L3" + Math.Min(plates, 10_000_000).ToString(CultureInfo.InvariantCulture);
            save.Set("stock", Json.Of(string.Join(" ", owned)));
            if (paid > 0 && save["pilot"] is { Kind: JsonKind.Object } pilot && pilot["lode"] is { Kind: JsonKind.Number } lode)
                pilot.Set("lode", Json.Of((int)Math.Min(lode.AsInt() + paid, 1_000_000_000)));
        }
    }
}
