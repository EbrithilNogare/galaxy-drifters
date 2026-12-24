using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.Features.Trade.Editor;
using GD.Features.Trade.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Trade.View.Tests
{
    /// <summary>The Trade screen's hall on the real game: the model list is current; Buy stands the station's eight items on the pedestals as the modules' models with a world-space plate each (name, mark, price in capitals);
    /// a mark above the pilot's level is dim with its level on the plate; a press opens the pop-up, whose Buy sends the Sim's command; a refusal shows under the screen; another tab or undocking closes it;
    /// on a phone every pedestal is a finger wide and high and the pop-up fits.</summary>
    public partial class TradeViewTests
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

        /// <summary>The ship on the station's dock; the station's name.</summary>
        static string Dock(HudView hud, GameRoot root)
        {
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(marks.First(m => m.Kind == MapKind.Station).Pos);
            root.Driver.Step(2);
            hud.Draw(); hud.Draw();
            Assert.IsTrue(GD.Core.Sim.Dock.At(sim.World, sim.World.Bodies.Get(1).Pos, out var dock), "docked");
            return dock.Name;
        }

        static TradeScreen Open(HudView hud, string tab)
        {
            hud.Open(TradeView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<TradeScreen>();
            Assert.IsNotNull(screen, "the Trade key opens Trade's own screen");
            screen.Pose(-1f, tab);
            return screen;
        }

        static Transform Hall() => GameObject.Find("Trade picture ship")?.transform;

        /// <summary>The node of that name anywhere under the hall (an imported model may nest its nodes under a scene root), or null.</summary>
        static Transform Node(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        /// <summary>The model a pedestal holds, anywhere under the hall, or null.</summary>
        static Transform ItemOn(Transform root, int slot) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Item " + slot + " ", System.StringComparison.Ordinal));

        static List<string> Words(Transform t) => t.GetComponentsInChildren<UiText>(true).Select(x => x.Text).ToList();

        static ref Purse PurseOf(GameRoot root) => ref root.Driver.Sim.World.Find<Purse>().Get(1);

        [Test]
        public void TheModelListHasTheHallAndEveryModuleModel()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(TradeSetup.Asset);
            Assert.NotNull(set, $"{TradeSetup.Asset} is missing: run TradeSetup");
            CollectionAssert.AreEqual(TradeSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run TradeSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
            Assert.AreEqual(ModelSetups.Parts, AssetDatabase.GetAssetPath(set.parts), "parts.glb fills the modules' library parts");
        }

        [Test]
        public void AStationWhoseLanguageIsUnknownShowsASignOnSellAndBuyAndStillSellsCells()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var docks = root.Driver.Sim.World.Docks;
            for (var id = 1; id < root.Driver.Sim.World.NextId; id++) if (docks.Has(id)) docks.Get(id).Race = "krett";
            foreach (var tab in new[] { "Sell", "Buy-Pick-1" })
            {
                var screen = Open(hud, tab);
                Assert.IsTrue(Words(screen.transform).Any(x => x.ToUpperInvariant().Contains("THEY SPEAK ONLY KRETT")), tab);
                Assert.AreEqual(-1, screen.Picked, "nothing to pick");
                Assert.AreEqual(tab != "Sell", screen.CellKey != null, "cells are sold whatever the station speaks");
            }
        }

        [Test]
        public void BuyStandsTheShopOnThePedestalsWithAPlateEach()
        {
            var hud = Game(out var root);
            var station = Dock(hud, root);
            var screen = OpenAt(hud, 1920, 1080, false, "Buy");   // the desktop's cards, at the plates; a phone's have their own test
            var shop = TradeFeature.ShopAt(GameData.Load(), station);
            var hall = Hall();
            Assert.IsNotNull(hall, "the hall is its own model");
            Assert.IsNotNull(Node(hall, "trade_room"), "place_trade.glb, not a ship");
            for (var slot = 0; slot < 8; slot++)
            {
                var id = shop.Items[slot].Module;
                Assert.AreEqual(id, screen.ModuleAt(slot));
                Assert.AreEqual(1, screen.MarkAt(slot), "Earth sells M1 only");
                var item = ItemOn(hall, slot);
                Assert.IsNotNull(item, $"pedestal {slot}: the model of {id}");
                var anchor = Node(hall, "item_" + slot);
                Assert.IsNotNull(anchor, $"the anchor item_{slot}");
                Assert.Less(Vector2.Distance(new Vector2(item.position.x, item.position.z), new Vector2(anchor.position.x, anchor.position.z)), 1.2f, $"pedestal {slot}: it stands on its pedestal (a model grown to 1.8 cells has its origin off its middle)");
                var plate = Node(hall, "Plate " + slot);
                Assert.IsNotNull(plate, $"pedestal {slot}: a plate");
                var face = Node(hall, "trade_plate_" + slot);
                Assert.IsNotNull(face, $"the plate face trade_plate_{slot}");
                Assert.Less(Vector3.Distance(plate.position, face.GetComponentInChildren<Renderer>().bounds.center), 2f * Node(hall, "trade_room").lossyScale.x, $"pedestal {slot}: the card hangs at the plate's face (a card is larger than the model's plate, turned to the camera and in front of it)");
                Assert.AreEqual(RenderMode.WorldSpace, plate.GetComponent<Canvas>().renderMode, "the plate is in the world, not on the screen");
                Assert.AreEqual(item.gameObject.layer, plate.gameObject.layer, "drawn by the hall's camera");
                var name = ModuleKind.Find(GameData.Load(), id).Name.ToUpperInvariant();
                StringAssert.Contains(name + " M1", string.Join(" ", Words(plate)), "its name and mark, on a phone's card perhaps on two lines");
                Assert.IsTrue(Words(plate).Any(w => w.EndsWith(UiWords.LD, System.StringComparison.Ordinal)), $"pedestal {slot}: its price");
            }
        }

        /// <summary>Sell: the hold's honeycomb; a press on an ore's cell puts it on the desk, whose keys sell a number of it.</summary>
        [Test]
        public void SellShowsTheHoldAndSellsANumberOfTheOrePressed()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var hold = root.Driver.Sim.World.Find<Hold>().Get(1).Items;
            hold.Add("iron", 150); hold.Add("copper", 40);
            var screen = Open(hud, "Sell");
            screen.Choose(null);
            Assert.AreEqual("iron", screen.Ore, "the most first");
            var cells = screen.GetComponentsInChildren<UnityEngine.UI.Image>().Where(i => i.name == "Cell" && i.raycastTarget).ToList();
            var copper = cells.Last();   // poured in: the ore there is least of lies on top
            UnityEngine.EventSystems.ExecuteEvents.Execute(copper.gameObject, new UnityEngine.EventSystems.PointerEventData(null), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Assert.AreEqual("copper", screen.Ore);
            CollectionAssert.IsSubsetOf(new[] { "COPPER", "40 PCS", "2" + UiWords.LD + " A PIECE", "+2", "+20", "+80", "+230" + UiWords.LD }, Words(screen.transform).Select(x => x.ToUpperInvariant()).ToArray());
            UnityEngine.UI.Button Key(string label) => screen.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.GetComponentsInChildren<UiText>().Any(t => t.Text.ToUpperInvariant() == label));
            Assert.IsFalse(Key("100").interactable, "there are only 40");
            var lode = PurseOf(root).Lode;
            Key("10").onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual((30, lode + 20), (hold.Of("copper"), PurseOf(root).Lode));
            screen.Refresh();
            Key("ALL").onClick.Invoke();
            root.Driver.Step(2);
            screen.Refresh();
            Assert.AreEqual((0, 150, "copper"), (hold.Of("copper"), hold.Of("iron"), screen.Ore));
            Assert.IsFalse(screen.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.GetComponentsInChildren<UiText>().Any(t => t.Text.ToUpperInvariant() == "ALL")), "sold out: a second tap sells no other ore");
        }

        /// <summary>Makes the station the ship stands on sell what another station sells (the shop is found by the dock's name).</summary>
        static void SellAs(GameRoot root, string station)
        {
            var world = root.Driver.Sim.World;
            for (var id = 1; id < world.NextId; id++) if (world.Docks.Has(id)) world.Docks.Get(id).Name = station;
        }

        [Test]
        public void AMarkAboveThePilotsLevelIsStillOnItsPedestalDimWithItsLevelAndItsPopupSaysSo()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            SellAs(root, "Rime Station");
            var screen = Open(hud, "Buy");
            var slot = Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "cargo");
            Assert.AreEqual(2, screen.MarkAt(slot), "Rime sells Cargo at M2");
            var need = GD.Core.Sim.Mark.Find(GameData.Load(), 2).Level;
            var plate = Node(Hall(), "Plate " + slot);
            Assert.IsNotNull(ItemOn(Hall(), slot), "it is shown: a goal");
            CollectionAssert.Contains(Words(plate), "LEVEL " + need);
            Assert.IsFalse(Words(plate).Any(w => w.EndsWith(UiWords.LD, System.StringComparison.Ordinal)), "no price while it is out of reach");
            Assert.AreEqual((Color32)Palette.Dim, plate.GetComponentsInChildren<UiText>(true).First(x => x.Text == "LEVEL " + need).Color);
            var one = Enumerable.Range(0, 8).First(s => screen.MarkAt(s) == 1);
            Assert.IsTrue(Words(Node(Hall(), "Plate " + one)).Any(w => w.EndsWith(UiWords.LD, System.StringComparison.Ordinal)), "an M1 item has its price");
            screen.Pick(slot);
            Assert.AreEqual(slot, screen.Picked, "pressing it opens the pop-up");
            CollectionAssert.Contains(Words(screen.transform), "NEEDS LEVEL " + need);
            Assert.IsFalse(screen.PopupBuy.Interactable);
        }

        [Test]
        public void APressOpensThePopupWhoseBuySendsTheCommand()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "Buy");
            var slot = Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "repair");
            screen.Pick(slot);
            Assert.AreEqual(slot, screen.Picked);
            Assert.AreNotEqual(Rect.zero, screen.PopupRect);
            CollectionAssert.Contains(Words(screen.transform), "REPAIR BOT M1");
            StringAssert.Contains("FASTER HP", string.Join(" ", Words(screen.transform)), "what it does (data/modules.json note)");
            PurseOf(root).Lode = 1000;
            screen.Refresh();
            var sim = root.Driver.Sim;
            var had = sim.World.Lockers.Get(1).Items.Count("repair", 1);
            Assert.IsTrue(screen.PopupBuy.Interactable);
            screen.PopupBuy.Button.onClick.Invoke();
            root.Driver.Step(2);
            Assert.AreEqual(had + 1, sim.World.Lockers.Get(1).Items.Count("repair", 1), "Buy sends trade.buy:repair:1");
            Assert.AreEqual(1000 - 300, PurseOf(root).Lode);
            screen.Refresh();
            Assert.AreEqual(slot, screen.Picked, "the pop-up stays open after buying");

            PurseOf(root).Lode = 0;
            screen.Refresh();
            Assert.IsFalse(screen.PopupBuy.Interactable, "no lode, no Buy");
            sim.Send(new Command(TradeFeature.BuyOf("repair", 1), 1));
            root.Driver.Step(2);
            screen.Refresh();
            Assert.IsNotNull(PurseOf(root).Message);
            CollectionAssert.Contains(Words(screen.transform), PurseOf(root).Message.ToUpperInvariant(), "the refusal shows under the screen");
        }

        [Test]
        public void AnotherTabOrUndockingClosesThePopup()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "Buy-Pick-0");
            Assert.AreEqual(0, screen.Picked);
            screen.Show(0);
            Assert.AreEqual(-1, screen.Picked, "another tab");
            Assert.AreEqual(Rect.zero, screen.PopupRect);
            screen.Show(1);
            screen.Pick(0);
            Assert.AreEqual(0, screen.Picked);
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(2);
            screen.Refresh();
            Assert.AreEqual(-1, screen.Picked, "undocked");
            Assert.AreEqual(Rect.zero, screen.PopupRect);
        }

        [Test]
        public void AModuleOfNoUseIsStillSoldButSaysSo()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            var screen = Open(hud, "Buy");
            var slot = Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "repair");
            ref var spare = ref sim.World.Spares.Get(1);
            spare.Useful = new ModuleStock();   // nothing goes in a free place or improves on a fitted one
            PurseOf(root).Lode = 1000;
            screen.Pose(-1f, "Buy-Pick-" + slot);
            Assert.AreEqual("repair", screen.ModuleAt(slot), "still on its pedestal");
            var title = Node(Hall(), "Plate " + slot).GetComponentsInChildren<UiText>(true).First(t => t.Text.StartsWith("REPAIR", System.StringComparison.Ordinal));
            Assert.AreEqual((Color32)Palette.ChosenText, title.Color, "the picked plate stays lit");
            CollectionAssert.Contains(Words(screen.transform), "NO USE ON YOUR SHIP NOW");
            Assert.IsTrue(screen.PopupBuy.Interactable, "it can still be bought");
            var other = Enumerable.Range(0, 8).First(s => s != slot && screen.ModuleAt(s) == "pickup");
            var otherTitle = Node(Hall(), "Plate " + other).GetComponentsInChildren<UiText>(true).First(t => t.Text.StartsWith("PICKUP", System.StringComparison.Ordinal));
            Assert.AreEqual((Color32)Palette.Dim, otherTitle.Color, "a plate of no use is dim");
            spare.Useful.Add("repair", 1, 1);
            screen.Pose(-1f, "Buy-Pick-" + slot);
            CollectionAssert.DoesNotContain(Words(screen.transform), "NO USE ON YOUR SHIP NOW");
        }

        [Test]
        public void OnAPhoneEveryPedestalIsAFingerWideAndThePopupFits()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1334, 750, true);
            var screen = Open(hud, "Buy");
            var size = ((RectTransform)screen.transform).sizeDelta;
            for (var slot = 0; slot < 8; slot++)
            {
                var r = screen.SlotRect(slot);
                Assert.GreaterOrEqual(r.width, min - .01f, $"pedestal {slot}");
                Assert.GreaterOrEqual(r.height, min - .01f, $"pedestal {slot}");
                Assert.AreEqual(slot, screen.HitAt(r.center.x / size.x, r.center.y / size.y), $"a press on pedestal {slot} opens it");
            }
            screen.Pick(Enumerable.Range(0, 8).First(s => screen.ModuleAt(s) == "pickup"));
            var p = screen.PopupRect;
            Assert.AreNotEqual(Rect.zero, p);
            Assert.GreaterOrEqual(p.xMin, 0f); Assert.GreaterOrEqual(p.yMin, 0f);
            Assert.LessOrEqual(p.xMax, size.x); Assert.LessOrEqual(p.yMax, size.y);
            hud.Close();
        }
    }
}
