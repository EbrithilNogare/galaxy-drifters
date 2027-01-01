using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GD.UI.Tests
{
    public class UiKitTests
    {
        // ---------- the GUI unit ----------

        [TestCase(960, 540, 1)]
        [TestCase(1920, 1080, 2)]
        [TestCase(2880, 1620, 3)]
        [TestCase(2340, 1080, 2)]    // a phone: the smaller side decides
        [TestCase(1366, 768, 1)]
        [TestCase(1, 1, 1)]          // never below 1
        [TestCase(2400, 1350, 3)]    // 2.5 rounds up to 3 (banker's rounding would say 2)
        public void PixelScaleIsAWholeNumberFromTheSmallerSide(int w, int h, int scale) => Assert.AreEqual(scale, Pixel.Scale(w, h));

        [TestCase(1334, 750, 2f, TestName = "iPhone SE")]
        [TestCase(1600, 720, 2f, TestName = "a cheap Android, 720 lines")]
        [TestCase(2340, 1080, 3f, TestName = "Android, 1080 lines")]
        [TestCase(2556, 1179, 3f, TestName = "iPhone 15")]
        [TestCase(2400, 1080, 2.625f, TestName = "Pixel 8")]
        [TestCase(3088, 1440, 3.5f, TestName = "Android, 1440 lines")]
        public void AKeyForAFingerIsBigEnoughOnEveryPhone(int w, int h, float pixelRatio)
        {
            const float tapMin = 56f;   // data/hud.json phoneTapMin
            var scale = UiScale.Of(w, h, true);
            Assert.GreaterOrEqual(tapMin * scale / pixelRatio, 36f, "CSS pixels high");
            Assert.That(h / scale, Is.InRange(470f, 600f), "units high: every phone lays out nearly the same stage");
            Assert.GreaterOrEqual(w / scale, 1028f, "units wide");
        }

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

        // ---------- the font: Chakra Petch SemiBold as a distance field ----------

        [Test]
        public void TheFontIsADistanceFieldThatHoldsEveryCharacterAndItsLooks()
        {
            var font = UiFont.Asset();
            Assert.AreEqual(GlyphRenderMode.SDFAA, font.atlasRenderMode);
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, "nothing is drawn from the font file at run time");
            foreach (var c in UiFont.Characters) Assert.IsTrue(font.characterLookupTable.ContainsKey(c), $"no '{c}' in the atlas");
            Assert.IsTrue(UiFont.Material(TextLook.Rim).IsKeywordEnabled("UNDERLAY_ON"), "the rim is a soft underlay");
            Assert.IsTrue(UiFont.Material(TextLook.Glow).IsKeywordEnabled("UNDERLAY_ON"));
            Assert.AreEqual(UiFont.Cap * 2, UiFont.FontSize(2) * font.faceInfo.capLine / font.faceInfo.pointSize, .01f, "size 2 capitals are 14 units high");
        }

        [Test]
        public void TextIsMadeCapitalAndFoldsWhatTheFontHasNot()
        {
            Assert.AreEqual("LODE 12·3 ×2", UiFont.Normalize("Lode 12·3 ×2"));
            Assert.AreEqual("A?B", UiFont.Normalize("a一b"));
            Assert.AreEqual("Hamid 2", UiFont.Normalize("Hamid 2", true), "a player's name keeps its small letters");
            Assert.AreEqual("", UiFont.Normalize(null));
        }

        [Test]
        public void TheMeasuredWidthIsWhatTextMeshProDraws()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                foreach (var (s, size) in new[] { ("HP 100/100", 1f), ("Sell all", 2f), ("W", 1f), ("Mining Office", 4f) })
                {
                    var t = Kit.Text(root.transform, s, 0, 0, null, size);
                    var drawn = t.Ink.GetPreferredValues(t.Text).x;   // TextMesh Pro's own measure of the line
                    Assert.AreEqual(UiFont.Width(s, size), drawn, 1.5f * size, $"\"{s}\" at size {size}");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void AdvanceIsJustAboveTheFontsAverageLetterInRunningText()
        {
            var text = "Raiders near Mars. The Office suggests a Shield. The grid is full: Cargo makes way. Sell the hold down first. Something in the impossible system is sending a pulse of energy, every eleven minutes, for nobody.";
            var perLetter = UiFont.Width(text) / text.Length;
            Assert.GreaterOrEqual(UiFont.Advance, perLetter, "a line of Advance-wide letters is never wider than its box");
            Assert.Less(UiFont.Advance, perLetter + 1f, "and not much narrower than it could be");
        }

        [Test]
        public void TextAlignsOnItsPointAndFollowsItsWords()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                var t = Kit.Text(root.transform, "ab", 50, 10, null, 1, .5f);
                var rt = (RectTransform)t.transform;
                Assert.AreEqual("AB", t.Text);
                Assert.AreEqual(new Vector2(50, -17), rt.anchoredPosition, "the point; the baseline a capital (7) under the top");
                Assert.AreEqual(.5f, rt.pivot.x);
                var narrow = rt.sizeDelta.x;
                t.Text = "ABCDEF";
                Assert.Greater(rt.sizeDelta.x, narrow, "the rect follows the words");
                Assert.AreEqual(50f, rt.anchoredPosition.x, "the middle stays at 50");
                var right = Kit.Text(root.transform, "A", 80, 0, null, 4, 1f);
                Assert.AreEqual(TextAlignmentOptions.BaselineRight, right.Ink.alignment);
                Assert.AreEqual(-28f, ((RectTransform)right.transform).anchoredPosition.y, "size 4: the baseline 28 under the top");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---------- frames ----------

        [TestCase(2)]
        [TestCase(4)]
        [TestCase(6)]
        public void APanelKeepsItsCornersAndItsThinEdgeAtAnySize(int radius)
        {
            var sprite = Frames.Panel(radius, FrameStyle.Glass);
            var k = Frames.TexelsPerUnit;
            Assert.AreEqual(new Vector4((radius + 1) * k, (radius + 1) * k, (radius + 1) * k, (radius + 1) * k), sprite.border, "the corner and a unit more are fixed");
            Assert.AreEqual(Frames.TexelsPerUnit * 100f, sprite.pixelsPerUnit, "a border of n units stays n units on the canvas");
            var tex = sprite.texture;
            var px = tex.GetPixels32();
            int w = tex.width, mid = w / 2;
            Assert.AreEqual(0, px[(w - 1) * w + 0].a, "the corner is round: nothing in it");
            var edge = px[mid * w + 1];   // one texel in from the left edge (the texture's row 0 is the bottom; the middle row is the same either way)
            var fill = px[mid * w + mid];
            Assert.AreEqual(FrameStyle.Glass.Edge.r, edge.r, 2);
            Assert.AreEqual(FrameStyle.Glass.Fill.a, fill.a, 2, "the middle is the fill");
        }

        [Test]
        public void ABarFillsToItsValueInsideItsTrack()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                var bar = Kit.Bar(root.transform, 0, 0, 200, 10, BarKind.Hp, "HP", 1, 40, 60);
                Assert.AreEqual(100, bar.Track.sizeDelta.x, "the words take 40 on the left and 60 on the right");
                bar.Set(0, 100);
                Assert.AreEqual(0, bar.Filled);
                bar.Set(50, 100);
                Assert.AreEqual(50, bar.Filled);
                bar.Set(150, 100);
                Assert.AreEqual(100, bar.Filled, "never past the track");
                var inside = Kit.Bar(root.transform, 0, 20, 150, 16, BarKind.Shield, "Shield");
                inside.Set(30, 60);
                Assert.AreEqual(75, inside.Filled);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void AStatRowShowsAHitAsALagAndAFlashARepairAsLightAndAFullBarAsFull()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                var row = Kit.StatRow(root.transform, 0, 0, 160, 14, 9, "Hp", Palette.Of(BarKind.Hp), .8f, 30, hits: true, repairs: true, fills: true);
                row.Set(100, 100, 10f);
                Assert.IsTrue(row.Full, "at its most the bar says full");
                var whole = row.Filled;
                row.Set(60, 100, 10.05f);
                Assert.IsFalse(row.Full);
                Assert.Less(row.Filled, whole);
                Assert.AreEqual(whole, row.Lagging, "what the hit took stays pale on the track");
                Assert.IsTrue(row.Flashing, "the edge flashes");
                for (var i = 1; i <= 29; i++) row.Set(60, 100, 10.05f + i * .05f);   // frame by frame: the lag holds, then drains
                Assert.IsFalse(row.Flashing);
                Assert.AreEqual(0, row.Lagging, "the lag has drained after the fill");
                for (var i = 1; i <= 8; i++) row.Set(60 + i, 100, 11.5f + i * .05f);
                Assert.Greater(row.Light, 0f, "growing back: the repair light");
                Assert.AreEqual("68/100", row.Value, "the number stays in its place, no jump");
                row.Preview(60, 100, 80);
                Assert.AreEqual("80/100", row.Value, "a preview shows what the number would become");
                var alone = Kit.StatRow(root.transform, 0, 20, 160, 14, 9, "Shield", Palette.Of(BarKind.Shield), .8f, 4, showMax: false);
                alone.Preview(350, 7000, null);
                Assert.AreEqual("350", alone.Value, "a Fit number without its maximum: never read as a share of a tank");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ANumberTheFillsSlantedEndRunsThroughIsDrawnWhole()
        {
            var root = new GameObject("r", typeof(RectTransform));
            try
            {
                var row = Kit.StatRow(root.transform, 0, 0, 160, 14, 9, "Hp", Palette.Of(BarKind.Hp), .8f, 30, hits: false, repairs: false, fills: false);
                int crossed = 0;
                for (var i = 0; i <= 100; i++)
                {
                    row.Set(i, 100, 10f + i);
                    Assert.AreEqual(i + "/100", row.Value, "every number is there, on the edge or not");
                    if (row.OnEdge) crossed++;
                }
                Assert.IsFalse(row.OnEdge, "a full bar: dark numbers on the fill");
                row.Set(20, 100, 200f);
                Assert.IsFalse(row.OnEdge, "the fill ends far left of the numbers");
                row.Set(80, 100, 201f);
                Assert.IsTrue(row.OnEdge, "the fill ends in the numbers");
                Assert.That(crossed, Is.InRange(10, 45), "only while it runs through them");
                Assert.AreEqual(2, row.GetComponentsInChildren<UiText>().Count(t => t.Text != ""), "one number and one maximum, not a second pair under them");
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---------- icons ----------

        [Test]
        public void EveryIconIsDrawnInsideItsSquareWithSmoothEdges()
        {
            foreach (var id in Icons.Ids)
            {
                var px = Icons.Pixels(id);
                Assert.AreEqual(Icons.Texels * Icons.Texels, px.Length);
                var ink = px.Count(p => p.a > 0);
                Assert.Greater(ink, Icons.Texels * 4, $"{id} draws something");
                Assert.Less(ink, px.Length * .7f, $"{id} is lines, not a block");
                Assert.IsTrue(px.Any(p => p.a > 0 && p.a < 255), $"{id} has smooth edges");
                for (var i = 0; i < Icons.Texels; i++) Assert.AreEqual(0, px[i].a + px[px.Length - 1 - i].a, $"{id}: the top and bottom rows stay clear");
            }
        }

        [Test]
        public void ArcsAndRelativeMovesFollowSvg()
        {
            var ring = VectorArt.Flatten("M19 12a7 7 0 1 0-14 0a7 7 0 1 0 14 0");
            foreach (var p in ring[0].points) Assert.AreEqual(7f, (p - new Vector2(12, 12)).magnitude, .05f, "every point of the ring is 7 from its middle");
            var box = VectorArt.Flatten("M4 4h7v7H4z");
            Assert.IsTrue(box[0].closed);
            CollectionAssert.AreEqual(new[] { new Vector2(4, 4), new Vector2(11, 4), new Vector2(11, 11), new Vector2(4, 11) }, box[0].points);
        }
    }
}
