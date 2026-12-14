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
        public void AScreenOpensWithItsTitleAndClosesAgain()
        {
            var hud = Game(out _);
            hud.Open("Lab");
            Assert.AreEqual("Lab", hud.OpenScreen);
            Assert.Greater(hud.FrameRoot.Art.childCount, 0);
            hud.Close();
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
        public void TheZoomStaysBetweenTheLimitsAndStartsAtOne()
        {
            Game(out var root);
            var cam = Object.FindAnyObjectByType<GameCamera>();
            var tuning = CameraTuning.Of(GameData.Load());
            Assert.AreEqual(1f, cam.Zoom);
            Assert.AreEqual(tuning.ZoomMin, cam.SetZoom(0f));
            Assert.AreEqual(tuning.ZoomMax, cam.SetZoom(100f));
            var near = cam.transform.position.y;
            cam.SetZoom(1f);
            Assert.AreEqual(GameCamera.Height, cam.transform.position.y, 1e-3f, "zoom 1 is where the camera always was");
            Assert.Greater(near, GameCamera.Height);
        }
    }
}
