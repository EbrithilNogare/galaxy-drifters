using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>Which module a pointer is on in the Fit picture (playtest 4: a click on a fitted module took out another one). The picture is 3D, so a module stands above the floor tile it is on and its picture is
    /// shifted up the screen from that tile (more the lower the camera): a click on what the player sees must pick that module, whatever the camera angle (data/fit.json viewAngle, 80 by default; the tests also run
    /// the old 45) and on any layer (a deck, the hull). The tests project points of the module's own model through the picture's camera onto the screen, as a pointer would meet them, and ask the screen.</summary>
    public class FitPickTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            FitScreen.ViewAngle = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void EveryModuleThatIsNoRectangleLiesOnItsOwnCellsWhenItIsTurned()
        {
            foreach (var kind in GameData.Load().Get(ModuleKind.Topic()))
            {
                if (kind.Cells == null) continue;
                var lie = ModuleLie.Of(kind, true);
                Assert.IsTrue(ModuleLie.Lands(kind, Mathf.RoundToInt(lie.Degrees / 90f), lie.Mirrored), kind.Id);
                if (kind.Id == "lightless" || kind.Id == "budding") Assert.IsTrue(lie.Mirrored, kind.Id + " is not its own mirror image");
                if (kind.Id == "silkcargo") Assert.AreEqual((270f, false), (lie.Degrees, lie.Mirrored), "as it always lay");
            }
        }

        [TestCase("lightless", true, -1f)]
        [TestCase("lightless", false, 1f)]
        [TestCase("silkcargo", true, 1f)]
        public void ATurnedModuleThatIsNotItsOwnMirrorImageIsDrawnMirrored(string module, bool turned, float side)
        {
            var save = new SaveData { Flying = "mili" };
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked(module, 1, 1));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed(module, 1, 0, turned) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var hud = Game(out _);
            hud.Open("Fit");
            var drawn = System.Array.Find(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None), t => t.name.StartsWith("module_" + module, System.StringComparison.Ordinal) && t.GetComponentInChildren<Renderer>());
            Assert.IsTrue(drawn, "the fitted module stands in the picture");
            Assert.AreEqual(side, Mathf.Sign(drawn.localScale.x));
            hud.Close();
        }

        internal static HudView Game(out GameRoot root)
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

        /// <summary>The Max Fighter (two decks of 4 × 7) with a 2 × 2 shield, a 1 × 2 cargo, a repair bot beside them, a generator, a laser and a thruster fitted.</summary>
        internal static HudView Fitted(out GameRoot root, out FitRules rules, out List<Placed> fitting)
        {
            var hud = Game(out root);
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).Class = "maxf";
            root.Driver.Step(2);
            var stock = Locker.Of(sim.World, 1).Items;
            stock.Add("shield", 3, 1); stock.Add("cargo", 2, 1); stock.Add("repair", 1, 2); stock.Add("generator", 2, 1); stock.Add("laser", 1, 2); stock.Add("thruster", 1, 1);
            void Put(string module, int mark, int cell) => sim.Send(new Command(FitFeature.PlaceOf(module, mark), 1, new Vec2(cell, 0)));
            Put("shield", 3, 0); Put("cargo", 2, 2); Put("repair", 1, 3); Put("repair", 1, 7); Put("generator", 2, 9); Put("laser", 1, 60); Put("laser", 1, 61); Put("thruster", 1, 56);
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            var data = GameData.Load();
            rules = new FitRules(data);
            fitting = FitFeature.Of(sim.World.Find<Fitted>().Get(1), "maxf");
            Assert.GreaterOrEqual(fitting.Count, 7, "the test's fitting was made");
            return hud;
        }

        static IEnumerable<Vector3> Points(Bounds b)
        {
            yield return b.center;
            var top = b.center + Vector3.up * b.extents.y;
            yield return top;
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) yield return top + new Vector3(sx * b.extents.x * .6f, 0f, sz * b.extents.z * .6f);
        }

        void Check(FitScreen screen, FitRules rules, List<Placed> fitting, string what, int minimum)
        {
            var shape = rules.Ship("maxf").Shape;
            var models = screen.Models();
            Assert.GreaterOrEqual(models.Count, minimum, what + ": the fitted modules are drawn");
            foreach (var (cell, box) in models)
            {
                var module = rules.At(shape, fitting, cell);
                Assert.GreaterOrEqual(module, 0, $"{what}: cell {cell} holds a module");
                foreach (var p in Points(box))
                {
                    var hit = screen.PlaceAt(screen.ScreenOf(p, null), null);
                    Assert.AreEqual(module, rules.At(shape, fitting, hit), $"{what}: the point {p - box.center} of {fitting[module].Module} (cell {cell}) picked cell {hit}, which is {(rules.At(shape, fitting, hit) is var i && i >= 0 ? fitting[i].Module : "nothing")}");
                }
            }
        }

        /// <summary>The whole ship is inside the picture: nothing of it is cut off by the screen's shape.</summary>
        static void Whole(FitScreen screen, string what)
        {
            var cam = GameObject.Find("Fit picture camera").GetComponent<Camera>();
            var box = ModelParts.BoundsOf(screen.ShipCopy.gameObject);
            for (var i = 0; i < 8; i++)
            {
                var at = cam.WorldToViewportPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                Assert.That(at.x, Is.InRange(0f, 1f), what + ": the ship's side is cut");
                Assert.That(at.y, Is.InRange(0f, 1f), what + ": the ship's end is cut");
            }
        }

        [TestCase(80f, 0, 0)]
        [TestCase(65f, 0, 0)]
        [TestCase(80f, 1600, 1200)]
        [TestCase(80f, 1024, 768)]
        [TestCase(80f, 1920, 1200)]
        public void AClickOnAFittedModulePicksThatModelOnADeckAndOnTheHull(float angle, int width, int height)
        {
            FitScreen.ViewAngle = angle;
            var hud = Fitted(out _, out var rules, out var fitting);
            if (width > 0) hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, false);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            Whole(screen, $"{width}x{height} deck 1");
            Check(screen, rules, fitting, $"{angle}° {width}x{height} deck 1", 5);
            screen.ShowLayer(rules.Ship("maxf").Shape.Floors);
            Whole(screen, $"{width}x{height} hull");
            Check(screen, rules, fitting, $"{angle}° {width}x{height} hull", 2);
        }

        [Test]
        public void TheGunsShowOnTheHullOnlyWhateverTheOrderOfLayers()
        {
            var hud = Fitted(out _, out var rules, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            var hull = rules.Ship("maxf").Shape.Floors;
            foreach (var layer in new[] { hull, 1, 0, 1, hull, 1, hull, 0, hull, 0, 1 })
            {
                screen.ShowLayer(layer);
                Assert.AreEqual(layer == hull ? 2 : 0, screen.VisibleModels("laser", 1), $"layer {layer}: the two lasers show on the hull and on no deck");
            }
        }

        [Test]
        public void ABareFloorPointStillPicksItsTile()
        {
            var hud = Fitted(out _, out var rules, out _);
            hud.Open(FitView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<FitScreen>();
            screen.ShowLayer(0);
            foreach (var (cell, at) in screen.Places())
                if (cell < rules.Ship("maxf").Shape.Inner && screen.Models().TrueForAll(m => m.cell != cell && !m.box.Contains(at)))
                    Assert.AreEqual(cell, screen.PlaceAt(screen.ScreenOf(at, null), null), "the middle of an empty tile picks it");
        }
    }
}
