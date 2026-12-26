using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Mining.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Mining.View.Tests
{
    /// <summary>The cargo window on the real game: it opens from the HUD's cargo row, shows what the hold has on the honeycomb, follows it, and stays inside the screen.</summary>
    public class CargoWindowTests
    {
        GameRoot root;
        CargoWindow window;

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
            window = Object.FindAnyObjectByType<CargoWindow>();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Stock Items => root.Driver.Sim.World.Find<Hold>().Get(1).Items;

        [Test]
        public void TheHoneycombHasACellForEveryOreAndIsFullOnlyWhenTheHoldIs()
        {
            Assert.AreEqual(HoldGrid.Cells, HoldGrid.Places().Distinct().Count());
            var items = new Stock(new[] { "iron", "cobalt", "copper" });
            Assert.IsTrue(HoldGrid.Fill(items, 1000).All(c => c == -1));
            items.Add("iron", 1); items.Add("copper", 700);
            var cells = HoldGrid.Fill(items, 100000);
            Assert.AreEqual((1, 1), (cells.Count(c => c == 0), cells.Count(c => c == 2)), "a little of each still shows");
            cells = HoldGrid.Fill(items, 702);
            Assert.AreEqual((1, 59, 1), (cells.Count(c => c == 0), cells.Count(c => c == 2), cells.Count(c => c == -1)), "one piece of room: one dark cell");
            Assert.AreEqual(2, cells[0], "the most lies at the bottom");
            Assert.IsFalse(HoldGrid.Fill(items, 701).Contains(-1));
        }

        [Test]
        public void ThePressOnTheRowOpensItAndItFollowsTheHold()
        {
            var hud = Object.FindAnyObjectByType<GD.Features.Hud.View.HudView>();
            var key = hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b => b.name == "Cargo key");
            Items.Clear();
            key.onClick.Invoke();
            Assert.IsTrue(window.Open);
            Items.Add("copper", 5);
            window.Refresh();
            Assert.IsTrue(window.Rows.Any(r => r.StartsWith("Copper 5", System.StringComparison.Ordinal)), string.Join(", ", window.Rows));
            window.Choose("copper");
            Assert.AreEqual("copper", window.Chosen);
            key.onClick.Invoke();
            Assert.IsFalse(window.Open);
        }

        [Test]
        public void AnOreShowsTheOrderThatStillMissesSome()
        {
            var wants = new System.Collections.Generic.List<CargoWant> { new CargoWant("iron", "c0", 500, 500), new CargoWant("iron", "c1", 190, 200), new CargoWant("copper", "m", 5, 5) };
            Assert.IsTrue(CargoWindow.Want(wants, "iron", out var want));
            Assert.AreEqual("c1", want.Order);
            Assert.IsTrue(CargoWindow.Want(wants, "copper", out want) && want.Have == want.Need);
            Assert.IsFalse(CargoWindow.Want(wants, "quartz", out _));
        }

        [Test]
        public void TheListStaysWhereItWasScrolledTo()
        {
            var hud = Object.FindAnyObjectByType<GD.Features.Hud.View.HudView>();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            hud.DrawThrough(cam, 844, 390, true);
            foreach (var id in new[] { "iron", "cobalt", "copper", "quartz", "titanium" }) Items.Add(id, 10);
            window.Show(true);
            window.DrawThrough(cam, 844, 390, true);
            var scroll = window.Card.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            scroll.content.anchoredPosition = new Vector2(0f, 40f);
            scroll.onValueChanged.Invoke(Vector2.zero);
            window.Choose("titanium");
            Assert.AreEqual(40f, window.Card.GetComponentsInChildren<UnityEngine.UI.ScrollRect>().Last().content.anchoredPosition.y, 1f);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(667, 375, true)]
        public void WithALedgerEveryOreHasAKeyThatSellsItAndWithoutOneNoneHas(int w, int h, bool big)
        {
            var hud = Object.FindAnyObjectByType<GD.Features.Hud.View.HudView>();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            var world = root.Driver.Sim.World;
            UnityEngine.UI.Button[] Keys() => window.Card.GetComponentsInChildren<UnityEngine.UI.Button>(true).Where(b => b.name.StartsWith("Sell ", System.StringComparison.Ordinal)).ToArray();
            world.Bodies.Get(1) = Body.At(new Vec2(-300f, 0f));   // away from the station
            hud.DrawThrough(cam, w, h, big);
            Items.Clear(); Items.Add("iron", 200); Items.Add("copper", 100);
            window.Show(true);
            window.DrawThrough(cam, w, h, big);
            Assert.IsEmpty(Keys(), "no Ledger: the window as it always was");
            world.Stats.Get(1).Remote = .7f;
            window.Refresh();
            CollectionAssert.AreEquivalent(new[] { "Sell iron", "Sell copper" }, Keys().Select(k => k.name));
            Assert.IsTrue(window.Rows.Any(r => r.StartsWith("Iron 200 +140", System.StringComparison.Ordinal)), string.Join(", ", window.Rows));
            if (big) foreach (var k in Keys()) Assert.GreaterOrEqual(((RectTransform)k.transform).sizeDelta.y, hud.Slots.TapMin, "a finger high");
            Assert.IsTrue(Keys().All(k => k.interactable));
            Assert.LessOrEqual(window.Card.anchoredPosition.x + window.Card.sizeDelta.x, window.Root.Width);
            world.Ships.Get(1).CombatUntil = root.Driver.Sim.Tick + 100;
            window.Refresh();
            Assert.IsTrue(Keys().All(k => !k.interactable), "not in a fight");
            Assert.AreEqual(2, Keys().Length);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(667, 375, true)]
        public void ItStaysInsideTheScreen(int w, int h, bool big)
        {
            var hud = Object.FindAnyObjectByType<GD.Features.Hud.View.HudView>();
            var cam = Object.FindAnyObjectByType<GameCamera>().Camera;
            hud.DrawThrough(cam, w, h, big);
            foreach (var id in new[] { "iron", "cobalt", "copper", "quartz" }) Items.Add(id, 10);
            window.Show(true);
            window.DrawThrough(cam, w, h, big);
            var at = window.Card.anchoredPosition; var size = window.Card.sizeDelta;
            Assert.IsTrue(at.x >= 0 && at.x + size.x <= window.Root.Width && -at.y + size.y <= window.Root.Height, at + " " + size + " in " + window.Root.Width + " x " + window.Root.Height);
        }
    }
}
