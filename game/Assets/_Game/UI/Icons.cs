using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The menu pictures of design/hud.js ICONS: 24 × 24, one colour, [lines, inside], one base-36 number per row, the lowest bit the left pixel.
    /// Lines are drawn solid, the inside at 30%. Pixel Icon Library by HackerNoon, CC BY 4.0 (docs/credits.md); the ship, the flask and the person are our own.
    /// A new icon is added here in the same form (docs/design-system.md → Parts).</summary>
    public static class Icons
    {
        public const int Size = 24;
        /// <summary>How see-through the inside of an icon is: 30% on the design doc's canvas, which blends the colours as they are written (gamma). The project draws in linear colour,
        /// where 30% white over the dark plate shows twice as bright, so there 10% gives the same grey (worked out for white over the plate's fill, #0e1424).</summary>
        public static float SoftAlpha => QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.1f : 0.3f;
        public static readonly string[] Ids = { "Fit", "Settings", "Missions", "Achievements", "Trade", "Garage", "Account", "Lab" };

        static string[] Source(string id) => id switch
        {
            "Fit" => new[] { "0 0 0 2pz4 1czk ohs ohs nrpc 10etc 18nwg 18bnk 16800 mfeo b7pc c80 640 320 1j0 rg dq 70 3g g 0", "0 0 0 0 0 0 0 35s 35s 9hc m4g 2pz4 1kw sg e8 74 3k 1s w g 0 0 0 0" },   // a wrench: a placeholder until the user picks the final icon (his proposals page)
            "Settings" => new[] { "0 buo buo 8zmo m580 ztso xpnc h6pc hjqo ys60 4ffri 3syo6 3syo6 4ffri ys60 hjqo h6pc xpnc ztso m580 8zmo buo buo 0", "0 0 0 4qo buo 94dc b8io 5adc 4xc0 a600 kcxc 16u0o 16u0o kcxc a600 4xc0 5adc b8io 94dc buo 4qo 0 0 0" },   // the gear (it was the Fit icon until 2026-12-12)
            "Missions" => new[] { "0 0 0 0 18y60 4zsou 4ok66 47pdi 3za06 3v2di 3syo6 3rx1i 3reo6 3r6di 3qz9i 3quiu 3quiu 3quiu 4zsou 2hwcc 0 0 0 0", "0 0 0 0 0 0 b8io s3bc 10ioo 14qbc 16u0o 17vnc 18e0o 18mbc 18tfc 18y60 18y60 18y60 0 0 0 0 0 0" },
            "Achievements" => new[] { "0 0 5m80 5m80 4yebi 4yebi 40oo6 3v2di 3v2di 20cjw 1xjf0 ztso hxdc awo0 5m80 ow0 4qo 4qo 4qo 2t1c 2t1c 2t1c 0 0", "0 0 0 0 1edc 1edc z40o 14qbc 14qbc hjsg kcxc 94dc 4jpc buo 0 0 0 0 0 0 0 0 0 0" },
            "Trade" => new[] { "0 5kow mgow 2cbk0 4dbwg 4dbls 4u9j4 4uvp4 3tkji 3sydi 4qo06 4ra66 3tnni 3t1hi 4qo06 29dtq 2t4u 26yu 23uu 23uu 2q0u pa0 340 0", "0 0 0 0 0 0 0 0 340 pa0 pa0 340 0 m60 pa0 340 0 m60 pa0 pa0 340 0 0 0" },
            "Garage" => new[] { "0 4qo 740 d1c d1c phc u80 wlc wlc u80 245c 3io0 6bs0 by1c n6ko 19nno 1i350 1mavo 1w4r0 1edc d1c ow0 0 0", "0 0 4qo buo buo ow0 k5c hs0 hs0 k5c ow0 23k0 4wqo aj1c lrlc 188oo zt7c n5zc ow0 0 buo 0 0 0" },
            "Account" => new[] { "0 0 ow0 1edc 245c 245c 245c 245c 245c 245c 1edc ow0 0 5m80 b8io guuo guuo guuo guuo guuo mh2o mh2o 0 0", "0 0 0 0 ow0 ow0 ow0 ow0 ow0 ow0 0 0 0 0 0 5m80 5m80 5m80 5m80 5m80 0 0 0 0" },
            "Lab" => new[] { "0 1kw 6bk 1edc d1c d1c d1c d1c phc 1eo0 2t6o 5mao mh2o mh3c 19atg 18ykk 18y6c 1bxms 18y6c 18y6c 2hwcc 0 0 0", "0 0 0 0 0 0 0 0 0 0 0 0 0 mh2o 18liw 18xrs 18y60 15ypk 18y60 18y60 0 0 0 0" },
            _ => null,
        };

        static readonly Dictionary<string, Sprite> Cache = new();

        /// <summary>parseInt(s, 36) of hud.js: the digits 0-9 and a-z.</summary>
        public static int Base36(string s)
        {
            var n = 0;
            foreach (var ch in s) n = n * 36 + (ch <= '9' ? ch - '0' : ch - 'a' + 10);
            return n;
        }

        /// <summary>The 24 rows of a layer (0 = lines, 1 = inside) as numbers, bit i = pixel i from the left. Rows the list leaves out are empty.</summary>
        public static int[] Rows(string id, int layer)
        {
            var src = Source(id) ?? throw new System.ArgumentException($"no icon {id}");
            var cells = src[layer].Split(' ');
            var rows = new int[Size];
            for (var j = 0; j < Size && j < cells.Length; j++) rows[j] = Base36(cells[j]);
            return rows;
        }

        /// <summary>Top-down pixels of an icon in the colour <paramref name="ink"/>: lines opaque, inside at <paramref name="soft"/> alpha.</summary>
        public static Color32[] Pixels(string id, Color32 ink, float soft)
        {
            var px = new Color32[Size * Size];
            for (var layer = 1; layer >= 0; layer--)   // inside first, the lines over it
            {
                var rows = Rows(id, layer);
                for (var j = 0; j < Size; j++)
                    for (var i = 0; i < Size; i++)
                        if ((rows[j] >> i & 1) != 0) px[j * Size + i] = new Color32(ink.r, ink.g, ink.b, layer == 0 ? ink.a : (byte)(ink.a * soft + 0.5f));
            }
            return px;
        }

        public static Sprite Sprite(string id, float soft)
        {
            var key = id + soft;
            if (Cache.TryGetValue(key, out var cached) && cached) return cached;
            return Cache[key] = Frames.Make(Pixels(id, Palette.Text, soft), Size, Size, Vector4.zero);
        }
    }
}
