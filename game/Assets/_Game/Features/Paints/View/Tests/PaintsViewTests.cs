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
    /// <summary>The paint on the ships and the paints on the rack of the Garage: a paint recolours the outside channels 1 and 2 (and their dark shades) and darkens the roof of the player's ship only, with materials shared by
    /// every ship of that paint; a livery without the roof leaves the base; the rack has every paint, and its monitor's key buys or puts on.</summary>
    public class PaintsViewTests
    {
        static readonly PaintColours Ocean = new PaintColours(new Color32(0x2c, 0x45, 0x60, 255), new Color32(0xa0, 0x44, 0x2c, 255));
        static readonly PaintColours Sand = new PaintColours(new Color32(0x6e, 0x5f, 0x4a, 255), new Color32(0x5a, 0x36, 0x26, 255));
        static readonly Color32 RoyalBlue = new Color32(0x23, 0x4a, 0x9c, 255), SilverGreen = new Color32(0xa4, 0xad, 0xb0, 255);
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
            foreach (var n in new[] { "paint_base", "paint_base_dark", "metal_dark" }) Assert.AreSame(original[n], now[n], n + " stays as it was built: a livery leaves the roof");
            foreach (var n in new[] { "paint_1", "paint_2" }) Assert.AreNotSame(original[n], now[n]);
            Assert.IsFalse(Hex(Ocean.Color).Equals(Of(original["paint_1"])), "the model's own material is not written over: the other ships share it");
        }

        [Test]
        public void APlayersPaintDarkensTheRoofSoThePanelsStayBrighterAndALiveryPutsTheRoofBack()
        {
            var original = new Dictionary<string, Material>();
            var model = Model(original);
            var paint = new PaintColours(RoyalBlue, Ocean.Accent, roof: true);
            ShipPaint.Apply(model, paint);
            var now = Materials(model);
            var roof = Of(now["paint_base"]);
            var low = Of(now["paint_base_dark"]);
            Assert.AreEqual(ShipPaint.Channel(paint, "paint_base"), roof);
            Assert.AreEqual(ShipPaint.Channel(paint, "paint_base_dark"), low);
            float Light(Color32 c) => ((Color)c).grayscale;
            Assert.Less(Light(low), Light(roof), "the sides of the base are darker than the roof");
            Assert.Less(Light(roof), Light(RoyalBlue), "the roof is a dark shade of the colour, the panels stay brighter");
            Assert.AreSame(original["metal_dark"], now["metal_dark"], "the frame stays dark");
            Assert.AreNotEqual(paint.Key, new PaintColours(RoyalBlue, Ocean.Accent).Key, "with and without the roof are two paints");
            ShipPaint.Apply(model, new PaintColours(RoyalBlue, Ocean.Accent));
            Assert.AreSame(original["paint_base"], Materials(model)["paint_base"]);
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
        static Color32 PlayersRoof(GameRoot root) => root.Bodies.Of(1).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).First(m => m.name == "paint_base").GetColor("baseColorFactor");

        static UiButton Deed() => GameObject.Find("Monitor paint").GetComponentsInChildren<UiButton>(true).Single();
        static bool Says(string text) => GameObject.Find("Monitor paint").GetComponentsInChildren<UiText>(true).Any(t => t.Text == text);

        [Test]
        public void ThePlayersShipWearsItsPaintOnPanelsAndRoofAndTheOthersKeepTheirColours()
        {
            Game(out var root);
            var sim = root.Driver.Sim;
            var steel = PlayersMain(root);
            var roof = PlayersRoof(root);
            Assert.AreEqual(SilverGreen, steel, "the free paint is put on from the start");
            var npcRoofs = root.Bodies.Entities.Where(id => id != 1).SelectMany(id => root.Bodies.Of(id).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)).Where(m => m && m.name == "paint_base").Distinct().ToList();
            var asBuilt = npcRoofs.Select(Of).ToList();
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);   // over the station
            Do(root, "debug.lode", new Vec2(100000, 0));
            var others = root.Bodies.Entities.Where(id => id != 1).SelectMany(id => root.Bodies.Of(id).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)).Where(m => m).Distinct().ToList();
            Do(root, PaintsFeature.BuyOf("blue"));
            Assert.AreEqual(steel, PlayersMain(root), "buying does not paint");
            Do(root, PaintsFeature.SetOf("blue"));
            Assert.AreEqual(RoyalBlue, PlayersMain(root), "Royal Blue on the Nano");
            Assert.AreNotEqual(roof, PlayersRoof(root), "the roof takes it too");
            Assert.IsTrue(others.All(m => !m.name.StartsWith("paint_", System.StringComparison.Ordinal) || !Of(m).Equals(RoyalBlue)), "no other ship took the paint");
            CollectionAssert.AreEqual(asBuilt, npcRoofs.Select(Of).ToList(), "the roofs of the other ships are as built");
            Do(root, PaintsFeature.SetOf("steel"));
            Assert.AreEqual(steel, PlayersMain(root), "the free paint again");
            Assert.AreEqual(roof, PlayersRoof(root));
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
            Assert.AreEqual(SilverGreen, PlayersMain(root), "the Micro still wears the free paint: a paint is put on one ship");
            Do(root, "garage.board:nano");
            Assert.AreEqual(RoyalBlue, PlayersMain(root), "the Nano is as it was left");
        }

        [Test]
        public void APressOnASplashOnlyShowsAPaintAndTheMonitorBuysAndPaints()
        {
            var hud = Game(out var root);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            ScreenRemote.Open("Garage", -1f, "nano");   // the Garage keeps the class it showed last for the run
            hud.Draw();
            var rack = hud.Slots.RackOf("Garage");
            var items = new List<RackItem>();
            rack.Items("nano", items);
            CollectionAssert.AreEqual(new[] { "steel", "yellow", "blue", "ice", "green", "sand", "pearl", "gold", "red", "night", "copper", "bone", "ember", "war", "admiral", "lagoon", "mint", "ivory" }, items.Select(i => i.Id));
            CollectionAssert.AreEqual(Enumerable.Repeat(RackState.Own, 1).Concat(Enumerable.Repeat(RackState.Sale, 7)).Concat(Enumerable.Repeat(RackState.Locked, 10)), items.Select(i => i.State));
            Assert.IsTrue(Says("WORN"), "the worn paint is shown: nothing to do");
            Assert.IsFalse(Deed().Interactable);
            var steel = PlayersMain(root);
            string on = "nano";
            void Tap(string id) { rack.Pick(on, id, hud.FrameRoot.GetComponentsInChildren<MonoBehaviour>(true).First(b => b.GetType().Name == "GarageScreen").transform); root.Driver.Step(2); hud.Draw(); root.Draw(); root.Bodies.Draw(); }
            void Press() { rack.Deed(on); root.Driver.Step(2); hud.Draw(); root.Draw(); root.Bodies.Draw(); }
            Color32? Dock() => GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.transform.root != root.Bodies.Of(1).root && !r.name.StartsWith("garage_", System.StringComparison.Ordinal))
                .SelectMany(r => r.sharedMaterials).Where(m => m && m.name == "paint_1").Select(m => (Color32?)Of(m)).FirstOrDefault(c => c.Equals(RoyalBlue));
            Assert.IsNull(Dock());
            Tap("blue");
            Assert.IsFalse(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "blue"), "a press buys nothing");
            Assert.AreEqual(steel, PlayersMain(root), "and paints nothing");
            Assert.IsNotNull(Dock(), "the ship in the dock shows Royal Blue");
            Assert.AreEqual("BUY PAINT", Deed().Label);
            Assert.IsFalse(Deed().Interactable, "too little lode");
            Do(root, "debug.lode", new Vec2(25000, 0));
            hud.Draw();
            Assert.IsTrue(Says("20 000" + UiWords.LD));
            Press();
            Assert.IsTrue(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "blue"));
            Assert.AreEqual(steel, PlayersMain(root), "buying does not paint");
            Assert.AreEqual("PAINT", Deed().Label);
            Press();
            Assert.AreEqual(RoyalBlue, PlayersMain(root));
            Tap("red");
            Assert.IsTrue(Says("FINISH THE WAKEFUL SIDE STORY."), "how it is won");
            Press();
            Assert.IsFalse(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "red"), "a locked paint is not for sale");
            Tap("sand");
            Assert.IsTrue(Says("ONLY AT FOLIO STATION, SETIK."), "where it is sold");
            Assert.IsTrue(Says("100 000" + UiWords.LD));
            Tap("green");
            Assert.IsTrue(Says("ONLY IN EMBER REACH."), "sold at the stations of one galaxy");
            Assert.IsEmpty(GameObject.Find("Monitor paint").GetComponentsInChildren<UiButton>(true), "the reason stands where the key would be");
            Press();
            Assert.IsFalse(PaintsFeature.Owns(GameData.Load(), sim.World, 1, "green"));
            ScreenRemote.Open("Garage", -1f, "micro");
            hud.Draw();
            ScreenRemote.Open("Garage", -1f, "nano");
            hud.Draw();
            Assert.IsTrue(Says("WORN"), "another ship forgets the try");
            Tap("red");
            hud.Close();
            hud.Open("Garage");
            hud.Draw();
            Assert.IsTrue(Says("WORN"), "leaving the Garage forgets the try");
            hud.Close();
        }
    }
}
