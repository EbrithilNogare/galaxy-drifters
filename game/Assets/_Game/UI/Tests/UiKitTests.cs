using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    public class UiKitTests
    {
        // ---------- the pixel size (design/hud.js pixel) ----------

        [TestCase(960, 540, 1)]
        [TestCase(1920, 1080, 2)]
        [TestCase(2880, 1620, 3)]
        [TestCase(2340, 1080, 2)]    // a phone: the smaller side decides
        [TestCase(1366, 768, 1)]
        [TestCase(1, 1, 1)]          // never below 1
        [TestCase(2400, 1350, 3)]    // 2.5 rounds up to 3 (banker's rounding would say 2)
        public void PixelScaleIsAWholeNumberFromTheSmallerSide(int w, int h, int scale) => Assert.AreEqual(scale, Pixel.Scale(w, h));

        [Test]
        public void ARealPhoneIsBigAndADesktopIsNot()
        {
            Assert.IsTrue(Pixel.IsBig(2340, 1080, 420f, false), "a phone sideways: 1080 px at 420 dpi is 247 CSS px");
            Assert.IsTrue(Pixel.IsBig(844, 390, 288f, false), "the web on a phone reports 96 dpi × 3");
            Assert.IsFalse(Pixel.IsBig(1920, 1080, 96f, false));
            Assert.IsFalse(Pixel.IsBig(2880, 1620, 192f, false), "a retina laptop is 810 CSS px high");
            Assert.IsFalse(Pixel.IsBig(2360, 1640, 264f, false), "a tablet is 596 CSS px high");
            Assert.IsTrue(Pixel.IsBig(1920, 1080, 0f, true), "no dpi known: the platform decides");
            Assert.IsFalse(Pixel.IsBig(1920, 1080, 0f, false));
        }

        // ---------- the font: Departure Mono in TextMesh Pro, drawn at its own 11-pixel em ----------

        static byte[] Ink(TMPro.TMP_FontAsset font, char c, out int x0, out int y0, out int w, out int h)
        {
            var g = font.characterLookupTable[c].glyph.glyphRect;
            x0 = g.x; y0 = g.y; w = g.width; h = g.height;
            var tex = font.atlasTexture;
            var all = tex.GetRawTextureData<byte>();
            var px = new byte[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) px[y * w + x] = all[(g.y + y) * tex.width + g.x + x];   // row 0 = the bottom row of the letter
            return px;
        }

        static string Pattern(byte[] ink, int w, int h)   // top row first, # = ink
        {
            var rows = new System.Collections.Generic.List<string>();
            for (var y = h - 1; y >= 0; y--) rows.Add(new string(Enumerable.Range(0, w).Select(x => ink[y * w + x] > 127 ? '#' : '.').ToArray()));
            return string.Join("/", rows);
        }

        [Test]
        public void TheFontAssetsAreHintedRasterAtlasesWithPointFilterForEverySize()
        {
            foreach (var size in PixelFont.Sizes)
                foreach (var rim in new[] { false, true })
                {
                    var font = PixelFont.Asset(size, rim);
                    Assert.AreEqual(UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER_HINTED, font.atlasRenderMode);
                    Assert.AreEqual(TMPro.AtlasPopulationMode.Static, font.atlasPopulationMode);
                    Assert.AreEqual(FilterMode.Point, font.atlasTexture.filterMode);
                    Assert.AreEqual("TextMeshPro/Mobile/Bitmap", font.material.shader.name, "no distance field: edges are whole pixels");
                    foreach (var c in PixelFont.Characters) Assert.IsTrue(font.characterLookupTable.ContainsKey(c), $"size {size}: no '{c}'");
                    Assert.AreEqual(PixelFont.Advance * size, font.characterLookupTable['A'].glyph.metrics.horizontalAdvance, 0.01f, $"size {size}: a letter is 7 pixels wide");
                    Assert.AreEqual(PixelFont.Cap * size, font.characterLookupTable['A'].glyph.metrics.height, 0.01f, $"size {size}: a capital is 8 pixels high");
                    Assert.AreEqual(PixelFont.Em * size, font.faceInfo.pointSize);
                    Assert.AreEqual(PixelFont.Em * size, font.faceInfo.ascentLine, 0.01f, "the ascent is the whole em");
                }
        }

        [Test]
        public void LettersAreTheBitmapsOfHudJsRowForRow()
        {
            var one = PixelFont.Asset(1, false);
            // 'L' = 00 02 02 02 02 02 02 02 1q in hud.js: a stem at x = 1, rows 1-7, and the foot in row 8 from x = 1 to 5
            var l = Ink(one, 'L', out _, out _, out var w, out var h);
            Assert.AreEqual("#..../#..../#..../#..../#..../#..../#..../#####", Pattern(l, w, h));
            // 'I' = 00 1q 08 08 08 08 08 08 1q: a bar of five, a stem at the middle, a bar of five
            var i = Ink(one, 'I', out _, out _, out w, out h);
            Assert.AreEqual("#####/..#../..#../..#../..#../..#../..#../#####", Pattern(i, w, h));
            // 'A' = 00 08 0k 0y 0y 1q 0y 0y 0y
            var a = Ink(one, 'A', out _, out _, out w, out h);
            Assert.AreEqual("..#../.#.#./#...#/#...#/#####/#...#/#...#/#...#", Pattern(a, w, h));
        }

        [Test]
        public void ALargerSizeIsTheSameLetterRasterisedLarger()
        {
            var one = Ink(PixelFont.Asset(1, false), 'L', out _, out _, out var w1, out var h1);
            var two = Ink(PixelFont.Asset(2, false), 'L', out _, out _, out var w2, out var h2);
            Assert.AreEqual(w1 * 2, w2); Assert.AreEqual(h1 * 2, h2);
            for (var y = 0; y < h1; y++)
                for (var x = 0; x < w1; x++)
                    Assert.AreEqual(one[y * w1 + x] > 127, two[y * 2 * w2 + x * 2] > 127, $"L at {x},{y}: a block of 2 × 2");
        }

        [Test]
        public void TheRimAtlasIsTheLetterThickenedByOnePixelAllRound()
        {
            foreach (var size in PixelFont.Sizes)
            {
                var plain = PixelFont.Asset(size, false);
                var rim = PixelFont.Asset(size, true);
                var g = plain.characterLookupTable['I'].glyph.glyphRect;
                var pt = plain.atlasTexture.GetRawTextureData<byte>(); var rt = rim.atlasTexture.GetRawTextureData<byte>();
                int pw = plain.atlasTexture.width, rw = rim.atlasTexture.width;
                var g2 = rim.characterLookupTable['I'].glyph.glyphRect;
                Assert.AreEqual(g.width, g2.width, "same letters, same cells");
                // one pixel outside the plain letter's box is rim; two pixels outside is not
                Assert.Greater(rt[g2.y * rw + g2.x - 1], 127, $"size {size}: the rim left of the foot of the I");
                Assert.Less(pt[g.y * pw + g.x - 1], 128, "the plain letter has nothing there");
                Assert.Less(rt[g2.y * rw + g2.x - 2], 128, $"size {size}: the rim is one pixel wide");
            }
        }

        [Test]
        public void TextIsMadeCapitalAndFoldsWhatTheFontHasNot()
        {
            Assert.AreEqual("AB 1", PixelFont.Normalize("ab 1"));
            Assert.AreEqual("V0.1.5 . ABC", PixelFont.Normalize("v0.1.5 " + (char)0xB7 + " abc"));
            Assert.AreEqual("?", PixelFont.Normalize("" + (char)0xE9), "an accented letter is not in the font");
            Assert.AreEqual("", PixelFont.Normalize(null));
        }

        [Test]
        public void ALineIsSevenPixelsPerLetterWithNoGapAfterTheLast()
        {
            Assert.AreEqual(13, PixelFont.Width("AB"));
            Assert.AreEqual(26, PixelFont.Width("AB", 2));
            Assert.AreEqual(52, PixelFont.Width("AB", 4));
            Assert.AreEqual(0, PixelFont.Width(""));
        }

        // ---------- the frames: a 9-sliced sprite is the shape drawn at that size ----------

        /// <summary>Stretches a sprite the way a sliced Image does: the border parts keep their size, the one texel between them repeats.</summary>
        static Color32[] Stretch(Sprite sprite, int w, int h)
        {
            var tex = sprite.texture;
            int sw = tex.width, sh = tex.height;
            var src = tex.GetPixels32();                       // bottom row first
            var b = sprite.border;                             // left, bottom, right, top
            int left = (int)b.x, bottom = (int)b.y, right = (int)b.z, top = (int)b.w;
            Assert.AreEqual(1, sw - left - right, "one texel stretches across");
            Assert.IsTrue(sh - top - bottom == 1 || (top == 0 && bottom == 0), "one texel stretches down, or the height is fixed");
            var outPx = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var sx = x < left ? x : x >= w - right ? sw - (w - x) : left;
                    var sy = top == 0 && bottom == 0 ? y : y < top ? y : y >= h - bottom ? sh - (h - y) : top;
                    outPx[y * w + x] = src[(sh - 1 - sy) * sw + sx];
                }
            return outPx;
        }

        static void AssertSame(Color32[] expected, Color32[] actual, string what)
        {
            Assert.AreEqual(expected.Length, actual.Length);
            for (var i = 0; i < expected.Length; i++)
                if (!expected[i].Equals(actual[i])) Assert.Fail($"{what}: pixel {i} differs ({expected[i]} against {actual[i]})");
        }

        [TestCase(16)] [TestCase(26)] [TestCase(42)] [TestCase(48)] [TestCase(88)]
        public void APlateKeepsItsPointedEndsAtAnyWidth(int h)
        {
            var style = FrameStyle.Default;
            var sprite = Frames.Plate(h, style);
            Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
            Assert.AreEqual(100f, sprite.pixelsPerUnit, "the canvas's reference: one texel is one art pixel");
            foreach (var w in new[] { Frames.PlateMinWidth(h) + 1, 54, 97, 150, 251 })
                AssertSame(Shapes.Hexagon(w, h, style), Stretch(sprite, w, h), $"plate {w} × {h}");
        }

        [TestCase(6, 40)] [TestCase(6, 14)] [TestCase(12, 26)] [TestCase(12, 160)]
        public void ACardKeepsItsCornersAtAnySize(int corner, int h)
        {
            var sprite = Frames.Card(corner, FrameStyle.Chosen);
            foreach (var w in new[] { 2 * corner + 3, 96, 133, 400 })
                AssertSame(Shapes.Card(w, h, corner, FrameStyle.Chosen), Stretch(sprite, w, h), $"card {w} × {h}, corner {corner}");
            Assert.AreEqual(Frames.CardSide(corner), sprite.border.x);
        }

        [Test]
        public void PlateEndsAreThoseOfHudJs()
        {
            // tip(j, h): h = 16 → 3 3 2 2 1 1 0 0, mirrored
            var rows = Enumerable.Range(0, 16).Select(j => Shapes.Tip(j, 16)).ToArray();
            CollectionAssert.AreEqual(new[] { 3, 3, 2, 2, 1, 1, 0, 0, 0, 0, 1, 1, 2, 2, 3, 3 }, rows);
            var px = Shapes.Hexagon(30, 16, FrameStyle.Default);
            Assert.AreEqual(Palette.Outline, px[0 * 30 + 3], "the outline starts at the tip");
            Assert.AreEqual(default(Color32), px[0 * 30 + 2], "outside the tip is clear");
            Assert.AreEqual(FrameStyle.Default.Edge, px[1 * 30 + 4], "the light edge, top half");
            Assert.AreEqual(FrameStyle.Default.Dark, px[14 * 30 + 4], "the dark edge, bottom half");
            Assert.AreEqual(FrameStyle.Default.Fill, px[8 * 30 + 15], "the fill");
        }

        // ---------- the bar ----------

        [Test]
        public void ABarFillsToItsValueAndStaysInsideItsFrame()
        {
            var go = new GameObject("rects", typeof(RectTransform));
            try
            {
                var rects = go.AddComponent<PixelRects>();
                UiBar.Cells(rects, BarKind.Hp, 150, 16, 0, 100);
                Assert.AreEqual(0, rects.Count, "empty bar draws nothing");
                UiBar.Cells(rects, BarKind.Hp, 150, 16, 100, 100);
                Assert.Greater(rects.Count, 3);
                UiBar.Cells(rects, BarKind.Hp, 150, 16, 50, 100);
                var half = rects.Count;
                UiBar.Cells(rects, BarKind.Hp, 150, 16, 100, 100);
                Assert.Less(half, rects.Count, "a fuller bar has more cells");
                foreach (var (w, h) in new[] { (150, 16), (250, 26), (84, 13) })
                    foreach (var share in new[] { 1f, .5f, .07f })
                    {
                        UiBar.Cells(rects, BarKind.Shield, w, h, share * 100, 100);
                        foreach (var (x, y, rw, rh, _) in rects.Rects)
                        {
                            Assert.GreaterOrEqual(y, 3, $"{w}×{h}: rows start at 3");
                            Assert.LessOrEqual(y + rh - 1, h - 4, $"{w}×{h}: rows end at h - 4");
                            for (var j = y; j < y + rh; j++)
                            {
                                var tip = Shapes.Tip(j, h);
                                Assert.GreaterOrEqual(x, 3 + tip, $"{w}×{h} row {j}: left of the pointed end");
                                Assert.LessOrEqual(x + rw, w - 3 - tip, $"{w}×{h} row {j}: right of the pointed end");
                            }
                        }
                    }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------- placing: text and icons ----------

        [Test]
        public void TextAlignsLikeHudJsAndFollowsItsWords()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                var t = Kit.Text(root.transform, "ab", 50, 10, null, 1, .5f);      // "AB" is 13 wide: 50 - 6.5 rounds up to 44
                var rt = (RectTransform)t.transform;
                Assert.AreEqual("AB", t.Text);
                Assert.AreEqual(new Vector2(13, 10), rt.sizeDelta);
                Assert.AreEqual(44f, rt.anchoredPosition.x);
                Assert.AreEqual(-9f, rt.anchoredPosition.y, "Y 10 - 1.5 = 8.5 rounds up to 9");
                t.Text = "ABC";
                Assert.AreEqual(20f, rt.sizeDelta.x);
                Assert.AreEqual(40f, rt.anchoredPosition.x, "50 - 10: the middle stays at 50");
                var big = Kit.Text(root.transform, "A", 0, 0, null, 4);
                Assert.AreEqual(6f, ((RectTransform)big.transform).anchoredPosition.y, "size 4 sits 6 above its line");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EveryIconIsTwentyFourRowsOfUpToTwentyFourPixels()
        {
            foreach (var id in Icons.Ids)
                for (var layer = 0; layer < 2; layer++)
                {
                    var rows = Icons.Rows(id, layer);
                    Assert.AreEqual(24, rows.Length);
                    Assert.IsTrue(rows.All(r => r >= 0 && r < 1 << 24), $"{id} layer {layer} has a bit past the 24th column");
                }
            Assert.AreEqual(Icons.Base36("buo"), Icons.Rows("Settings", 0)[1], "the gear");
            Assert.AreEqual(0, Icons.Rows("Settings", 0)[0]);
            var px = Icons.Pixels("Fit", Palette.Text, .3f);
            Assert.IsTrue(px.Any(p => p.a == 255) && px.Any(p => p.a > 0 && p.a < 255), "lines are solid, the inside is soft");
            Assert.AreEqual(Icons.Size * Icons.Size, Icons.Sprite("Fit", .3f).texture.GetPixels32().Length);
        }
    }
}
