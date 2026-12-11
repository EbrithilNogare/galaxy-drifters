using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The little picture of a module in a drawer: 10 x 10 pixels by kind of module (the design shows each module's picture), in the kind's colour, light where the pattern says 'o'.
    /// One sprite per kind and colour, made once, never filtered.</summary>
    static class ModuleArt
    {
        const int Size = 10;
        static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        static string Pattern(string category) => category switch
        {
            "laser" => "....oo....|....oo....|...####...|...####...|...####...|..######..|..######..|..#....#..|..#....#..|..#....#..",
            "engine" => "...####...|..######..|..######..|...####...|...####...|..######..|.########.|..o..o..o.|...o..o...|....oo....",
            "defense" => ".########.|##oooooo##|#oo####oo#|#o######o#|#o######o#|#o######o#|.#o####o#.|..#o##o#..|...#oo#...|....##....",
            "power" => "......oo..|.....oo...|....oo....|...oo.....|..#####...|.....##...|....##....|...##.....|..##......|..#.......",
            "cargo" => "..........|.########.|.#oooooo#.|.########.|.#o####o#.|.#o####o#.|.#o####o#.|.#oooooo#.|.########.|..........",
            _ => "...####...|...####...|...####...|##########|##########|...####...|...####...|...####...|..........|..........",
        };

        public static Sprite Of(string category, Color32 colour)
        {
            var key = category + colour.r + "," + colour.g + "," + colour.b;
            if (Made.TryGetValue(key, out var made) && made) return made;
            var rows = Pattern(category).Split('|');
            var pixels = new Color32[Size * Size];
            var light = Color32.Lerp(colour, new Color32(255, 255, 255, 255), 0.6f);
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var c = rows[y][x];
                    pixels[(Size - 1 - y) * Size + x] = c == '#' ? colour : c == 'o' ? light : new Color32(0, 0, 0, 0);
                }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Module " + category };
            texture.SetPixels32(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            return Made[key] = sprite;
        }
    }
}
