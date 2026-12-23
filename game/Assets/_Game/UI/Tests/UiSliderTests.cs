using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GD.UI.Tests
{
    /// <summary>The slider: a place on the track is a value, both ends are reached, dragging tells every change and letting go tells the value once.</summary>
    public class UiSliderTests
    {
        GameObject parent;

        [SetUp] public void Make() => parent = new GameObject("test parent", typeof(RectTransform));
        [TearDown] public void Clean() => Object.DestroyImmediate(parent);

        UiSlider Made(int from, int to, int step, int value) => Kit.Slider(parent.transform, 0, 0, 200, 24, from, to, step, value);

        [Test]
        public void APlaceOnTheTrackIsAValueInStepsAndBothEndsAreReached()
        {
            var s = Made(0, 100, 5, 40);
            Assert.AreEqual(0, s.At(-20f));
            Assert.AreEqual(100, s.At(500f));
            var last = 0;
            for (var x = 0f; x < 200f; x++) { var v = s.At(x); Assert.AreEqual(0, v % 5); Assert.GreaterOrEqual(v, last); last = v; }
        }

        [Test]
        public void DraggingTellsEveryChangeAndLettingGoTellsTheValueOnce()
        {
            var s = Made(0, 100, 1, 40);
            var moved = new List<int>(); var chosen = new List<int>();
            s.Moving = moved.Add; s.Chosen = chosen.Add;
            s.Drag(41); s.Drag(41); s.Drag(300);
            Assert.AreEqual(new[] { 41, 100 }, moved.ToArray());
            Assert.IsEmpty(chosen);
            s.LetGo(); s.LetGo();
            Assert.AreEqual(new[] { 100 }, chosen.ToArray());
            Assert.AreEqual("100", s.Number);
        }

        [Test]
        public void AValueShownFromOutsideTellsNobodyAndNeverMovesASliderThatIsHeld()
        {
            var s = Made(75, 150, 5, 100);
            s.Moving = _ => Assert.Fail(); s.Chosen = _ => Assert.Fail();
            s.Show(120);
            Assert.AreEqual(120, s.Value);
            s.Moving = null;
            s.Drag(90); s.Show(120);
            Assert.AreEqual(90, s.Value);
            s.Chosen = null;
        }
    }
}
