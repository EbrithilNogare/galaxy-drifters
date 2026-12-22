using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.Features.Paints.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Paints.View.Tests
{
    /// <summary>The paint on the ships and the paints row of the Garage (task paints-garage): a paint recolours the outside channels 1 and 2 (and their dark shades) of the player's ship only, with materials shared by every ship of that paint,
    /// and never the base; the row has a card for each paint that buys or puts on by a press.</summary>
    public class PaintsViewTests
    {
        static readonly PaintColours Ocean = new PaintColours(new Color32(0x2c, 0x45, 0x60, 255), new Color32(0xa0, 0x44, 0x2c, 255));
        static readonly PaintColours Sand = new PaintColours(new Color32(0x6e, 0x5f, 0x4a, 255), new Color32(0x5a, 0x36, 0x26, 255));
        static readonly string[] Names = { "paint_base", "paint_base_dark", "paint_1", "paint_1_dark", "paint_2", "paint_2_dark", "metal_dark" };

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static Color32 Of(Material m) => m.GetColor("baseColorFactor");   // as whole bytes: the colour a float makes of them is not exact
        static Color32 Hex(Color32 c) => c;

        /// <summary>A model with one material of each name, the way a finished model has them (named like their finished material, the model's shader).</summary>
        static GameObject Model(Dictionary<string, Material> made = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var shader = Shader.Find(WorldLook.ModelShader);
            Assert.IsNotNull(shader, WorldLook.ModelShader);
            var mats = Names.Select(n => new Material(shader) { name = n }).ToArray();
            for (var i = 0; i < mats.Length; i++) mats[i].SetColor("baseColorFactor", new Color(.1f * (i + 1), .2f, .3f, 1f));
            go.GetComponent<Renderer>().sharedMaterials = mats;
            if (made != null) foreach (var m in mats) made[m.name] = m;
            return go;
        }

        static Dictionary<string, Material> Materials(GameObject go) => go.GetComponent<Renderer>().sharedMaterials.ToDictionary(m => m.name);

        [Test]
        public void TheDarkShadeIs30PercentTowardTheKitsDarkAsTheBlenderKitWorksItOut()
        {
            Assert.AreEqual(new Color32(61, 66, 75, 255), ShipPaint.Dark(new Color32(0x4a, 0x4f, 0x57, 255)), "art/kit.py darken(#4a4f57)");
            Assert.AreEqual(new Color32(0x20, 0x24, 0x2e, 255), ShipPaint.Dark(new Color32(0x20, 0x24, 0x2e, 255)));
        }

        [Test]
        public void APaintRecoloursChannelsOneAndTwoAndTheirDarkShadesAndNothingElse()
        {
            var original = new Dictionary<string, Material>();
            var model = Model(original);
            ShipPaint.Apply(model, Ocean);
            var now = Materials(model);
            Assert.AreEqual(Hex(Ocean.Color), Of(now["paint_1"]));
            Assert.AreEqual(Hex(Ocean.Accent), Of(now["paint_2"]));
            Assert.AreEqual(Hex(ShipPaint.Dark(Ocean.Color)), Of(now["paint_1_dark"]));
            Assert.AreEqual(Hex(ShipPaint.Dark(Ocean.Accent)), Of(now["paint_2_dark"]));
            foreach (var n in new[] { "paint_base", "paint_base_dark", "metal_dark" }) Assert.AreSame(original[n], now[n], n + " stays as it was built: the dark base never changes");
            foreach (var n in new[] { "paint_1", "paint_2" }) Assert.AreNotSame(original[n], now[n]);
            Assert.IsFalse(Hex(Ocean.Color).Equals(Of(original["paint_1"])), "the model's own material is not written over: the other ships share it");
        }

        [Test]
        public void ShipsInTheSamePaintShareTheirMaterialsSoNoMaterialIsMadePerShip()
        {
            var first = Model();
            var second = Model();
            second.GetComponent<Renderer>().sharedMaterials = first.GetComponent<Renderer>().sharedMaterials;   // two ships of one model share the finished materials
            ShipPaint.Apply(first, Ocean);
            ShipPaint.Apply(second, Ocean);
            CollectionAssert.AreEqual(first.GetComponent<Renderer>().sharedMaterials, second.GetComponent<Renderer>().sharedMaterials);
            var count = Resources.FindObjectsOfTypeAll<Material>().Length;
            ShipPaint.Apply(first, Ocean);
            ShipPaint.Apply(second, Ocean);
            Assert.AreEqual(count, Resources.FindObjectsOfTypeAll<Material>().Length, "the same paint again makes nothing");
        }

        [Test]
        public void ARepaintStartsFromTheModelAndNoPaintPutsTheModelsOwnMaterialsBack()
        {
            var original = new Dictionary<string, Material>();
            var model = Model(original);
            ShipPaint.Apply(model, Ocean);
            ShipPaint.Apply(model, Sand);
            Assert.AreEqual(Hex(Sand.Color), Of(Materials(model)["paint_1"]), "Sand over Ocean is Sand, not Ocean darkened");
            Assert.AreEqual(Hex(ShipPaint.Dark(Sand.Accent)), Of(Materials(model)["paint_2_dark"]));
            ShipPaint.Apply(model, null);
            foreach (var pair in Materials(model)) Assert.AreSame(original[pair.Key], pair.Value, pair.Key);
        }

        static HudView Game(out GameRoot root)
        {
            Assert.IsEmpty(DataBake.Run(), "data/ has problems");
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

        static void Do(GameRoot root, string type, Vec2? point = null)
        {
            root.Driver.Sim.Send(new Command(type, 1, point ?? Vec2.Zero));
            root.Driver.Step(2);
            root.Draw(); root.Bodies.Draw();
        }

        static Color32 PlayersMain(GameRoot root) => root.Bodies.Of(1).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).First(m => m.name == "paint_1").GetColor("baseColorFactor");

        static UiButton Deed(HudView hud) => Cards(hud)[0].transform.parent.GetComponentsInChildren<UiButton>(true).Single(x => x.transform.Find("Chip") == null);

        [Test]
        public void ThePlayersShipWearsItsPaintTheOthersKeepTheirColoursAndSteelIsTheModelAsBuilt()
        {
            Game(out var root);
            var sim = root.Driver.Sim;
            var steel = PlayersMain(root);
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);   // over the station
            Do(root, "debug.lode", new Vec2(100000, 0));
            var others = root.Bodies.Entities.Where(id => id != 1).SelectMany(id => root.Bodies.Of(id).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)).Where(m => m).Distinct().ToList();
            Do(root, PaintsFeature.BuyOf("blue"));
            Assert.AreEqual(steel, PlayersMain(root), "buying does not paint");
            Do(root, PaintsFeature.SetOf("blue"));
            Assert.AreEqual(Hex(Ocean.Color), PlayersMain(root), "Ocean on the Nano");
            Assert.IsTrue(others.All(m => !m.name.StartsWith("paint_") || !Of(m).Equals(Hex(Ocean.Color))), "no other ship took the paint");
            Do(root, PaintsFeature.SetOf("steel"));
            Assert.AreEqual(steel, PlayersMain(root), "steel puts the model back as it was built");
        }

        [Test]
        public void ABoardedShipWearsItsOwnPaint()
        {
            Game(out var root);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            Do(root, "debug.lode", new Vec2(100000, 0));
            Do(root, PaintsFeature.BuyOf("blue"));
            Do(root, PaintsFeature.SetOf("blue"));
            Do(root, "garage.buy:micro");
            Do(root, "garage.board:micro");
            Assert.AreEqual("micro", sim.World.Ships.Get(1).Class);
            Assert.IsFalse(Hex(Ocean.Color).Equals(PlayersMain(root)), "the Micro still wears steel: a paint is put on one ship");
            Do(root, "garage.board:nano");
            Assert.AreEqual(Hex(Ocean.Color), PlayersMain(root), "the Nano is as it was left");
        }

        /// <summary>The cards of the paints row: keys that hold the two colour chips.</summary>
        static List<UiButton> Cards(HudView hud) => hud.FrameRoot.GetComponentsInChildren<UiButton>(true).Where(b => b.transform.Find("Chip") != null).ToList();

        [Test]
        public void ATapOnlyShowsAPaintAndTheKeyBuysAndPaints()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            Do(root, "debug.lode", new Vec2(25000, 0));
            hud.Draw();
            ScreenRemote.Open("Garage", -1f, "nano");   // the Garage keeps the class it showed last for the run
            hud.Draw();
            var cards = Cards(hud);
            Assert.AreEqual(6, cards.Count, "steel, Wakeful, Ocean, Moss, Sand, Hush");
            Assert.AreEqual(3, cards[0].transform.Cast<Transform>().Count(t => t.name == "Chip"), "a thin frame, the colour and the accent");
            Assert.IsTrue(cards.All(c => c.Interactable), "every paint can be tried, the locked ones too");
            Assert.IsFalse(Deed(hud).Interactable, "the worn paint is shown: nothing to do");
            var steel = PlayersMain(root);
            void Tap(int i) { Cards(hud)[i].Button.onClick.Invoke(); root.Driver.Step(2); hud.Draw(); root.Draw(); root.Bodies.Draw(); }
            void Press() { Deed(hud).Button.onClick.Invoke(); root.Driver.Step(2); hud.Draw(); root.Draw(); root.Bodies.Draw(); }
            Color32? Dock() => GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.transform.root != root.Bodies.Of(1).root)
                .SelectMany(r => r.sharedMaterials).Where(m => m && m.name == "paint_1").Select(m => (Color32?)Of(m)).FirstOrDefault(c => c.Equals(Hex(Ocean.Color)));
            Tap(2);
            Assert.IsFalse(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "blue"), "a tap buys nothing");
            Assert.AreEqual(steel, PlayersMain(root), "and paints nothing");
            Assert.IsNotNull(Dock(), "the ship in the dock shows Ocean");
            Assert.AreEqual("BUY PAINT", Deed(hud).Label);
            Press();
            Assert.IsTrue(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "blue"));
            Assert.AreEqual(steel, PlayersMain(root), "buying does not paint");
            Assert.AreEqual("PAINT", Deed(hud).Label);
            Press();
            Assert.AreEqual(Hex(Ocean.Color), PlayersMain(root));
            Tap(1);
            Assert.AreEqual("LOCKED", Deed(hud).Label);
            Assert.IsFalse(Deed(hud).Interactable);
            ScreenRemote.Open("Garage", -1f, "micro");
            hud.Draw();
            ScreenRemote.Open("Garage", -1f, "nano");
            hud.Draw();
            Assert.AreEqual("WORN", Deed(hud).Label, "another ship forgets the try");
            Tap(1);
            hud.Close();
            hud.Open("Garage");
            hud.Draw();
            Assert.AreEqual("WORN", Deed(hud).Label, "leaving the Garage forgets the try");
            hud.Close();
        }

        [Test]
        public void OnAPhoneEveryPaintCardIsAtLeastThePhoneTapHeightHighAndTooLittleLodeBuysNothing()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            hud.Draw();
            hud.Root.Apply(2340, 1080, true);   // a phone (no render: a batch run without graphics cannot make the texture DrawThrough asks for)
            hud.FrameRoot.Apply(2340, 1080, true);
            hud.Open("Garage");
            hud.Draw();
            var cards = Cards(hud);
            Assert.AreEqual(6, cards.Count);
            foreach (var c in cards) Assert.GreaterOrEqual(((RectTransform)c.transform).rect.height, min, "a card is a key");
            ScreenRemote.Open("Garage", -1f, "micro");
            hud.Draw();
            Cards(hud)[2].Button.onClick.Invoke();
            hud.Draw();
            Assert.IsFalse(Deed(hud).Interactable, "Ocean only tried on the Micro: 500 lode buys nothing");
            Assert.GreaterOrEqual(((RectTransform)Deed(hud).transform).rect.height, min, "the deed is a key");
            ScreenRemote.Open("Garage", -1f, "nano");
            hud.Close();
        }
    }
}
