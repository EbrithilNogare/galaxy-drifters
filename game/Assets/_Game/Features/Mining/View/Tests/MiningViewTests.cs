using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Mining.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Mining.View.Tests
{
    /// <summary>Mining's View on the real models and data: the model list is current, a rock is as big as its richness says and glows in its mineral's colour on all three
    /// vein materials, the game draws the rocks of the data, and the pickup shows ore leaving the veins before the rock falls apart.</summary>
    public class MiningViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            return root;
        }

        static ModelSet Set() => AssetDatabase.LoadAssetAtPath<ModelSet>(MiningSetup.Asset);

        [Test]
        public void TheModelListHasEveryModelTheDataNames()
        {
            Assert.NotNull(Set(), $"{MiningSetup.Asset} is missing: run ProjectSetup");
            var wanted = MiningSetup.Wanted();
            CollectionAssert.AreEqual(wanted, Set().models.Select(e => e.id).ToArray(), "out of date: run ProjectSetup");
            foreach (var id in wanted) Assert.NotNull(Set().Find(id), $"no model {id}.glb under Art/Models");
        }

        [TestCase(2), TestCase(3), TestCase(4)]
        public void ARockIsAsWideAsItsCellsAndItsThreeVeinMaterialsGlowInIronsColour(int cells)
        {
            var iron = Resource.Find(GameData.Load(), "iron");
            ColorUtility.TryParseHtmlString(iron.Color, out var glow);
            var rock = RockView.Create(1, Set().Find($"ore_{iron.Look}_{cells}"), glow, Set().Find("piece_ore"), new GameObject[0]);
            var size = ModelParts.BoundsOf(rock.Root.gameObject).size;
            Assert.AreEqual(cells, Mathf.Max(size.x, size.z), 0.1f, "2, 3 or 4 cells across (docs/design/02-resources.md)");
            var seen = 0;
            foreach (var r in rock.Root.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.name.StartsWith("vein")) continue;
                    var e = m.GetColor("emissiveFactor");
                    Assert.Greater(e.r, e.b * 2f, $"{m.name} glows orange-red like iron, not white");
                    seen++;
                }
            Assert.GreaterOrEqual(seen, 3, "vein, vein_hot and vein_dark are all on the model");
        }

        [Test]
        public void ARockTheShipFliesToGetsFourCornersANewClickMovesThemToTheNewRockAndTheyGoWhenTheTargetIsGone()
        {
            var root = Game();
            var view = Object.FindAnyObjectByType<MiningView>();
            var sim = root.Driver.Sim;
            view.Draw();
            Assert.AreEqual(0, view.Marks.Shown, "nothing asked for: no corners");
            sim.Send(new Command(Pickups.Take, 8));
            root.Driver.Step(1);
            view.PoseTime = 50f;
            view.Draw();
            Assert.AreEqual(1, view.Marks.Shown, "the rock flown to");
            Assert.NotNull(view.Marks.Of(8));
            sim.Send(new Command(Pickups.Take, 9));   // a new click replaces the old one: the ship flies only to the last rock clicked
            root.Driver.Step(1);
            view.Draw();
            Assert.AreEqual(1, view.Marks.Shown, "one rock at a time: no queue");
            Assert.IsNull(view.Marks.Of(8), "the first rock lost its corners");
            var near = view.Marks.Of(9);
            Assert.NotNull(near);
            Assert.That(near.parent, Is.SameAs(near.GetComponentInParent<GD.UI.UiRoot>().Full), "the corners follow a rock, so they sit on the whole screen, not the safe area");
            view.Marks.Tag("HOLD FULL", new Vector2(100f, 100f), 6f, 1080, Color.white);
            Assert.That(view.Marks.TagParent, Is.SameAs(near.parent), "the HOLD FULL tag follows the ship: on the whole screen too");
            view.Marks.Tag(null, default, 0, 0, default);
            Assert.AreEqual(8, near.GetComponent<GD.UI.UiRects>().Rects.Count, "four corners of two bars each");
            Assert.That(near.GetComponent<GD.UI.UiRects>().Rects[0].c.r, Is.GreaterThan(0), "the corners are drawn");
            view.PoseTime = 50.05f;
            view.Draw();
            var closing = near.sizeDelta.x;
            view.PoseTime = 52f;
            view.Draw();
            Assert.Greater(closing, near.sizeDelta.x, "they snap in: bigger at first, then the size of the rock");
            sim.Send(new Command(Pickups.Cancel, 1));
            root.Driver.Step(1);
            view.Draw();
            Assert.AreEqual(0, view.Marks.Shown, "no longer the target: the corners are gone");
            view.PoseTime = null;
        }

        [Test]
        public void TheGameDrawsTheRocksOfTheDataAndThePickupLetsPiecesFlyBeforeItBreaksUp()
        {
            var root = Game();
            var view = Object.FindAnyObjectByType<MiningView>();
            view.Draw();
            var sim = root.Driver.Sim;
            Assert.GreaterOrEqual(view.Rocks, 8, "the 8 rocks of data/rocks.json are all near the start");
            var rim = new Vec2(-160, 9);   // the west rim of the system (decisions 2026-12-15): the field's east side is out of reach from there
            sim.World.Bodies.Get(1) = Body.At(rim);
            view.Draw();
            var far = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Find<Rock>().Has(id) && (sim.World.Bodies.Get(id).Pos - rim).Length > 160f).ToList();
            Assert.IsNotEmpty(far);
            Assert.IsTrue(far.All(id => !root.Bodies.Of(id) || !root.Bodies.Of(id).gameObject.activeInHierarchy), "rocks far away are not shown (data/mining.json near)");
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            view.Draw();
            sim.World.Pickups.Get(8).Taken = sim.Tick;
            var rock = root.Bodies.Of(8);
            view.Draw();
            Assert.LessOrEqual(rock.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("piece_ore") && t.gameObject.activeInHierarchy), 2, "hardly anything has left the veins at the first instant (a piece and its model node)");
            root.Driver.Step(12);   // about a third of the break-up: a few pieces are on their way
            view.Draw();
            Assert.Greater(rock.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("piece_ore") && t.gameObject.activeInHierarchy), 0);
            root.Driver.Step(20);
            view.Draw();
            Assert.Greater(rock.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("stone_") && t.gameObject.activeInHierarchy), 0, "the empty rock is stones now");
        }
    }
}
