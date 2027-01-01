using System.Linq;
using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View.Tests
{
    /// <summary>The HUD on the real game: the features' numbers are on it, the menu grows over the station, a screen opens and closes, a phone's buttons are tall enough to tap,
    /// and the zoom stays between the limits of data/camera.json.</summary>
    public class HudViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static HudView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        /// <summary>The user, 2027-01-01: P, O, I, U... are the menu keys from right to left, M the Map; the same letter closes the screen again.</summary>
        [Test]
        public void TheLettersOpenTheScreensFromRightToLeftAndCloseThemAgain()
        {
            var hud = Game(out var root);
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(new Vec2(0f, 420f));
            root.Driver.Step(2); hud.Draw(); hud.Draw();
            CollectionAssert.AreEqual(new[] { "P Settings", "O Missions", "I Lab", "U Fit", "Y Garage", "T Trade", "M Map" }, HudView.Shortcuts.Select(s => s.letter + " " + s.screen));
            foreach (var (letter, id) in HudView.Shortcuts)
            {
                hud.Press(letter);
                if (id == "Trade" || id == "Garage") { Assert.IsNull(hud.OpenScreen, id + " only over a station"); continue; }
                Assert.AreEqual(id, hud.OpenScreen);
                hud.Press(letter);
                Assert.IsNull(hud.OpenScreen, id + " is closed by its own letter");
            }
            hud.Press(HudView.Shortcuts[0].letter); hud.Press(HudView.Shortcuts[1].letter);
            Assert.AreEqual("Missions", hud.OpenScreen, "another letter changes the screen");
            hud.Close();
        }

        [Test]
        public void EveryFeaturesNumberIsOnTheHudAndAFeatureThatIsNotThereLeavesNoBar()
        {
            var hud = Game(out _);
            for (var i = 0; i < 4; i++) Assert.IsTrue(hud.BarShown(i), "HP, shield, energy (the battery) and cargo");
            Assert.IsNotNull(hud.Slots.Rank?.Invoke(7), "the levels feature gives the badge its rank");
            Assert.AreEqual("K", hud.Slots.Rank(7).Value.Letter, "level 7 is the second class (data/ranks.json)");
            var bare = new HudSlots();
            Assert.IsNull(bare.ReadStat(HudSlots.Hp, null, 1), "nobody put HP on it: no bar");
        }

        [Test]
        public void TradeAndGarageComeOnlyOverTheStation()
        {
            var hud = Game(out var root);
            Assert.AreEqual(4, hud.MenuButtons, "Fit, Lab, Missions, Settings (the Map opens from the round map)");
            var away = new[] { "Fit", "Lab", "Missions", "Settings" }.Select(hud.MenuKeyX).ToArray();
            Assert.IsTrue(float.IsNaN(hud.MenuKeyX("Trade")), "no Trade key away from the station");
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            Assert.AreEqual(MapKind.Station, marks[0].Kind);
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(marks[0].Pos);
            hud.Draw(); hud.Draw();
            Assert.IsTrue(hud.OverStation);
            Assert.AreEqual(6, hud.MenuButtons, "and Trade, Garage");
            CollectionAssert.AreEqual(away, new[] { "Fit", "Lab", "Missions", "Settings" }.Select(hud.MenuKeyX).ToArray(), "the keys you had stay put (decisions 2026-12-14)");
            Assert.Less(hud.MenuKeyX("Garage"), hud.MenuKeyX("Fit"), "the station's keys come on the left");
            Assert.Less(hud.MenuKeyX("Trade"), hud.MenuKeyX("Garage"));
        }

        [Test]
        public void TheSideOfTheMapTowardTheStationIsLitAndNoneOverIt()
        {
            var hud = Game(out var root);
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            for (var side = 0; side < 6; side++)
            {
                var angle = (30f + 60f * side) * Mathf.Deg2Rad;
                root.Driver.Sim.World.Bodies.Get(1) = Body.At(marks[0].Pos - new Vec2(Mathf.Sin(angle), Mathf.Cos(angle)) * 150f);
                hud.Draw();
                Assert.AreEqual(side, hud.StationSide);
            }
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(marks[0].Pos);
            hud.Draw();
            Assert.AreEqual(-1, hud.StationSide);
        }

        [Test]
        public void OnAPhoneTheStatusBlockIsAsFarFromTheLeftEdgeAsFromTheTopUnlessACameraIsInThatCorner()
        {
            var hud = Game(out _);
            const int w = 2532, h = 1170;
            float Left(params Rect[] cuts)
            {
                hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), w, h, true);
                hud.Root.Apply(w, h, true, SafeInset.Of(w, h, new Rect(141, 63, w - 141, h - 63), cuts));
                return hud.Root.InsetLeft + hud.Slots.StatusLeft;
            }
            Assert.AreEqual(10f, Left(new Rect(0, 400, 90, 370)), "beside the camera, not behind it");
            Assert.Greater(Left(new Rect(20, h - 100, 80, 80)), 70f, "past a camera in the corner itself");
        }

        [Test]
        public void TheMenuKeysSayTheirNamesOnlyWhereTheyCanBeRead()
        {
            Assert.IsFalse(MenuRow.Named(true, 2f), "never on a phone");
            Assert.IsTrue(MenuRow.Named(false, 1.4f), "a Full HD desktop");
            Assert.IsFalse(MenuRow.Named(false, 1f), "a small window");
        }

        [Test]
        public void AScreenOpensWithItsTitleAndClosesAgain()
        {
            var hud = Game(out _);
            hud.Open("Lab");
            Assert.AreEqual("Lab", hud.OpenScreen);
            Assert.Greater(hud.FrameRoot.Art.childCount, 0);
            Assert.IsNotNull(hud.FrameRoot.Full.Find("Dim"), "the dimmed backdrop covers the whole screen, not the safe area");
            Assert.IsNull(hud.FrameRoot.Art.Find("Dim"));
            hud.Close();
            Assert.AreEqual(0, hud.FrameRoot.Full.childCount, "and goes with the screen");
            Assert.IsNull(hud.OpenScreen);
            Assert.AreEqual(0, hud.FrameRoot.Art.childCount);
        }

        [Test]
        public void OnAPhoneEveryButtonIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game(out var root);
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            hud.Open("Lab");
            var buttons = hud.GetComponentsInChildren<Button>(true);
            Assert.Greater(buttons.Length, 6);
            foreach (var b in buttons) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, b.name);
        }

        [Test]
        public void OnAPhoneEveryKeyOfTheStationsScreensIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game(out var root);
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(marks[0].Pos);   // docked: Trade and Garage are there
            hud.Draw(); hud.Draw();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            foreach (var id in new[] { "Trade", "Garage", "Missions", "Map" })   // Fit and Lab draw the ship into a picture: their own tests (Lab) and the pictures check them
            {
                hud.Open(id);
                hud.Draw();
                var keys = hud.FrameRoot.GetComponentsInChildren<Button>(true);
                Assert.Greater(keys.Length, 1, id);
                foreach (var b in keys) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, $"{id}: {b.name}");
            }
            hud.Close();
        }

        [Test]
        public void TheZoomStartsFullyOutAndStaysBetweenTheLimits()
        {
            Game(out var root);
            var cam = Object.FindAnyObjectByType<GameCamera>();
            var tuning = CameraTuning.Of(GameData.Load());
            Assert.AreEqual(tuning.ZoomMax, cam.Zoom, "a new game starts at the furthest zoom");
            Assert.AreEqual(cam.ZoomMax, tuning.ZoomMax);
            Assert.Less(cam.ZoomMin, 1f, "the Nano comes closer than the normal height");
            Assert.AreEqual(cam.ZoomMin, cam.SetZoom(0f));
            Assert.AreEqual(tuning.ZoomMax, cam.SetZoom(100f));
            var near = cam.transform.position.y;
            cam.SetZoom(1f);
            Assert.AreEqual(GameCamera.Height, cam.transform.position.y, 1e-3f, "zoom 1 is where the camera always was");
            Assert.Greater(near, GameCamera.Height);
        }

        [Test]
        public void TheClosestZoomFollowsTheFlownShipsLengthAndNeverClipsIntoIt()
        {
            Game(out var root);
            var data = GameData.Load();
            var cam = Object.FindAnyObjectByType<GameCamera>();
            var tuning = CameraTuning.Of(data);
            var player = root.Driver.Sim.World.Ships.Get(1);
            Assert.AreEqual("nano", player.Class, "a new game flies the Nano");
            var nano = cam.ZoomMin;
            Assert.AreEqual(tuning.ZoomMax, cam.Zoom);
            var heights = HeightTuning.Of(data);
            foreach (var ship in data.Get(Ships.Topic()))
            {
                root.Driver.Sim.World.Ships.Get(1).Class = ship.Id;
                root.Draw();
                var want = tuning.ZoomMinFor(ship.Length, heights.Player, GameCamera.Fov, GameCamera.Height, GameCamera.Back);
                Assert.AreEqual(want, cam.ZoomMin, 1e-5f, $"{ship.Id}: the closest zoom is computed from its length {ship.Length}");
                Assert.AreEqual(cam.ZoomMin, cam.SetZoom(0f), ship.Id);
                // the ship's middle is at its drawn height; its length square to the view fills "fill" of the screen's height there
                var camera = cam.Camera;
                var middle = new Vector3(cam.Focus.x, heights.Player, cam.Focus.z);
                var centre = camera.WorldToViewportPoint(middle);
                Assert.AreEqual(0.5f, centre.x, 1e-3f, ship.Id); Assert.AreEqual(0.5f, centre.y, 1e-3f, $"{ship.Id}: the ship's middle is on the middle of the screen, not above it");
                var depth = Vector3.Dot(middle - camera.transform.position, camera.transform.forward);
                var seen = 2f * depth * Mathf.Tan(GameCamera.Fov * Mathf.Deg2Rad / 2f);
                Assert.AreEqual(ship.Length, seen * tuning.Fill, ship.Length * 0.01f, $"{ship.Id}: at the closest zoom its length is {tuning.Fill:0.##} of the screen");
                Assert.Greater(depth - ship.Length / 2f, camera.nearClipPlane * 2f, $"{ship.Id}: the camera stays clear of the ship (near plane {camera.nearClipPlane})");
            }
            Assert.Greater(cam.ZoomMin, nano, "the biggest class stops further out than the Nano");
            Assert.Less(cam.ZoomMin, cam.ZoomMax);
            // zoomed in to the Nano's closest, then boarding a big ship: the zoom is clamped out to the big ship's closest
            root.Driver.Sim.World.Ships.Get(1).Class = "nano";
            root.Draw();
            Assert.AreEqual(nano, cam.ZoomMin, 1e-5f);
            cam.SetZoom(0f);
            Assert.AreEqual(nano, cam.Zoom, 1e-5f);
            root.Driver.Sim.World.Ships.Get(1).Class = "maxt";
            root.Draw();
            Assert.AreEqual(cam.ZoomMin, cam.Zoom, 1e-5f, "the zoom moved into the new range");
            Assert.Greater(cam.Zoom, nano);
        }
    }
}
