using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The plate of a system on the Universe (the picks "Hex plate" and "Four answers"): a head with the name, one card whose lines answer a player's questions, More, and Set course to the jump arc.</summary>
    public partial class MapViewTests
    {
        /// <summary>The game on a desktop screen: a plate that is too tall for a small stage drops its least needed plates, so the pictures of the tests are one size.</summary>
        static HudView Desk()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            return hud;
        }

        /// <summary>The lines of the card, by name, with their words.</summary>
        static System.Collections.Generic.Dictionary<string, string> Lines(MapScreen screen) => screen.GetComponentsInChildren<RectTransform>(true).Where(r => r.name.StartsWith("Line ", System.StringComparison.Ordinal))
            .GroupBy(r => r.name.Substring(5)).ToDictionary(g => g.Key, g => string.Join(" | ", g.SelectMany(r => r.GetComponentsInChildren<UiText>(true)).Select(t => t.Text)));

        static Button Key(MapScreen screen, string label) => screen.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Button " + label);

        static bool NameShown(MapScreen screen, string system)
        {
            var name = screen.GetComponentsInChildren<UiText>(true).FirstOrDefault(t => t.name == "Name " + system);
            return name && Seen(name);
        }

        [Test]
        public void TheCardAnswersTheWayWhatIsThereAndWhoIsThere()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Universe-narrows");
            var lines = Lines(screen);
            CollectionAssert.AreEqual(new[] { "Jumps", "Why", "Ores", "Station", "Foes" }, lines.Keys, "in the order a player asks; no drive yet, so the way says why");
            StringAssert.StartsWith("1 JUMP | 1 FUEL CELL, YOU HAVE ", lines["Jumps"]);
            Assert.AreEqual("COBALT, COPPER | ROCKS X1.5", lines["Ores"]);
            Assert.AreEqual("RIME STATION", lines["Station"]);
            StringAssert.EndsWith("WAKEFUL | CALM UNTIL YOU SHOOT", lines["Foes"]);
            screen.Pose(5f, "Universe-breakers");
            StringAssert.EndsWith("ATTACK ON SIGHT", Lines(screen)["Foes"]);
            screen.Pose(5f, "Universe-shallows");
            Assert.AreEqual("NOBODY HOSTILE | WEAPONS LOCKED", Lines(screen)["Foes"]);
            screen.Pose(5f, "Universe-drain");
            Assert.IsTrue(Lines(screen).ContainsKey("Hole") && !Lines(screen).ContainsKey("Ores"), "a black hole has no ore, only where it leads");
            screen.Pose(5f, "Universe");
            CollectionAssert.IsEmpty(Lines(screen), "no card until a star is pressed");
        }

        /// <summary>User, 2027-01-01: what a station sells, a short list that is closed until it is asked for.</summary>
        [Test]
        public void GoodsListsWhatTheStationsSellAndIsClosedAtFirst()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Universe-narrows");
            Assert.IsFalse(Lines(screen).Keys.Any(k => k.StartsWith("Good ", System.StringComparison.Ordinal)), "closed");
            Key(screen, "Goods").onClick.Invoke();
            var lines = Lines(screen);
            CollectionAssert.AreEqual(new[] { "Station", "Good Cargo", "Good Pickup Booster", "Good Thruster", "Good Shield", "Good Generator", "Good Laser", "Good Repair Bot", "Shots" }, lines.Keys, "the best first, what has no mark last");
            Assert.AreEqual("BOOST 1", lines["Shots"], "the charges for the fight keys");
            StringAssert.StartsWith("CARGO M2 | 3 000", lines["Good Cargo"]);
            Key(screen, "More").onClick.Invoke();
            Assert.IsTrue(Lines(screen).ContainsKey("Held by") && !Lines(screen).ContainsKey("Good Cargo"), "one of the two at a time");
            Key(screen, "Goods").onClick.Invoke();
            Key(screen, "Goods").onClick.Invoke();
            Assert.IsTrue(Lines(screen).ContainsKey("Jumps"), "shut again");
            screen.Pose(5f, "Universe-breakers");
            Assert.IsNull(Key(screen, "Goods"), "no station, nothing to sell");
            screen.Pose(5f, "Universe-kilns");
            screen.SeeAll = true;
            screen.Pose(5f, "Universe-kilns");
            Key(screen, "Goods").onClick.Invoke();
            StringAssert.Contains("FLINT", Lines(screen)["Good Thruster"], "two stations: where to get the best one");
        }

        /// <summary>On the smallest phone the whole list fits, each module with its price, or with its station where two sell.</summary>
        [TestCase("narrows")] [TestCase("kilns")]
        public void OnThePhoneEveryGoodSaysWhatItCostsOrWhereItIsSold(string system)
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 667, 375, true);
            var screen = Open(hud);
            screen.SeeAll = true;
            screen.Pose(5f, "Universe-" + system);
            Key(screen, "Goods").onClick.Invoke();
            var goods = Lines(screen).Where(l => l.Key.StartsWith("Good ", System.StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(7, goods.Length, string.Join(" ", goods.Select(g => g.Key)));
            foreach (var g in goods) Assert.IsTrue(g.Value.Contains(" | "), g.Value + ": no room for it");
        }

        [Test]
        public void MoreOpensTheRestAndLessShutsIt()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Universe-narrows");
            Assert.IsFalse(Lines(screen).ContainsKey("Held by"));
            Key(screen, "More").onClick.Invoke();
            var lines = Lines(screen);
            foreach (var name in new[] { "Jumps", "Held by", "Who", "Kind", "Jumps to" }) Assert.IsTrue(lines.ContainsKey(name), name);
            Key(screen, "Less").onClick.Invoke();
            Assert.IsFalse(Lines(screen).ContainsKey("Held by"));
        }

        [Test]
        public void SetCourseFliesToTheArcTowardTheFirstSystemOfTheWay()
        {
            var hud = Desk();
            var screen = Open(hud);
            var sim = Object.FindAnyObjectByType<GameRoot>().Driver.Sim;
            screen.Pose(5f, "Universe-fence");   // two jumps: the way starts at the Narrows
            var arc = hud.Slots.JumpCourse(sim, 1, "narrows");
            Assert.IsNotNull(arc);
            Assert.IsTrue(Key(screen, "Set course").interactable, "without a drive too: the ship may fly there");
            Key(screen, "Set course").onClick.Invoke();
            sim.Step(2);
            Assert.AreEqual(MapState.System, screen.Level, "the chart of your system shows the course");
            var course = hud.Slots.Course(sim, 1);
            Assert.IsNotNull(course);
            Assert.Less((course.Value - arc.Value).Length, 1f);
        }

        [Test]
        public void WhereTheSkillEarthAndBackLeadsThePlateJumpsThereAndTheMapCloses()
        {
            var hud = Desk();
            var pressed = 0;
            hud.Slots.FarJump = (sim, player) => "kilns";   // in another galaxy: no way leads there
            hud.Slots.FarPress = () => pressed++;
            var screen = Open(hud);
            screen.Pose(5f, "Universe-narrows");
            Assert.IsNull(Key(screen, "Jump there"));
            screen.Pose(5f, "Universe-kilns");
            Key(screen, "Jump there").onClick.Invoke();
            Assert.AreEqual(1, pressed);
            Assert.IsNull(hud.FrameRoot.GetComponentInChildren<MapScreen>(), "the jump panel shows the charge");
        }

        [Test]
        public void ATapOnAStarUnderAPlateFallsThroughBecauseNothingButTheKeysCatchesIt()
        {
            var hud = Desk();
            OrdersOn(hud);
            var screen = Open(hud);
            foreach (var tab in new[] { "Universe-breakers", "Universe-fence", "Universe-sol" })
            {
                screen.Pose(5f, tab);
                var plate = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name.StartsWith("Plate of ", System.StringComparison.Ordinal));
                foreach (var g in plate.GetComponentsInChildren<Graphic>(true))
                    Assert.IsTrue(!g.raycastTarget || g.GetComponentInParent<Button>(true), tab + ": " + g.name + " must let a tap through to the star beneath");
                Assert.AreEqual(Key(screen, "Goods") ? 3 : 2, plate.GetComponentsInChildren<Button>(true).Count(b => b.GetComponent<Image>().raycastTarget), tab + ": all keys take a tap");
                var hits = screen.GetComponentsInChildren<Image>(true).Where(i => i.name.StartsWith("Hit ", System.StringComparison.Ordinal) && i.raycastTarget).ToArray();
                Assert.GreaterOrEqual(hits.Length, 31, tab + ": every star keeps its press");
            }
        }

        [Test]
        public void ARuleOfTheSystemHasItsLineAndAnUnchartedGalaxyKeepsItsFacts()
        {
            var screen = Open(Desk());
            screen.SeeAll = true;
            screen.Pose(5f, "Universe-kilns");
            Assert.AreEqual("HEAT: ENGINES SLOW", Lines(screen)["Rule"]);
            screen.SeeAll = false;
            screen.Pose(5f, "Universe-kilns");
            CollectionAssert.AreEqual(new[] { "Uncharted" }, Lines(screen).Keys, "no charts: no facts, only the note");
            Assert.IsNull(Key(screen, "Set course"), "no way leads to another galaxy");
        }

        [Test]
        public void ThePickedStarKeepsItsNameInsideItsHexagonWhileThePlateShows()
        {
            var screen = Open(Desk());
            screen.Pose(5f, "Universe");
            foreach (var id in new[] { "narrows", "shallows", "sol" }) Assert.IsTrue(NameShown(screen, id), id);
            screen.Pose(5f, "Universe-narrows");
            Assert.IsTrue(NameShown(screen, "narrows"), "the picked star's own name stays readable");
            var hex = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Hex chase");
            var name = (RectTransform)screen.GetComponentsInChildren<UiText>(true).First(t => t.name == "Name narrows").transform;
            var r = name.rect;   // the capitals are the upper half of a line's rect
            foreach (var corner in new[] { new Vector2(r.xMin + 1, r.yMax), new Vector2(r.xMax - 1, r.yMax), new Vector2(r.xMin + 1, r.center.y), new Vector2(r.xMax - 1, r.center.y) })
            {
                var p = (Vector2)hex.InverseTransformPoint(name.TransformPoint(corner)) - hex.rect.center;
                Assert.LessOrEqual(Mathf.Abs(p.y) + Mathf.Abs(p.x) / 1.732f, hex.rect.height / 2f + 1f, "the name lies inside the hexagon");
            }
            Assert.IsTrue(NameShown(screen, "lastlight"), "a name far from the plate stays");
        }

        [Test]
        public void TheOrdersOfASystemAreOnItsCardInOrangeAndYourOwnSystemHasLookCloser()
        {
            var hud = Desk();
            OrdersOn(hud);
            var screen = Open(hud);
            screen.Pose(5f, "Universe-fence");
            Assert.IsTrue(Lines(screen).ContainsKey("Order c1"));
            var text = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Line Order c1").GetComponentInChildren<UiText>();
            Assert.AreEqual((Color)Palette.ChosenText, (Color)text.Color);
            screen.Pose(5f, "Universe-sol");
            var lines = Lines(screen);
            Assert.IsTrue(lines.ContainsKey("Order c0") && lines["Here"] == "YOU ARE HERE" && !lines.ContainsKey("Jumps"));
            Assert.IsNotNull(Key(screen, "Look closer"));
            Assert.IsNull(Key(screen, "Set course"));
        }

        [Test]
        public void OnAPhoneTheCardWritesAtSizeTwoStaysOnTheStageAndTheKeysAreAFingerHigh()
        {
            var hud = Game();
            OrdersOn(hud);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            var screen = Open(hud);
            foreach (var tab in new[] { "Universe-breakers", "Universe-fence", "Universe-narrows" })
            {
                screen.Pose(5f, tab);
                foreach (var more in new[] { "More", "Less" })
                {
                    var plate = screen.GetComponentsInChildren<RectTransform>(true).Single(r => r.name.StartsWith("Plate of ", System.StringComparison.Ordinal));
                    var stage = ((RectTransform)screen.transform).rect;
                    Assert.LessOrEqual(-plate.anchoredPosition.y + plate.rect.height, stage.height, tab + " fits its stage");
                    Assert.LessOrEqual(plate.anchoredPosition.x + plate.rect.width, stage.width, tab);
                    foreach (var line in plate.GetComponentsInChildren<RectTransform>(true).Where(r => r.name.StartsWith("Line ", System.StringComparison.Ordinal)))
                        foreach (var t in line.GetComponentsInChildren<UiText>(true)) Assert.GreaterOrEqual(t.Size, 2f, tab + ": " + line.name);
                    foreach (var b in plate.GetComponentsInChildren<Button>(true)) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, hud.Slots.TapMin, tab + ": " + b.name);
                    Key(screen, more).onClick.Invoke();
                }
            }
        }

        [Test]
        public void OnThePhoneNoAnswerIsLostItIsOnOneOfTheTwoFacesOfTheCard()
        {
            var hud = Game();
            OrdersOn(hud);
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 844, 390, true);
            var screen = Open(hud);
            foreach (var (tab, station) in new[] { ("Universe-fence", "STILE STATION"), ("Universe-narrows", "RIME STATION") })
            {
                screen.Pose(5f, tab);
                var front = Lines(screen);
                Key(screen, "More").onClick.Invoke();
                var back = Lines(screen);
                Key(screen, "Less").onClick.Invoke();
                Assert.IsTrue(front.TryGetValue("Station", out var at) || back.TryGetValue("Station", out at), tab + ": the station");
                Assert.AreEqual(station, at);
                Assert.IsTrue(front.ContainsKey("Ores") || back.ContainsKey("Ores"), tab + ": the ores");
                StringAssert.EndsWith("| CALM", front["Foes"], tab);
                StringAssert.Contains("NO JUMP DRIVE YET", front["Jumps"]);
            }
        }
    }
}
