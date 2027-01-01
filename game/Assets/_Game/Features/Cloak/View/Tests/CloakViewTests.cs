using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Cloak.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Cloak.View.Tests
{
    /// <summary>The cloak on the real game: its key is there only with the skill and the module, switches it on, says what is missing, and the ship is an outline while it is on and itself after.</summary>
    public class CloakViewTests
    {
        GameRoot root;
        CloakView view;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            view = Object.FindAnyObjectByType<CloakView>();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        World World => root.Driver.Sim.World;

        /// <summary>The skill, the module in the grid and that much xenon.</summary>
        void Equip(int xenon)
        {
            World.Perks.Set(1, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.Cloak });
            Locker.Of(World, 1).Items.Add("cloak", 1, 1);
            root.Driver.Sim.Send(new Command("fit.place:cloak:1", 1, new Vec2(2, 0)));
            root.Driver.Step(1);
            Assert.IsTrue(CloakFeature.Has(World, 1), "fitted");
            World.Find<Xenon>().Set(1, new Xenon { Units = xenon });
            view.Draw(0f);
        }

        [Test]
        public void TheKeySwitchesItOnAndTheShipIsAnOutlineUntilItEnds()
        {
            view.Draw(0f);
            Assert.IsNull(view.Key, "no cloak: no key");
            Equip(45);
            var ship = root.GetComponentsInChildren<MeshRenderer>(true).Concat(Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)).ToArray();
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Draw(.1f);
            Assert.IsTrue(Cloaked.Is(World, 1) && view.Ghost);
            Assert.IsTrue(ship.Any(r => r && r.sharedMaterial && r.sharedMaterial.shader.name == "GD/Cloak"));
            var key = (RectTransform)view.Key.transform;
            Assert.LessOrEqual(-key.anchoredPosition.y + key.sizeDelta.y, view.Root.Height - 44, "clear of the web page's fullscreen key");
            StringAssert.AreEqualIgnoringCase("30 s", view.Key.Label);
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            view.Draw(.1f);
            Assert.IsFalse(view.Ghost || ship.Any(r => r && r.sharedMaterial && r.sharedMaterial.shader.name == "GD/Cloak"), "its own materials are back");
        }

        [Test]
        public void APaintPutOnWhileHiddenShowsWhenTheCloakEnds()
        {
            root.Driver.Sim.Send(new Command("debug.lode", 1, new Vec2(50000, 0)));
            root.Driver.Step(1);
            Equip(45);
            var ship = Object.FindAnyObjectByType<GD.Core.View.BodyViews>().Of(1);
            Color[] Colours() => ship.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.HasProperty("baseColorFactor")).Select(m => m.GetColor("baseColorFactor")).ToArray();
            root.Draw();
            var before = Colours();
            void Order(string type) { root.Driver.Sim.Send(new Command(type, 1)); root.Driver.Step(2); root.Draw(); view.Draw(.1f); }
            Order(CloakFeature.Switch);
            var dock = Enumerable.Range(1, World.NextId - 1).First(i => World.Docks.Has(i) && World.Bodies.Has(i));
            World.Bodies.Set(1, Body.At(World.Bodies.Get(dock).Pos));
            var lode = Wallet.FreeOf(World, 1);
            Order("paint.buy:blue");
            Assert.Less(Wallet.FreeOf(World, 1), lode, "bought");
            Order("paint.set:blue");
            Assert.IsTrue(view.Ghost);
            Order(CloakFeature.Switch);
            Assert.IsFalse(view.Ghost);
            CollectionAssert.AreNotEqual(before, Colours(), "the new paint shows");
        }

        [Test]
        public void WithTooLittleXenonThePressSaysSo()
        {
            Equip(3);
            view.Key.Button.onClick.Invoke();
            World.Find<Xenon>().Set(1, new Xenon { Units = 3 });
            root.Driver.Step(1);
            view.Draw(.1f);
            Assert.IsFalse(Cloaked.Is(World, 1));
            Assert.IsTrue(view.LineShown);
        }

        [Test]
        public void AShipAdriftIsAnOutlineAndTheKeyStaysTheCloaks()
        {
            var adrift = new Cloaked { Left = int.MaxValue, Adrift = true };   // what the Drift Sac writes (DriftSacTests)
            World.Cloaks.Set(1, adrift);
            view.Draw(.1f);
            Assert.IsTrue(view.Ghost, "an outline");
            Assert.IsNull(view.Key, "no cloak: no key");
            Equip(45);
            World.Cloaks.Set(1, adrift);
            view.Draw(.1f);
            Assert.IsTrue(view.Ghost && !view.Key.On, "the cloak's key is still to be pressed");
            view.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            Assert.IsTrue(Cloaked.Is(World, 1) && !World.Cloaks.Get(1).Adrift, "and a press puts the cloak on");
        }
    }
}
