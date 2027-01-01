using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lab.Editor;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View.Tests
{
    /// <summary>The Lab screen on the real game: the room's model list is current; the screen opens on the standalone room with a display on every machine and no card; each gas shows only the stack of its collector's level
    /// (a shut one level 1, no liquid), its liquid as high as the tank is full and tinted in the gas's colour; a press on a display or a machine selects it (its card, the camera stays) and lights its gas's pipe; a key sends the Sim's
    /// command; the line of news says what came in while away; the dot of the Lab button; on a phone every key is a finger high.</summary>
    public class LabViewTests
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

        static LabScreen Open(HudView hud)
        {
            hud.Open(LabView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<LabScreen>();
            screen?.Tick(0f, true);
            return screen;
        }

        /// <summary>What a press at a share of a rect on the screen hits.</summary>
        static string Hit(LabScreen screen, Rect at, float x, float y)
        {
            var area = ((RectTransform)screen.transform).sizeDelta;
            return screen.HitAt((at.x + at.width * x) / area.x, (at.y + at.height * y) / area.y);
        }

        static LabRoom Room(GameRoot root) => LabFeature.RoomOf(root.Driver.Sim.World, 1);

        [Test]
        public void TheModelListHasTheRoom()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(LabSetup.Asset);
            Assert.NotNull(set, $"{LabSetup.Asset} is missing: run LabSetup");
            CollectionAssert.AreEqual(LabSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run LabSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
            Assert.AreEqual(LabSetup.Parts, AssetDatabase.GetAssetPath(set.parts), "lab_parts.glb fills the stacks and liquids: out of date, run LabSetup");
        }

        [Test]
        public void TheScreenOpensOnTheRoomAloneWithADisplayOnEveryMachineAndNoCard()
        {
            var screen = Open(Game(out _));
            Assert.IsNotNull(screen, "the Lab button opens the lab's own screen, not the HUD's 'not built yet'");
            CollectionAssert.AreEquivalent(new[] { "hydrogen", "helium", "neon", "xenon", "crafter", "rack", "store", "desk", "specimen" }, screen.DisplayIds.ToList());
            Assert.IsNull(screen.Chosen);
            Assert.AreEqual(Rect.zero, screen.CardRect);
            var copy = GameObject.Find("Lab picture ship");
            Assert.IsNotNull(copy, "the room is its own model");
            Assert.IsNotNull(copy.transform.Find("lab_crafter"), "the standalone room, not a ship");
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name.StartsWith("Lab picture", System.StringComparison.Ordinal));
            Assert.IsFalse(cam.orthographic);
            Assert.AreEqual(40f, cam.fieldOfView, .01f);
            Assert.AreEqual(45f, Vector3.Angle(cam.transform.forward, Vector3.down), .5f, "45 degrees from straight down");
            foreach (var id in screen.DisplayIds) Assert.Greater(screen.DisplayRect(id).width, 0f, id + " is in the picture");
        }

        [Test]
        public void EachGasShowsTheStackOfItsLevelAndItsLiquidIsTheGauge()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(18000), 1));   // on top of the start gas (40 H, 10 He): hydrogen 400/500, helium 190/300, neon and xenon shut
            root.Driver.Step(2);
            var screen = Open(hud);
            var room = Room(root);
            for (var g = 0; g < 4; g++)
            {
                Assert.AreEqual(1, screen.StackLevel(g), "level 1, or shut");
                for (var l = 2; l <= 10; l++) Assert.IsFalse(screen.StackShown(g, l), $"gas {g} level {l} is hidden");
            }
            Assert.AreEqual(400f / 500f, screen.LiquidShare(0), .01f);
            Assert.AreEqual(190f / 300f, screen.LiquidShare(1), .01f);
            Assert.AreEqual(0f, screen.LiquidShare(2), "a shut collector has no liquid");
            var tint = screen.LiquidTint(1); var full = LabLook.Of(GameData.Load()).LiquidBase;
            Assert.That(new[] { tint.r, tint.g, tint.b }, Is.EqualTo(new[] { full, full * 210 / 255f, full * 74 / 255f }).Within(.02f), "helium's liquid in helium's data colour (dimmed, so the grade keeps its hue)");
            room.Level[0] = 5; room.Level[1] = 3; room.Version++;   // another level shows another stack (the model and the data have ten)
            screen.Tick(0f, true);
            Assert.That((screen.StackLevel(0), screen.StackShown(0, 5), screen.StackShown(0, 1), screen.StackLevel(1)), Is.EqualTo((5, true, false, 3)));
        }

        [Test]
        public void EachMachineShowsTheLookOfItsLevel()
        {
            var screen = Open(Game(out var root));
            var room = Room(root);
            foreach (var id in new[] { "crafter", "rack", "store", "desk" }) Assert.AreEqual(1, screen.MachineLook(id), id);
            foreach (var id in new[] { "crafter", "rack", "store", "desk" }) room.Level[room.Plan.PartOf(id)] = 5;
            room.Version++;
            screen.Tick(0f, true);
            var copy = GameObject.Find("Lab picture ship").transform;
            foreach (var id in new[] { "crafter", "rack", "store", "desk" })
            {
                Assert.AreEqual(5, screen.MachineLook(id), id);
                for (var l = 1; l <= 5; l++) Assert.AreEqual(l == 5, copy.Find($"lab_{id}/lab_{id}_{l}").gameObject.activeSelf, $"{id} level {l}");
            }
            Assert.AreEqual("store", Hit(screen, screen.MachineRect("store"), .1f, .5f), "a press on the cells, left of the crafter's hood");
            Assert.AreEqual("crafter", Hit(screen, screen.MachineRect("crafter"), .5f, .7f), "a press on the crafter's bench");
        }

        [Test]
        public void TheLampsOverTheMachinesShineOnlyInThePictureAndTheWorldKeepsItsLight()
        {
            var hud = Game(out _);
            var before = Shader.GetGlobalVector("_GDDim"); var spots = Open(hud).Spots;
            Assert.That((spots.Count > 0, spots.Any(s => s.enabled), Shader.GetGlobalVector("_GDDim") == before), Is.EqualTo((true, false, true)), "off outside the picture");
        }

        [Test]
        public void TheRoomIsLitByItsLampsAndEachOpenTankByAGlowInItsGasColourAtTheLevelShown()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(18000), 1));   // neon and xenon stay shut
            root.Driver.Step(2);
            var screen = Open(hud);
            var lamps = screen.Lamps;
            Assert.That(lamps.Count, Is.EqualTo(43), "3 room lamps and a glow per gas and level (4 x 10)");
            Assert.That(lamps.Lit, Is.EqualTo(5), "the room's 3 and the glows of hydrogen and helium at level 1; shut tanks are dark");
            var helium = lamps.At("light_gas_helium_1");
            Color32 data = helium.color;
            Assert.That((data.r, data.g, data.b), Is.EqualTo(((byte)255, (byte)210, (byte)74)), "helium's data colour");
            Assert.That(lamps.At("light_gas_neon_1").enabled, Is.False);
            var room = Room(root);
            room.Level[0] = 5; room.Version++;
            screen.Tick(0f, true);
            Assert.That((lamps.At("light_gas_hydrogen_5").gameObject.activeInHierarchy, lamps.At("light_gas_hydrogen_1").gameObject.activeInHierarchy), Is.EqualTo((true, false)), "the glow follows the stack shown");
        }

        [TestCase(1920, 1080)]
        [TestCase(2048, 1536)]
        [TestCase(640, 480)]
        public void APressOnADisplayOrAMachineSelectsItShowsItsCardLightsItsPipeAndTheCameraStays(int width, int height)
        {
            var hud = Game(out _);
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, false);   // the picture's shape comes from the screen's: never the test machine's window
            var screen = Open(hud);
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name.StartsWith("Lab picture", System.StringComparison.Ordinal));
            var (at, turn) = (cam.transform.position, cam.transform.rotation);
            screen.Pick("helium");
            Assert.AreEqual("helium", screen.Chosen);
            Assert.AreNotEqual(Rect.zero, screen.CardRect, "a card opens");
            Assert.IsTrue(screen.PipeLit(1));
            Assert.IsFalse(screen.PipeLit(0));
            Assert.AreEqual((at, turn), (cam.transform.position, cam.transform.rotation), "a press selects; it never zooms");
            foreach (var id in screen.DisplayIds) Assert.AreEqual(id, Hit(screen, screen.DisplayRect(id), .5f, .5f), "a press on the display of " + id);
            foreach (var id in new[] { "hydrogen", "crafter" }) Assert.AreEqual(id, Hit(screen, screen.MachineRect(id), .5f, .5f), "a press on " + id);
            screen.Pose(-1f, "Room");
            Assert.IsNull(screen.Chosen);
        }

        [Test]
        public void TheCraftKeySendsTheCommandAndTheSimDecides()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(3600), 1));
            root.Driver.Step(2);
            var screen = Open(hud);
            screen.Pick("crafter");
            screen.GetComponentsInChildren<Button>().First(b => b.name.EndsWith("Craft", System.StringComparison.Ordinal)).onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual(1, Room(root).QueueCount);
            screen.Refresh(); screen.Tick(0f, true);
            Assert.IsTrue(screen.PipeLit(0), "the job uses hydrogen: its pipe runs");
        }

        [Test]
        public void TheLineOfNewsSaysWhatCameInWhileAway()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(3600), 1));
            root.Driver.Step(2);
            var news = Open(hud).News(out var refused);
            Assert.IsFalse(refused);
            StringAssert.StartsWith("Away 1 H:", news);
            StringAssert.Contains("+72 H2", news);
        }

        [Test]
        public void ATimeAwayWithNoWholeUnitIsNoNewsAndTheFirstOrderEndsTheNews()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(2), 1));
            root.Driver.Step(2);
            var screen = Open(hud);
            Assert.IsNull(screen.News(out _), "two seconds brought no whole unit: no line");
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(3600), 1));
            root.Driver.Step(2);
            StringAssert.StartsWith("Away", screen.News(out _));
            root.Driver.Sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
            root.Driver.Step(2);
            Assert.IsNull(screen.News(out _), "the player is back at work: the news is over (nothing has finished yet)");
        }

        [Test]
        public void TheDotOfTheLabButtonLightsWhileSomethingFinishedAndGoesOutOnceTheScreenWasOpen()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            Assert.IsFalse(hud.Slots.HasBadge("Lab", sim, 1), "a new lab: nothing has finished");
            sim.Send(new Command(LabFeature.AwayOf(7200), 1));
            root.Driver.Step(2);
            sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
            root.Driver.Step(2);
            sim.Send(new Command(LabFeature.AwayOf(600), 1));
            root.Driver.Step(2);
            Assert.AreEqual(1, Room(root).DoneCount);
            Assert.IsTrue(hud.Slots.HasBadge("Lab", sim, 1), "a cell was crafted");
            var screen = Open(hud);
            screen.Refresh();
            hud.Close();
            Assert.IsFalse(hud.Slots.HasBadge("Lab", sim, 1), "seen");
        }

        [Test]
        public void OnAPhoneEveryKeyIsAtLeastThePhoneTapHeightHigh()
        {
            var hud = Game(out var root);
            root.Driver.Sim.Send(new Command(LabFeature.AwayOf(3600), 1));
            root.Driver.Step(2);
            var min = hud.Slots.TapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 2340, 1080, true);
            foreach (var pick in new[] { "Room", "Pick-hydrogen", "Pick-crafter", "Pick-desk", "Pick-store" })
            {
                var screen = Open(hud);
                screen.Pose(-1f, pick);
                foreach (var b in screen.GetComponentsInChildren<Button>(true)) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, min, pick + ": " + b.name);
            }
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        public void AnUpgradingCollectorSaysItsTimeAndAtTheTopLevelsEveryDisplayTakesItsOwnPress(int width, int height, bool phone)
        {
            var hud = Game(out var root);
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, width, height, phone);
            var room = Room(root);
            room.UpPart = 0; room.UpTo = 2; room.UpLeft = 30 * 60 * 8; room.Version++;
            var screen = Open(hud);
            string Words() => string.Join(" ", GameObject.Find("Display hydrogen").GetComponentsInChildren<GD.UI.UiText>(true).Select(t => t.Text));
            StringAssert.Contains("8 M", Words());
            for (var g = 0; g < 4; g++) room.Level[g] = 10;
            foreach (var id in new[] { "crafter", "rack", "store", "desk" }) room.Level[room.Plan.PartOf(id)] = 5;
            room.Version++;
            screen.Refresh(); screen.Tick(0f, true);
            foreach (var id in screen.DisplayIds.ToList())
                foreach (var x in new[] { .1f, .5f, .9f }) Assert.AreEqual(id, Hit(screen, screen.DisplayRect(id), x, .5f), $"a press on the display of {id} at {x}");
        }

        [Test]
        public void OnAPhoneARefusalIsInViewAndTheCardStaysWhereItWasScrolledTo()
        {
            var hud = Game(out var root);
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, 2340, 1080, true);
            var room = Room(root);
            for (var i = 0; i < 3; i++) room.Queue[i] = 0;
            room.Level[room.Plan.PartOf("rack")] = room.Plan.Top(room.Plan.PartOf("rack"));   // two rows of places: a card longer than a phone
            room.QueueCount = 3; room.CraftLeft = 900; room.Version++;
            var screen = Open(hud); screen.Pick("crafter");
            var scroll = screen.GetComponentsInChildren<ScrollRect>(true).Single();
            Assert.Greater(scroll.content.sizeDelta.y, scroll.viewport.sizeDelta.y + 30f, "longer than a phone");
            scroll.content.anchoredPosition = new Vector2(0f, 30f);
            scroll.onValueChanged.Invoke(Vector2.zero);
            room.Message = "The queue is full."; room.Refused++; room.Version++;
            screen.Refresh();
            scroll = screen.GetComponentsInChildren<ScrollRect>(true).Single(r => r);
            Assert.AreEqual(30f, scroll.content.anchoredPosition.y, 1f);
            var line = screen.GetComponentsInChildren<GD.UI.UiText>(true).Single(t => t.Text.ToLowerInvariant() == "the queue is full.");
            Assert.IsNull(line.GetComponentInParent<ScrollRect>(true), "outside the list");
            var card = screen.CardRect;
            Assert.LessOrEqual(card.yMax, ((RectTransform)screen.transform).sizeDelta.y - 6f);
        }
    }
}
