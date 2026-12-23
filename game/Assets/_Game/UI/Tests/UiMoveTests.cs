using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>A window goes where it is dragged, but its title bar and its cross stay on the screen.</summary>
    public class UiMoveTests
    {
        GameObject parent;

        [SetUp] public void Make() { parent = new GameObject("screen", typeof(RectTransform)); ((RectTransform)parent.transform).sizeDelta = new Vector2(1000, 500); }
        [TearDown] public void Clean() => Object.DestroyImmediate(parent);

        [TestCase(Corner.TopLeft)] [TestCase(Corner.BottomLeft)]
        public void TheTitleBarAndTheCrossStayOnTheScreen(Corner corner)
        {
            var window = Kit.Rect("window", parent.transform, 8, 8, 300, 200, corner);
            var moved = 0;
            var move = Kit.TitleBar(window, 300, 40, 24, 8, 8, null, () => moved++);
            foreach (var at in new[] { new Vector2(-9999, 9999), new Vector2(9999, 9999), new Vector2(-9999, -9999), new Vector2(9999, -9999), new Vector2(120, -60) })
            {
                move.Put(at);
                var p = window.localPosition;   // of its pivot, from the middle of the screen
                float left = p.x + 500 - window.pivot.x * 300, top = 250 - p.y - (1 - window.pivot.y) * 200;
                Assert.GreaterOrEqual(left + 300, 40, "the cross at the left edge"); Assert.LessOrEqual(left + 300, 1000, "and at the right one");
                Assert.GreaterOrEqual(top, 0); Assert.LessOrEqual(top + 40, 500, "the title bar at the bottom");
            }
            Assert.AreEqual(5, moved);
        }
    }
}
