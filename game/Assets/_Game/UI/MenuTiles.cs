using UnityEngine;

namespace GD.UI
{
    /// <summary>What is drawn on the wall behind a menu screen's content (docs/design-system.md → Notched frames). The first one is the default.</summary>
    public enum MenuPattern { StarChart, Circuit, Honeycomb, Blueprint, AlienPages }

    /// <summary>The tiles of the <see cref="MenuPattern"/>s, in GUI units, drawn once by <see cref="TilePen"/> when a screen first shows them.</summary>
    public static partial class Frames
    {
        /// <summary>One tile of a menu's pattern, white on clear: it repeats without a seam in both directions (<see cref="Backdrop"/> tints and tiles it).</summary>
        public static Sprite Menu(MenuPattern pattern)
        {
            var key = "menu" + (int)pattern;
            if (Cache.TryGetValue((key, 0, default), out var cached) && cached) return cached;
            var pen = pattern switch
            {
                MenuPattern.Circuit => Circuit(),
                MenuPattern.Honeycomb => Honeycomb(),
                MenuPattern.Blueprint => Blueprint(),
                MenuPattern.AlienPages => AlienPages(),
                _ => StarChart(),
            };
            var sprite = Make(pen.Texels(), pen.Width, pen.Height, Vector4.zero);
            sprite.texture.wrapMode = TextureWrapMode.Repeat;
            return Cache[(key, 0, default)] = sprite;
        }

        /// <summary>Chart lines with ticks, a charted route, small stars.</summary>
        static TilePen StarChart()
        {
            var pen = new TilePen(120, 120);
            pen.Cross(0, 0, 4); pen.Cross(60, 60, 4);
            for (var i = 1; i < 12; i++)
            {
                float p = i * 10, r = i == 6 ? 3f : 1.4f;
                pen.Line(p, -r, p, r); pen.Line(-r, p, r, p);
            }
            pen.Line(18, 84, 36, 66); pen.Line(38, 64, 58, 86); pen.Line(60, 88, 92, 78);
            pen.Ring(17, 85, 1.7f); pen.Ring(37, 65, 1.7f); pen.Ring(59, 87, 1.7f); pen.Ring(94, 77, 1.7f);
            pen.Dot(24, 22, 1.3f); pen.Dot(74, 34, 1.3f); pen.Dot(40, 106, 1.3f);
            pen.Dot(82, 14, .8f); pen.Dot(102, 44, .8f); pen.Dot(14, 48, .8f); pen.Dot(100, 104, .8f); pen.Dot(48, 32, .8f);
            return pen;
        }

        /// <summary>Board traces with 45 degree bends, their pads, and a chip.</summary>
        static TilePen Circuit()
        {
            var pen = new TilePen(160, 112);
            void Pad(float x, float y) => pen.Ring(x, y, 2.2f);
            pen.Line(0, 16, 34, 16, 46, 28, 46, 60, 62, 76, 118, 76); Pad(120.2f, 76);
            pen.Line(0, 24, 28, 24, 38, 34, 38, 66, 56, 84, 98, 84, 110, 96, 160, 96);
            pen.Line(0, 96, 18, 96, 26, 104, 26, 112); pen.Line(26, 0, 26, 6, 36, 16);
            pen.Line(66, 0, 66, 30, 80, 44, 126, 44); Pad(128.2f, 44);
            pen.Line(74, 0, 74, 26, 84, 36, 136, 36, 144, 28, 144, 16, 160, 16);
            pen.Line(66, 112, 66, 100); Pad(66, 97.8f);
            pen.Line(74, 112, 74, 96); Pad(74, 93.8f);
            pen.Line(160, 24, 152, 24, 152, 60); Pad(152, 62.2f);
            Pad(14, 48); pen.Line(14, 50.2f, 14, 70, 22, 78); Pad(23.6f, 79.6f);
            pen.Line(92, 8, 122, 8, 122, 26, 92, 26, 92, 8);
            for (var x = 98; x <= 116; x += 6) pen.Line(x, 4, x, 8);
            pen.Line(100, 60, 136, 60); Pad(97.8f, 60); Pad(138.2f, 60);
            return pen;
        }

