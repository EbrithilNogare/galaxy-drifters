using System;
using System.Collections.Generic;

namespace GD.Features.Map.Sim
{
    /// <summary>The words and flags of the Galaxy level on a low stage (a phone), where they cannot all stand under their stars: no two lie on each other. The names of the picked star and of "you are here" are
    /// placed first and always drawn, those of the flagged systems next; then the flags take free spots; then the other names from the middle outwards, each under its star or above it (slid along if that is what it takes), else left out (a press on the star still opens its plate with the name). A name stands nearer to its own star than to any other, or it would name the wrong one.</summary>
    public static class MapLabels
    {
        /// <summary>One star as the words see it: where it is, the width of its name and of "You are here" under it, and the width of its flag's tag (0: none of that).</summary>
        public struct Star
        {
            public float X, Y, Name, Here, Tag;
        }

        public sealed class Result
        {
            /// <summary>For each star: the box of its name (and "You are here"), null when it is left out; and of its flag's tag.</summary>
            public Box?[] Words, Tags;
        }

        /// <summary>Whether a word reads as the name of star <paramref name="i"/>: no other star is nearer to it.</summary>
        public static bool Own(IReadOnlyList<Star> stars, int i, in Box word)
        {
            var mine = Away(stars[i], word);
            for (var o = 0; o < stars.Count; o++) if (o != i && Away(stars[o], word) < mine) return false;
            return true;
        }

        static float Away(in Star s, in Box b)
        {
            float x = Math.Max(0f, Math.Max(b.X - s.X, s.X - b.Right)), y = Math.Max(0f, Math.Max(b.Y - s.Y, s.Y - b.Bottom));
            return x * x + y * y;
        }

        const float Gap = 2f;   // between two words
        const float Dot = 10f;   // the bright middle of a star, which a name keeps off (its glow is soft); "you" has its ring

        /// <param name="picked">The index of the star whose plate is open, or -1.</param>
        /// <param name="taken">The words that are there already (the title, the chips).</param>
        /// <param name="stage">What the words and flags stay on (left of the plate's column).</param>
        public static Result Place(IReadOnlyList<Star> stars, int picked, float k, float cap, float tagHeight, IReadOnlyList<Box> taken, in Box stage, float midX, float midY)
        {
            var result = new Result { Words = new Box?[stars.Count], Tags = new Box?[stars.Count] };
            var words = new List<Box>(taken);
            var within = stage;
            var hex = false;
            float hexX = 0, hexY = 0, hexR = 0;
            if (picked >= 0)
            {
                var s = stars[picked];
                if (s.Name > 0f) Priority(picked);
                (hexY, hexR) = MapGeometry.HexAround(s.X, s.Y, k, result.Words[picked] ?? MapGeometry.NameBox(s.X, s.Y, k, 0f, 0f));
                hexX = s.X; hex = true;
            }
            for (var i = 0; i < stars.Count; i++) if (i != picked && stars[i].Here > 0f) Priority(i);
            for (var i = 0; i < stars.Count; i++) if (i != picked && stars[i].Here <= 0f && stars[i].Tag > 0f && stars[i].Name > 0f) Priority(i);

            var keep = new List<Box>(words);
            foreach (var s in stars) keep.Add(MapGeometry.RingBox(s.X, s.Y, k));
            for (var i = 0; i < stars.Count; i++)
            {
                if (stars[i].Tag <= 0f) continue;
                var tag = MapGeometry.FlagSpotFor(stars[i].X, stars[i].Y, k, stars[i].Tag, tagHeight, keep, stage);
                result.Tags[i] = tag;
                keep.Add(tag); words.Add(tag);
            }

            var rest = new List<int>();
            for (var i = 0; i < stars.Count; i++) if (result.Words[i] == null && stars[i].Name > 0f) rest.Add(i);
            float Far(int i) => (stars[i].X - midX) * (stars[i].X - midX) + (stars[i].Y - midY) * (stars[i].Y - midY);
            rest.Sort((a, b) => Far(a) != Far(b) ? Far(a).CompareTo(Far(b)) : a.CompareTo(b));
            foreach (var i in rest)
            {
                // centred under the star, else over it; else the same two slid along, the star still beside the word
                var slide = Math.Max(0f, Math.Max(stars[i].Name, stars[i].Here) / 2f - 8f);
                foreach (var (above, shift) in new[] { (false, 0f), (true, 0f), (false, slide), (false, -slide), (true, slide), (true, -slide) })
                {
                    var box = At(stars[i], above, shift, 0);
                    if (!Free(box, within, true, true) || !Own(stars, i, box)) continue;
                    result.Words[i] = box; words.Add(box);
                    break;
                }
            }
            return result;

            Box At(in Star s, bool above, float shift, int further)
            {
                float w = Math.Max(s.Name, s.Here), h = s.Here > 0f ? 2f * cap + 4f : cap, off = 17f * k + further * (cap + 3f);
                return new Box(s.X - w / 2f + shift, above ? s.Y - off - h : s.Y + off, w, h);
            }

            bool Free(in Box box, in Box on, bool offRings, bool offHex)
            {
                if (box.X < on.X || box.Right > on.Right || box.Y < on.Y || box.Bottom > on.Bottom) return false;
                var wide = new Box(box.X - Gap, box.Y - Gap, box.W + 2f * Gap, box.H + 2f * Gap);
                foreach (var other in words) if (wide.Overlaps(other)) return false;
                if (offRings) foreach (var s in stars) if (box.Overlaps(s.Here > 0f ? MapGeometry.RingBox(s.X, s.Y, k) : Box.Round(s.X, s.Y, Dot * k, Dot * k))) return false;
                return !(offHex && hex && MapGeometry.HexCovers(hexX, hexY, hexR, box));
            }

            // a name that must be drawn: under or above, else slid to a side or farther off; over the hexagon or a star's marks only when nothing else is left, nearer to another star only then too, never over a word
            void Priority(int i)
            {
                var s = stars[i];
                float w = Math.Max(s.Name, s.Here), slide = Math.Max(0f, w / 2f - 8f), beside = w / 2f + 13f * k;
                for (var ease = 0; ease < (i == picked || s.Here > 0f ? 4 : 3); ease++)   // a flagged one is rather left out than put by another star: its flag marks it
                {
                    for (var further = 0; further < 5; further++)
                        foreach (var shift in new[] { 0f, slide, -slide, beside, -beside })
                            foreach (var above in new[] { false, true })
                                if (Take(At(s, above, shift, further))) return;
                    // level with its star, to one side
                    var h = s.Here > 0f ? 2f * cap + 4f : cap;
                    if (Take(new Box(s.X + 13f * k, s.Y - h / 2f, w, h)) || Take(new Box(s.X - 13f * k - w, s.Y - h / 2f, w, h))) return;

                    bool Take(Box box)
                    {
                        if (!Free(box, within, ease < 2, ease < 1) || (ease < 3 && !Own(stars, i, box))) return false;
                        if (ease < 3 && i == picked && s.X + MapGeometry.HexAround(s.X, s.Y, k, box).r * .866f > within.Right) return false;   // its hexagon stays off the plate
                        result.Words[i] = box; words.Add(box);
                        return true;
                    }
                }
            }
        }
    }
}
