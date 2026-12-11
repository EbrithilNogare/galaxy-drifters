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
        public void TheGameDrawsTheRocksOfTheDataAndThePickupLetsPiecesFlyBeforeItBreaksUp()
        {
            var root = Game();
            var view = Object.FindAnyObjectByType<MiningView>();
            view.Draw();
            Assert.AreEqual(8, view.Rocks, "data/rocks.json");
            var sim = root.Driver.Sim;
            sim.World.Pickups.Get(6).Taken = sim.Tick;
            var rock = root.Bodies.Of(6);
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
