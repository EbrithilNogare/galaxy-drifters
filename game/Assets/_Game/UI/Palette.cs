using UnityEngine;

namespace GD.UI
{
    /// <summary>The colours of design/hud.js and docs/design-system.md → Colours. A colour of the GUI is named here, not typed twice.</summary>
    public static class Palette
    {
        public static Color32 Hex(string html)
        {
            var s = html.TrimStart('#');
            var v = System.Convert.ToUInt32(s, 16);
            return s.Length == 8 ? new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v) : new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        }

        public static readonly Color32 Outline = Hex("#07070c");   // hud.js K: every outline and every text rim
        public static readonly Color32 Text = Hex("#e9eef7"), Normal = Hex("#dfe6f3"), Menu = Hex("#c9d2e2"), Dim = Hex("#8fa3c2"), White = Hex("#ffffff");
        public static readonly Color32 Gold = Hex("#ffc23d"), GoldText = Hex("#ffe09a"), Chosen = Hex("#ffb45f"), ChosenText = Hex("#ffd9a8");
        /// <summary>Lode (the currency, a purple crystal) and Antimatter (the premium currency, a cold cyan ring): plate colour, text colour, and the dark rim of the icon.</summary>
        public static readonly Color32 Lode = Hex("#c070ff"), LodeText = Hex("#e3c2ff"), LodeRim = Hex("#4e2380");
        public static readonly Color32 Antimatter = Hex("#5fe8e0"), AntimatterText = Hex("#b8fffa"), AntimatterRim = Hex("#14605c");
        public static readonly Color32 Good = Hex("#3fd6a8"), Bad = Hex("#ff8d84");
        public static readonly Color32 Space = Hex("#07080b");     // docs/design/06-art-style.md

        /// <summary>Dark, middle and light colour of a bar: hp, shield, cargo, xp. Always these.</summary>
        public static (Color32 lo, Color32 mid, Color32 hi) Of(BarKind kind) => kind switch
        {
            BarKind.Hp => (Hex("#5c1622"), Hex("#d23c46"), Hex("#ff8d84")),
            BarKind.Shield => (Hex("#123a63"), Hex("#2b86d8"), Hex("#8cd2ff")),
            BarKind.Cargo => (Hex("#573a12"), Hex("#cf8d2a"), Hex("#ffd07a")),
            _ => (Hex("#3a1f63"), Hex("#9157d8"), Hex("#cfa6ff")),
        };
    }

    public enum BarKind { Hp, Shield, Cargo, Xp }
}
