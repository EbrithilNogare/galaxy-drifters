using UnityEngine;

namespace GD.UI
{
    /// <summary>The colours of docs/design-system.md → Colours. A colour of the GUI is named here, not typed twice.</summary>
    public static class Palette
    {
        public static Color32 Hex(string html)
        {
            var s = html.TrimStart('#');
            var v = System.Convert.ToUInt32(s, 16);
            return s.Length == 8 ? new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v) : new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
        }

        /// <summary>The colour with another alpha (0 to 1).</summary>
        public static Color32 A(Color32 c, float alpha) => new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255));

        /// <summary>The hologram light: every edge, line and lit part of the GUI. <see cref="Ink"/> is the pale cyan of icons and of light text on glass.</summary>
        public static readonly Color32 Holo = Hex("#5fe0ff"), Ink = Hex("#d6f8ff"), Glass = Hex("#06161e");
        /// <summary>Docked: the keys of the station's own screens (Trade, Garage) and the "docked" line.</summary>
        public static readonly Color32 Amber = Hex("#ffb347"), AmberInk = Hex("#ffe2b8");
        public static readonly Color32 Text = Hex("#e8edf5"), Normal = Hex("#d3dbe8"), Menu = Hex("#bfe9f5"), Dim = Hex("#8a9ab3"), White = Hex("#ffffff");
        /// <summary>Labels on glass: the hologram's own colour, dimmed.</summary>
        public static readonly Color32 Label = Hex("#8fd3e6");
        public static readonly Color32 Gold = Hex("#ffc83d"), GoldText = Hex("#ffe09a");
        /// <summary>Orange: a message to you, or what you aimed at (the ore tap's corners, a module held over a slot).</summary>
        public static readonly Color32 Chosen = Hex("#ff9f3a"), ChosenText = Hex("#ffd2a8");
        /// <summary>Lode (the currency, a purple crystal) and Antimatter (the premium currency, a cold cyan ring): colour and text colour.</summary>
        public static readonly Color32 Lode = Hex("#c070ff"), LodeText = Hex("#dcc6ff");
        public static readonly Color32 Antimatter = Hex("#5fe8e0"), AntimatterText = Hex("#b8fffa");
        public static readonly Color32 Good = Hex("#3fd6a8"), Bad = Hex("#ff7a70");
        /// <summary>Green: a friendly ship (your own, a friendly pilot): its marker, its name tag, its dot on the maps (decisions 2026-12-13, 2026-12-14).</summary>
        public static readonly Color32 Ally = Hex("#5fe08a");
        public static readonly Color32 Space = Hex("#07080b");     // docs/design/06-art-style.md
        /// <summary>A pilot who is neither angry nor friendly: grey.</summary>
        public static readonly Color32 Neutral = Hex("#aab4c4");

        /// <summary>The colour of a ship's dot on both maps (HUD minimap, Map screen): angry orange, friendly green, otherwise grey. Angry wins.</summary>
        public static Color32 DotOf(bool angry, bool friendly) => angry ? Chosen : friendly ? Ally : Neutral;

        /// <summary>The colour of a bar: hp, shield, cargo, xp, energy (the battery). Always these.</summary>
        public static Color32 Of(BarKind kind) => kind switch
        {
            BarKind.Hp => Hex("#ff5a4f"),
            BarKind.Shield => Hex("#4aa8ff"),
            BarKind.Cargo => Hex("#ff9a2e"),
            BarKind.Energy => Hex("#ffd23f"),
            _ => Hex("#9a72ff"),
        };
    }

    public enum BarKind { Hp, Shield, Cargo, Xp, Energy }
}