        /// <summary>Hexagon cells, a few with a smaller one inside.</summary>
        static TilePen Honeycomb()
        {
            const float side = 16f, across = 27.75f;   // four cells across are 111 units: whole texels, so the tile has no seam
            var pen = new TilePen(111, 96);
            Vector2 Cell(int i, int j) => new((i + j % 2 / 2f) * across, j * side * 1.5f);
            for (var j = 0; j < 4; j++)
                for (var i = 0; i < 4; i++)
                {
                    var c = Cell(i, j);
                    pen.Line(c.x - across / 2, c.y + side / 2, c.x - across / 2, c.y - side / 2, c.x, c.y - side, c.x + across / 2, c.y - side / 2);
                }
            pen.Hexagon(Cell(1, 1), 9); pen.Hexagon(Cell(3, 2), 9); pen.Hexagon(Cell(3, 2), 4);
            pen.Dot(Cell(0, 3).x, Cell(0, 3).y, 1.6f);
            return pen;
        }

        /// <summary>A shipyard drawing: a round part with its measure, a deck's outline, a section arrow, sheet corners and a scale.</summary>
        static TilePen Blueprint()
        {
            var pen = new TilePen(240, 160);
            pen.Ring(58, 52, 22); pen.Ring(58, 52, 9);
            pen.Line(24, 52, 46, 52); pen.Line(50, 52, 54, 52); pen.Line(62, 52, 66, 52); pen.Line(70, 52, 92, 52);
            pen.Line(58, 18, 58, 40); pen.Line(58, 44, 58, 48); pen.Line(58, 56, 58, 60); pen.Line(58, 64, 58, 86);
            pen.Line(36, 56, 36, 102); pen.Line(80, 56, 80, 102); pen.Line(36, 98, 80, 98);
            pen.Fill(36, 98, 41, 96.2f, 41, 99.8f); pen.Fill(80, 98, 75, 96.2f, 75, 99.8f);
            pen.Letters("48 M", 51, 108, 4.4f);
            pen.Line(124, 24, 200, 24, 212, 36, 212, 76, 136, 76, 124, 64, 124, 24);
            pen.Line(118, 24, 108, 24); pen.Line(118, 76, 108, 76); pen.Line(112, 24, 112, 76);
            pen.Fill(112, 24, 110.2f, 29, 113.8f, 29); pen.Fill(112, 76, 110.2f, 71, 113.8f, 71);
            for (var x = 124; x < 212; x += 21) { pen.Line(x, 50, Mathf.Min(x + 12, 212), 50); if (x + 18 < 212) pen.Line(x + 15, 50, x + 18, 50); }
            pen.Letters("DECK 1", 150, 42, 4.4f);
            pen.Cross(150, 116, 4);
            pen.Ring(182, 122, 8); pen.Letters("A", 179.6f, 125, 5.8f);
            pen.Line(182, 114, 182, 104); pen.Fill(182, 100, 179, 106, 185, 106);
            pen.Line(8, 134, 8, 126, 16, 126); pen.Line(222, 140, 230, 140, 230, 132);
            pen.Line(24, 134, 96, 134);
            for (var i = 0; i < 7; i++) pen.Line(24 + i * 12, 134, 24 + i * 12, i % 3 == 0 ? 128 : 131);
            return pen;
        }

        /// <summary>Lines of writing in two scripts, as in the books the player collects, and the page's edge.</summary>
        static TilePen AlienPages()
        {
            var pen = new TilePen(206, 120);
            uint seed = 77;   // the page the user saw
            double Next() { seed = unchecked((seed ^ (seed >> 15)) * 2246822519u + 0x9e3779b9u); return seed / 4294967296.0; }
            // the strokes a sign may have, between the nine points of a 3 x 3 grid (0 top left, 8 bottom right)
            int[] angular = { 0, 4, 4, 2, 4, 7, 6, 8, 3, 0, 5, 8, 4, 6 }, square = { 0, 2, 2, 8, 8, 6, 1, 7, 3, 5, 0, 6 };
            int[] signs = { 13, 9, 12, 6, 11 };
            for (var row = 0; row < signs.Length; row++)
                for (var n = 0; n < signs[row]; n++)
                {
                    if (n % 5 == 4) continue;   // a space between words
                    float x = 6 + n * 14, y = 9 + row * 24;
                    var strokes = row % 2 == 1 ? square : angular;
                    var drawn = 0;
                    for (var s = 0; s < strokes.Length; s += 2)
                    {
                        if (!(Next() < .55) && drawn >= 2) continue;
                        int a = strokes[s], b = strokes[s + 1];
                        pen.Line(x + a % 3 * 4, y + a / 3 * 5, x + b % 3 * 4, y + b / 3 * 5);
                        drawn++;
                    }
                    if (Next() < .4) pen.Dot(x + 4, y + 13.4f, 1);
                    if (Next() < .25) pen.Ring(x + 4, y - 3.6f, 1.5f);
                }
            pen.Line(196, 4, 196, 112); pen.Line(200, 4, 200, 112);
            return pen;
        }
    }
}
