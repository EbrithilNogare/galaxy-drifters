using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The System level's chart of where one can go and what the system is like: the jump arcs with their neighbours' names, the star in its sun's light and the ice lanes.</summary>
    public partial class MapViewTests
    {
        [Test]
        public void TheJumpArcsNameTheirNeighboursBesideThemAlsoUnderTheCourse()
        {
            var hud = Game();
            var screen = Open(hud);
            screen.Pose(1f, "System");
            Assert.AreEqual(2, screen.ArcsShown, "Sol's neighbours that can be flown: the Narrows and the Shallows");
            var (middle, radius, k) = screen.Circle;
            foreach (var (words, side) in new[] { ("TO THE NARROWS", 1f), ("TO THE SHALLOWS", -1f) })
            {
                var text = screen.GetComponentsInChildren<UiText>().Single(t => t.Text == words);
                var at = text.GetComponent<RectTransform>().anchoredPosition;
                var near = new Vector2(side > 0f ? at.x : at.x + text.Width, -at.y);   // the end that faces the circle
                Assert.Greater((near.x - middle.x) * side, 0f, words + ": on its arc's side");
                Assert.That((near - middle).magnitude, Is.InRange(radius * .9f, radius * 1.15f), words + ": by the rim");
            }
            var sim = Sim();
            var course = hud.Slots.JumpCourse(sim, 1, "narrows");
            Assert.IsTrue(course.HasValue);
            sim.Send(new Command(Commands.MoveTo, 1, course.Value));
            sim.Step();
            screen.Pose(2f, "System");
            Assert.AreEqual(2, Words(screen).Count(w => w.StartsWith("TO ", System.StringComparison.Ordinal)));
            Assert.IsTrue(screen.GetComponentsInChildren<UiText>(true).Where(t => t.Text.StartsWith("TO ", System.StringComparison.Ordinal)).All(t => t.gameObject.activeSelf), "the name of where you fly stays");
            hud.Slots.JumpArcs = null;   // a game without jumps
            screen.Pose(3f, "System");
            Assert.AreEqual(0, screen.ArcsShown);
            Assert.IsFalse(Words(screen).Any(w => w.StartsWith("TO ", System.StringComparison.Ordinal)));
        }

        [Test]
        public void TheStarShinesInItsSunsLight()
        {
            var hud = Game();
            var screen = Open(hud);
            screen.Pose(1f, "System");
            Color32 Glow() => screen.GetComponentsInChildren<Image>().Single(i => i.name == "Star glow").color;
            Color32 white = Palette.A(Palette.Hex("#ffcf7a"), .55f), blue = Palette.A(Palette.Hex("#5a98ff"), .55f);
            Assert.AreEqual(white, Glow(), "Sol: the corona of data/sun.json white-hot");
            var here = hud.Slots.Here;
            hud.Slots.SystemHere(new SystemSketch { Id = here.Id, Name = here.Name, Middle = here.Middle, Radius = here.Radius, Bodies = here.Bodies, StarCore = Palette.Hex("#f2f8ff"), StarGlow = Palette.Hex("#5a98ff") });
            screen.Pose(2f, "System");
            Assert.AreEqual(blue, Glow(), "a blue giant glows blue");
            hud.Slots.SystemHere(here);
        }

        [Test]
        public void AnIceLaneIsDrawnOnTheChartOfItsSystemOnly()
        {
            var hud = Game();
            Assert.IsTrue(hud.Slots.Lanes.Any(l => l.System == "narrows"), "the ice field tells the Map its lanes (data/icefields.json)");
            var screen = Open(hud);
            screen.Pose(1f, "System");
            Assert.AreEqual(0, screen.LanesShown, "Sol has no ice");
            var middle = hud.Slots.Here.Middle;
            hud.Slots.Lane(new LaneSketch(hud.Slots.Here.Id, middle + new Vec2(-300f, -200f), middle + new Vec2(-200f, 300f), 36f, Palette.Hex("#bcd8ec")));
            screen.Pose(2f, "System");
            Assert.AreEqual(1, screen.LanesShown);
            CollectionAssert.Contains(Words(screen), "ICE LANE");
        }
    }
}
