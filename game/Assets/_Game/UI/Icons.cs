using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The GUI's icons (docs/design-system.md → Parts): flat lines 2 units wide on a 24-unit grid with round ends, at most one filled detail, drawn white and tinted by the
    /// Image that shows them (<see cref="VectorArt"/>). Our own drawings (design/proposals.html, round 2: the menu row in the new style; Fit is "Hull plan"). The two currencies keep their
    /// own colours: Lode a purple crystal, Antimatter a cyan ring with a bright core. A new icon is one more line here.</summary>
    public static class Icons
    {
        public const int Size = 24;
        /// <summary>Texels of an icon's texture: four a unit, so a phone's large keys still get one texel a pixel.</summary>
        public const int Texels = Size * Frames.TexelsPerUnit;
        const float Line = 2f;

        public static readonly string[] Ids = { "Key normal", "Key boost1", "Key boost2", "Key boost3", "Key dark", "Key leech", "Key cell", "Unlock", "Arrow", "Threat", "Bigger", "Skull", "Grid", "Ring", "Flag", "Book", "Turn", "Rim", "Clock", "Sell", "Buy", "Cloak", "Bell", "Moon", "Speech", "Radar", "Fit", "Lab", "Missions", "Map", "Settings", "Trade", "Garage", "Achievements", "Account", "Graphics", "Debug", "Close", "Left", "Right", "Cargo", "Cell", "Lock", "Chevron", "Lode", "Antimatter", "Hp", "Shield", "Energy", "Power", "Regen", "Speed", "Laser", "Engine", "Star", "Ore", "Check", "Jump", "Stop", "Collect", "Deliver", "Hunt", "Find", "Dock", "Help", "Mouse", "Finger" };

        static VectorLayer[] Source(string id, float line = Line)
        {
            var w = new Color32(255, 255, 255, 255);
            VectorLayer S(string d) => new VectorLayer(d, w, line);
            VectorLayer F(string d) => new VectorLayer(d, w);
            return id switch
            {
                "Fit" => new[] { S("M12 2l3 5.5v4.5l6 5v3h-6.5l-1 2h-3l-1-2H3v-3l6-5V7.5zM10 9h4v5h-4zM12 9v5M10 11.5h4") },   // Hull plan: your ship from above, its grid inside
                "Lab" => new[] { S("M9 3h6M10 3v6.5L4.6 18.8A1.6 1.6 0 0 0 6 21h12a1.6 1.6 0 0 0 1.4-2.2L14 9.5V3"), F("M7.6 15h8.8l2 4.2a.8.8 0 0 1-.7 1H6.3a.8.8 0 0 1-.7-1z") },
                "Missions" => new[] { S("M8.5 3.5h7v3h-7zM6.5 5H5v16h14V5h-1.5M8.5 12.5l2.3 2.3 4.7-4.8M8.5 17.5h7") },
                "Map" => new[] { S("M3 12a9 4 0 1 0 18 0a9 4 0 1 0-18 0"), F("M14.6 12a2.6 2.6 0 1 1-5.2 0a2.6 2.6 0 1 1 5.2 0M21.4 10a1.6 1.6 0 1 1-3.2 0a1.6 1.6 0 1 1 3.2 0") },
                "Settings" => new[] { S("M18.08 9.99L20.43 10.3L20.43 13.7L18.08 14.01L18.38 12.46L16.84 16.18L17.72 14.87L19.16 16.76L16.76 19.16L14.87 17.72L16.18 16.84L12.46 18.38L14.01 18.08L13.7 20.43L10.3 20.43L9.99 18.08L11.54 18.38L7.82 16.84L9.13 17.72L7.24 19.16L4.84 16.76L6.28 14.87L7.16 16.18L5.62 12.46L5.92 14.01L3.57 13.7L3.57 10.3L5.92 9.99L5.62 11.54L7.16 7.82L6.28 9.13L4.84 7.24L7.24 4.84L9.13 6.28L7.82 7.16L11.54 5.62L9.99 5.92L10.3 3.57L13.7 3.57L14.01 5.92L12.46 5.62L16.18 7.16L14.87 6.28L16.76 4.84L19.16 7.24L17.72 9.13L16.84 7.82L18.38 11.54Z M15.2 12a3.2 3.2 0 1 0 -6.4 0a3.2 3.2 0 1 0 6.4 0") },
                "Trade" => new[] { S("M4 8.5h15l-3.5-3.5M20 15.5H5l3.5 3.5") },
                "Garage" => new[] { S("M2.5 20.5V10L12 4.5l9.5 5.5v10.5M6.5 20.5v-7h11v7"), F("M12 14.5l2.4 5h-4.8z") },
                "Achievements" => new[] { S("M12 14.5a5 5 0 1 0 0-10a5 5 0 1 0 0 10M8.8 13.4L7.2 21l4.8-2.6 4.8 2.6-1.6-7.6"), F("M12 7.2l.9 1.9 2 .2-1.5 1.4.4 2-1.8-1-1.8 1 .4-2-1.5-1.4 2-.2z") },
                "Account" => new[] { S("M12 11.5a4 4 0 1 0 0-8a4 4 0 1 0 0 8M4.5 20.5C4.5 16.5 7.9 14 12 14C16.1 14 19.5 16.5 19.5 20.5") },
                "Graphics" => new[] { S("M3 4.5h18v12H3zM9 20.5h6M12 16.5v4") },
                "Debug" => new[] { S("M8 9h8v7a4 4 0 0 1-8 0zM9.5 9V7.5a2.5 2.5 0 0 1 5 0V9M8 12.5H4M16 12.5h4M8 16l-3 2M16 16l3 2M8 9.5L5 7.5M16 9.5l3-2") },
                "Close" => new[] { S("M6 6l12 12M18 6L6 18") },
                "Left" => new[] { S("M15 4.5l-7.5 7.5 7.5 7.5") },
                "Right" => new[] { S("M9 4.5l7.5 7.5-7.5 7.5") },
                "Cargo" => new[] { S("M4 8l8-4 8 4v8.5l-8 4-8-4zM4 8l8 4 8-4M12 12v8.5") },
                "Cell" => new[] { S("M7 5.5h10v15H7zM10 3h4v2.5M10 13h4M12 11v4") },
                "Lock" => new[] { S("M6.5 11h11v9.5h-11zM8.5 11V8a3.5 3.5 0 0 1 7 0v3") },
                "Unlock" => new[] { S("M6.5 11h11v9.5h-11zM8.5 11V7a3.5 3.5 0 0 1 6.8-1.2") },
                // the keys of a fight, "Key " and the id in data/keys.json: one arrow more for each stronger shot, the dark one through a violet ring, light that turns round and comes back, a shield that fills
                "Key normal" => new[] { S("M3.5 12h17M15.5 7l5 5-5 5") },
                "Key boost1" => new[] { S("M3.5 7.5h17M16.5 3.5l4 4-4 4M3.5 16.5h17M16.5 12.5l4 4-4 4") },
                "Key boost2" => new[] { S("M2.5 5h15.5M15 2l3 3-3 3M6 12h15.5M18.5 9l3 3-3 3M2.5 19h15.5M15 16l3 3-3 3") },
                "Key boost3" => new[] { S("M2.5 3.5h14M14.5 1.5l2 2-2 2M7 9.2h14.5M19.5 7.2l2 2-2 2M2.5 14.8h14M14.5 12.8l2 2-2 2M7 20.5h14.5M19.5 18.5l2 2-2 2") },
                "Key dark" => new[] { new VectorLayer("M12 4.5a7.5 7.5 0 1 0 0 15a7.5 7.5 0 1 0 0-15", Palette.Hex("#a95cff"), Line), new VectorLayer("M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6", Palette.Hex("#6a2bd0")), new VectorLayer("M2 12h20M18 8l4 4-4 4", Palette.Hex("#f0e2ff"), Line) },
                "Key leech" => new[] { S("M9 5h6a5 5 0 0 1 0 10H4.5M8.5 10.5L4 15l4.5 4.5"), F("M7 5a2.4 2.4 0 1 1-4.8 0a2.4 2.4 0 1 1 4.8 0") },
                "Key cell" => new[] { S("M12 3l7.5 3v5.5c0 4.5-3 7.8-7.5 9.5-4.5-1.7-7.5-5-7.5-9.5V6zM12 8v7.5M8.2 11.7h7.6") },
                "Chevron" => new[] { new VectorLayer("M4 7.5l8 8 8-8", w, 4f) },   // a rank mark (the level's grade)
                "Hp" => new[] { S("M9 3.5h6v5.5h5.5v6H15v5.5H9V15H3.5V9H9z") },   // HP: a cross (round 3 bars: the icons the user picked)
                "Shield" => new[] { S("M12 3l7.5 3v5.5c0 4.5-3 7.8-7.5 9.5-4.5-1.7-7.5-5-7.5-9.5V6z") },
                "Energy" => new[] { S("M13.5 2.5L5.5 13.5h6l-1.5 8 8.5-11.5h-6z") },   // the battery: a bolt
                "Power" => new[] { S("M12 3v8M7.2 6.2a7.5 7.5 0 1 0 9.6 0") },
                "Regen" => new[] { S("M19.5 12a7.5 7.5 0 1 1-2.2-5.3M19.5 4v5h-5") },
                "Speed" => new[] { S("M3 16a9 9 0 0 1 18 0M12 16l5-6") },
                "Laser" => new[] { S("M4 20L14 10M14 10l2-6 4 4-6 2M17 7l3-3") },
                "Engine" => new[] { S("M8 3h8l2 9H6zM9 12l-2 9h10l-2-9") },
                "Star" => new[] { F("M12 2.5l2.8 6 6.5.7-4.9 4.4 1.4 6.4L12 16.7 6.2 20l1.4-6.4-4.9-4.4 6.5-.7z") },   // a step of a rank (filled)
                "Check" => new[] { S("M5 12.8l4.6 4.7L19 7") },   // a day taken (the daily reward)
                "Jump" => new[] { S("M5 12h14M13.5 6.5l5.5 5.5-5.5 5.5") },   // an arrow east, centred: the jump key turns it toward the neighbour
                "Stop" => new[] { S("M7.5 7.5h9v9h-9z") },   // stop a charge
                "Collect" => new[] { S("M12 3.5v10M7.5 9.5l4.5 4.5 4.5-4.5M4.5 15.5v5h15v-5") },   // an order's kinds (the Map's flags): an arrow down into a tray
                "Turn" => new[] { S("M5 20C5 11 9 7 18 7M13.5 2.5L18.5 7 13.5 11.5") },
                "Rim" => new[] { S("M12 4l8.5 15h-17zM12 10v4M12 16.2v.6") },
                "Clock" => new[] { S("M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 1 0 0-17M12 7.5V12l3 2") },
                "Sell" => new[] { S("M12 20V5M6 11l6-6 6 6") },
                "Buy" => new[] { S("M12 4v15M6 13l6 6 6-6") },
                "Bell" => new[] { S("M5 17.5h14c-1.8-1.6-2.2-3.4-2.2-7a4.8 4.8 0 0 0-9.6 0c0 3.6-.4 5.4-2.2 7zM12 5.7V3.5M10 20.5h4") },
                "Cloak" => new[] { S("M3 12C7 6 17 6 21 12C17 18 7 18 3 12M5 19L19 5") },
                "Threat" => new[] { F("M4 4L22 12 4 20 8.5 12z") },   // toward who hunts you from outside the picture
                "Arrow" => new[] { S("M2.5 12h12"), F("M13 6.2L22 12 13 17.8z") },   // from one number to the next
                "Bigger" => new[] { S("M4 20h5v-5H4zM13 20h8V8h-8zM6.5 11V4M3.5 7l3-3 3 3") },   // a small thing and a large one
                "Skull" => new[] { S("M12 3a7.5 7.5 0 0 0-7.5 7.5c0 2.7 1.3 4.4 3 5.6V20h9v-3.9c1.7-1.2 3-2.9 3-5.6A7.5 7.5 0 0 0 12 3M9 10.5v1.6M15 10.5v1.6M10.5 20v-2.5M13.5 20v-2.5") },
                "Grid" => new[] { S("M4 4h16v16H4zM4 9.3h16M4 14.7h16M9.3 4v16M14.7 4v16") },
                "Ring" => new[] { S("M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 1 0 0-17M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6") },   // a station somebody built
                "Flag" => new[] { S("M6 21V3.5M6 4.5h12l-3 4 3 4H6") },
                "Book" => new[] { S("M4 5c3-1 6-1 8 1 2-2 5-2 8-1v14c-3-1-6-1-8 1-2-2-5-2-8-1zM12 6v14") },
                "Moon" => new[] { S("M18.5 14.5A7.5 7.5 0 1 1 10.5 4.5A6 6 0 0 0 18.5 14.5") },
                "Speech" => new[] { S("M4 5h16v11h-9l-4.5 4v-4H4z") },
                "Radar" => new[] { S("M12 19a2 2 0 1 0 0-4a2 2 0 1 0 0 4M6.5 12.5a7.5 7.5 0 0 1 11 0M3.5 9a12 12 0 0 1 17 0") },
                "Deliver" => new[] { S("M3.5 8l6-3 6 3v6.5l-6 3-6-3zM3.5 8l6 3 6-3M9.5 11v6.5M18.5 9.5l2.5 2.5-2.5 2.5") },   // a parcel and an arrow on
                "Hunt" => new[] { S("M12 5.5a6.5 6.5 0 1 0 0 13a6.5 6.5 0 1 0 0-13M12 2.5v4M12 17.5v4M2.5 12h4M17.5 12h4"), F("M13.6 12a1.6 1.6 0 1 1-3.2 0a1.6 1.6 0 1 1 3.2 0") },   // a crosshair
                "Find" => new[] { S("M10.5 4a6.5 6.5 0 1 0 0 13a6.5 6.5 0 1 0 0-13M15.3 15.3l5.2 5.2") },   // a magnifier
                "Dock" => new[] { S("M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 1 0 0-17M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6M12 3.5V9M12 15v5.5M3.5 12H9M15 12h5.5") },   // a station: a ring with its hub
                "Ore" => new[] { S("M7.5 4l7.5-1 5.5 6-1.8 8.5-8 3.5-6.7-5.5z"), F("M10.2 9.2l3.8-1.2 2.4 3.6-2.6 3.4-3.6-1.6z") },   // a rock with a bright vein: tinted by the ore's colour (the Map screen)
                "Help" => new[] { S("M8 8.5a4 4 0 1 1 5.6 3.7c-1.1.5-1.6 1.2-1.6 2.3v.7M12 19v.5") },   // the cheat sheet
                "Mouse" => new[] { S("M12 3a5.5 5.5 0 0 0-5.5 5.5v7a5.5 5.5 0 0 0 11 0v-7A5.5 5.5 0 0 0 12 3M6.5 10.5h11M12 3v7.5"), F("M7.6 9.4V8.3A4.3 4.3 0 0 1 11 4.2v5.2z") },   // its left key pressed
                "Finger" => new[] { S("M9.5 13V6.3a1.6 1.6 0 0 1 3.2 0v5l4.4 1a2 2 0 0 1 1.5 2.3l-.9 6.4h-6.5L6.8 15.6a1.5 1.5 0 0 1 2.3-1.9l.4.5M6.6 7.2a4.5 4.5 0 1 1 9 0") },   // a tap and its ring
                "Lode" => new[]
                {
                    new VectorLayer("M12 2.2L6.7 8.6V15.8L12 21.8z", Palette.Hex("#d9b8ff")), new VectorLayer("M12 2.2L17.3 8.6V15.8L12 21.8z", Palette.Hex("#8a4fe0")),
                    new VectorLayer("M12 2.2L9.9 9.5 12 20.1 14.1 9.5z", Palette.Hex("#f2e8ff")),
                },
                "Antimatter" => new[]
                {
                    new VectorLayer("M19 12a7 7 0 1 0-14 0a7 7 0 1 0 14 0", Palette.Antimatter, 2.4f),
                    new VectorLayer("M20.34 7.45A9.5 3 -28.65 1 1 3.66 16.55A9.5 3 -28.65 1 1 20.34 7.45", Palette.AntimatterText, 1.1f),
                    new VectorLayer("M14.2 12a2.2 2.2 0 1 0-4.4 0a2.2 2.2 0 1 0 4.4 0", w),
                },
                _ => null,
            };
        }

        /// <summary>Whether the icon keeps its own colours (the currencies, the dark shot) instead of taking the Image's.</summary>
        public static bool Coloured(string id) => id == "Lode" || id == "Antimatter" || id == "Key dark";

        static readonly Dictionary<string, Sprite> Cache = new();

        /// <summary>The icon's texels, top row first.</summary>
        public static Color32[] Pixels(string id) => Pixels(id, Texels);

        static Color32[] Pixels(string id, int texels, float line = Line) => VectorArt.Render(texels, Source(id, line) ?? throw new System.ArgumentException($"no icon {id}"));

        /// <summary>The icon drawn <paramref name="times"/> as fine and with thin lines, for one that fills a picture (the cheat sheet).</summary>
        public static Sprite Large(string id, int times)
        {
            var key = id + " x" + times;
            if (Cache.TryGetValue(key, out var cached) && cached) return cached;
            return Cache[key] = Frames.Make(Pixels(id, Texels * times, Line * .35f), Texels * times, Texels * times, Vector4.zero);
        }

        public static Sprite Sprite(string id)
        {
            if (Cache.TryGetValue(id, out var cached) && cached) return cached;
            return Cache[id] = Frames.Make(Pixels(id), Texels, Texels, Vector4.zero);
        }
    }
}
