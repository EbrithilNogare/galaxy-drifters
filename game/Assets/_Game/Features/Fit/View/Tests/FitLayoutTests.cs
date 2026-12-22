using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using NUnit.Framework;
using System.Linq;
using UnityEngine.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>What the Fit screen draws at its left and right (playtest 5): the floor keys top down, the module list under Inner, Engines and Lasers, and the least size of a key and a list tile on a phone.</summary>
    public class FitLayoutTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        sealed class Rig
        {
            public HudView Hud;
            public GameRoot Root;
            public FitScreen Screen;
        }

        static Rig Open()
        {
            var rig = new Rig { Hud = FitPickTests.Fitted(out var root, out _, out _), Root = root };
            var items = Locker.Of(root.Driver.Sim.World, 1).Items;
            items.Add("repair", 1, 1); items.Add("thruster", 1, 1); items.Add("laser", 1, 1);
            rig.Hud.Open(FitView.Screen);
            rig.Screen = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            return rig;
        }

        [Test]
        public void TheFloorKeysReadFromTheHullDownToFloorOne()
        {
            var rig = Open();
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, rig.Screen.KeyLayers, "Max Fighter: Hull, 2, 1");
            rig.Root.Driver.Sim.World.Ships.Get(1).Class = "nano";
            rig.Root.Driver.Step(2);
            Snapshot.DrawAll(rig.Root);
            rig.Hud.Close();
            rig.Hud.Open(FitView.Screen);
            var nano = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            CollectionAssert.AreEqual(new[] { 1, 0 }, nano.KeyLayers, "a one-floor ship: Hull, 1");
        }

        [Test]
        public void TheListIsGroupedUnderInnerEnginesAndLasers()
        {
            var rig = Open();
            CollectionAssert.AreEqual(new[] { "Inner", "Engines", "Lasers" }, rig.Screen.Headings);
        }

        [Test]
        public void EveryTilesPictureHasAtLeastAsManyPixelsAsItTakesOnTheScreen()
        {
            var rig = Open();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            foreach (var (w, h, big) in new[] { (1920, 1080, false), (2532, 1170, true), (3840, 2160, false), (1280, 720, false) })
            {
                rig.Hud.Close();
                rig.Hud.DrawThrough(cam, w, h, big);
                rig.Hud.Open(FitView.Screen);
                var scale = rig.Hud.FrameRoot.Canvas.scaleFactor;
                var pictures = rig.Hud.FrameRoot.GetComponentsInChildren<RawImage>(true).Where(i => i.name == "Picture" && i.texture && i.texture.name == "Module sheet").ToList();
                Assert.IsNotEmpty(pictures, "the list's tiles show the sheet");
                foreach (var picture in pictures)
                {
                    var shown = ((RectTransform)picture.transform).sizeDelta * scale;
                    var drawn = new Vector2(picture.uvRect.width * picture.texture.width, picture.uvRect.height * picture.texture.height);
                    Assert.That(drawn.x, Is.GreaterThanOrEqualTo(shown.x - 1f), $"{w}x{h}: {drawn} pixels shown {shown} large");
                    Assert.That(drawn.y, Is.GreaterThanOrEqualTo(shown.y - 1f), $"{w}x{h}: {drawn} pixels shown {shown} large");
                }
                var sheet = (RenderTexture)pictures[0].texture;
                Assert.That(Mathf.Max(sheet.width, sheet.height), Is.LessThanOrEqualTo(4096));
                Assert.That(sheet.antiAliasing, Is.GreaterThan(1), "smooth edges");
            }
        }

        static System.Collections.Generic.List<RawImage> ListPictures(Rig rig) =>
            rig.Screen.GetComponentsInChildren<RawImage>(true).Where(i => i.name == "Picture" && i.texture && i.texture.name == "Module sheet").ToList();

        [Test]
        public void TheModuleInHandIsTheCardsPictureAtTheCardsSize()
        {
            var rig = Open();
            var cards = ListPictures(rig);
            rig.Screen.Input.Pick = (p, c) => -1;
            rig.Screen.Input.OverList = (p, c) => true;
            rig.Screen.Input.Press(FitInput.Origin.List, "laser", 1, new Vector2(500f, 0f), null);
            rig.Screen.Input.Move(new Vector2(440f, 0f));
            var ghost = rig.Screen.transform.Find("Ghost").GetComponentInChildren<RawImage>(true);
            var card = cards.Single(c => c.uvRect == ghost.uvRect && !c.transform.IsChildOf(ghost.transform.parent));
            Assert.AreSame(card.texture, ghost.texture);
            Assert.That(Vector2.Distance(((RectTransform)card.transform).sizeDelta, ((RectTransform)ghost.transform).sizeDelta), Is.LessThan(.5f), "as large as on its card");
        }

        [Test]
        public void ClosingTheScreenReleasesTheModulePictures()
        {
            var rig = Open();
            var sheet = (RenderTexture)ListPictures(rig)[0].texture;
            rig.Screen.Stop();
            Assert.IsFalse(sheet, "the sheet's texture is gone with the last screen");
            rig.Hud.Close();
            rig.Hud.Open(FitView.Screen);
            rig.Screen = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            Assert.IsNotEmpty(ListPictures(rig), "made again on the next opening");
        }

        [Test]
        public void OnAPhoneKeysAndListTilesAreAtLeastAFingerTall()
        {
            foreach (var tapMin in new[] { 56, 72 })
            {
                Assert.GreaterOrEqual(FitScreen.KeyHeight(true, tapMin), tapMin);
                foreach (var inner in new[] { 120, 150, 200, 260, 330 })
                {
                    var cols = FitScreen.Columns(inner, 5, tapMin, true);
                    Assert.GreaterOrEqual((inner - (cols - 1) * 5) / cols, Mathf.Min(tapMin, inner), $"tap {tapMin}, list {inner} wide: {cols} across");
                }
            }
        }
    }
}
