using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>The patterns behind the menu screens: every tile repeats without a seam and is thin lines on nothing, and a panel's wall keeps its top left corner when the panel grows.</summary>
    public class MenuTilesTests
    {
        [Test]
        public void EveryPatternIsThinLinesOnClearAndTiles([Values] MenuPattern pattern)
        {
            var t = Frames.Menu(pattern).texture;
            Assert.AreEqual(TextureWrapMode.Repeat, t.wrapMode);
            var px = t.GetPixels32();
            long sum = 0;
            foreach (var p in px) sum += p.a;
            var share = sum / 255f / px.Length;
            Assert.That(share, Is.InRange(.01f, .2f), "how much of the tile is line");
            Assert.AreSame(Frames.Menu(pattern), Frames.Menu(pattern), "made once");
        }

        [Test]
        public void WhatCrossesAnEdgeOfATileComesInAtTheOtherSide()
        {
            var pen = new TilePen(10, 10);
            pen.Line(8, 5, 12, 5);
            pen.Dot(5, 0, 1);
            var px = pen.Texels();
            byte At(float x, float y) => px[(int)(y * Frames.TexelsPerUnit) * pen.Width + (int)(x * Frames.TexelsPerUnit)].a;
            Assert.AreEqual(255, At(9.9f, 5));
            Assert.AreEqual(255, At(.1f, 5));
            Assert.AreEqual(255, At(1.7f, 5), "to its whole length");
            Assert.AreEqual(0, At(3, 5));
            Assert.AreEqual(255, At(5, .3f));
            Assert.AreEqual(255, At(5, 9.7f), "and over the top edge");
        }

        [Test]
        public void AScreenNamesTheWallOfItsPanelFromAnyDepth()
        {
            var panel = new GameObject("Panel", typeof(RectTransform));
            try
            {
                var wall = Backdrop.Make(panel.transform, 0, 0, 100, 100, FrameStyle.Screen.Fill);
                var deep = Kit.Rect("Deep", Kit.Rect("Content", panel.transform, 0, 0, 50, 50), 0, 0, 10, 10);
                Assert.AreEqual(default(MenuPattern), wall.Pattern);
                Backdrop.Show(deep, MenuPattern.Honeycomb);
                Assert.AreEqual(MenuPattern.Honeycomb, wall.Pattern);
                Assert.AreSame(Frames.Menu(MenuPattern.Honeycomb).texture, wall.mainTexture);
            }
            finally { Object.DestroyImmediate(panel); }
        }
    }
}
