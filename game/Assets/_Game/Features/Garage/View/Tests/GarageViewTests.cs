using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Garage.Editor;
using GD.Features.Garage.Sim;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The Garage screen's Dry dock on the real game (card garage-3d): the model list is current; the room is place_garage with the ship shown standing at ship_dock at its real size, the four cradles under its hull and a world-space
    /// canvas on each monitor (in capitals); the main monitor compares the ship shown with the ship flown; the deal key buys and boards, the strip shows any class; a lost ship reads Repair and its repair sets the robots to work without holding
    /// anything up; on a phone every key is a finger high.</summary>
    public partial class GarageViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            GarageView.Forget();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static HudView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>()) sol.Draw();
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            ShipPicture.FreeAll();
            return hud;
        }

        /// <summary>The ship on the station's dock with <paramref name="lode"/> more lode.</summary>
        static void Dock(HudView hud, GameRoot root, int lode = 20000)
        {
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(root.Driver.Sim, 1, marks);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(marks.First(m => m.Kind == MapKind.Station).Pos);
            sim.Send(new Command("debug.lode", 1, new Vec2(lode, 0)));
            root.Driver.Step(2);
            hud.Draw(); hud.Draw();
            Assert.IsTrue(GD.Core.Sim.Dock.At(sim.World, sim.World.Bodies.Get(1).Pos, out _), "docked");
        }

        static GarageScreen Open(HudView hud, string ship, float seconds = -1f)
        {
            ScreenRemote.Open(GarageView.Screen, seconds, ship);
            var screen = hud.FrameRoot.GetComponentInChildren<GarageScreen>();
            Assert.IsNotNull(screen, "the Garage key opens Garage's own screen");
            Assert.AreEqual(ship, screen.Chosen);
            return screen;
        }

        static void Do(GameRoot root, HudView hud, UiButton key)
        {
            Assert.IsNotNull(key);
            key.Button.onClick.Invoke();
            root.Driver.Step(2);
            hud.Draw();
        }

        static Transform Room() => GameObject.Find("Garage picture ship")?.transform;

        static Transform Node(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        static List<string> Words(Transform t) => t.GetComponentsInChildren<UiText>(true).Select(x => x.Text).ToList();

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void TheModelListHasTheDockAndTheRobots()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(GarageSetup.Asset);
            Assert.NotNull(set, $"{GarageSetup.Asset} is missing: run GarageSetup");
            CollectionAssert.AreEqual(GarageSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run GarageSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void TheShipStandsInTheDockOnItsCradlesUnderThreeMonitors()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "nano");
            var room = Room();
            Assert.IsNotNull(room, "the dock is its own model");
            Assert.IsNotNull(Node(room, "garage_room"), "place_garage.glb, not a ship");
            var ship = screen.Docked;
            Assert.IsNotNull(ship, "the Nano stands in the dock");
            var box = BoundsOf(ship);
            var anchor = Node(room, "ship_dock").position;
            var cell = room.lossyScale.x;
            Assert.Less(Vector2.Distance(new Vector2(box.center.x, box.center.z), new Vector2(anchor.x, anchor.z)), .6f * cell, "on the dock's centre");
            Assert.AreEqual(anchor.y, box.min.y, .05f * cell, "its keel on the cradles' pads");
            for (var i = 0; i < 4; i++)
            {
                var c = Node(room, "garage_cradle_" + i).position;
                Assert.IsTrue(c.x > box.min.x && c.x < box.max.x && c.z > box.min.z && c.z < box.max.z, $"cradle {i} under the hull");
            }
            foreach (var key in new[] { "main", "left", "right" })
            {
                var monitor = Node(room, "Monitor " + key);
                Assert.IsNotNull(monitor, $"a canvas on the {key} monitor");
                Assert.AreEqual(RenderMode.WorldSpace, monitor.GetComponent<Canvas>().renderMode, "in the world, not on the screen");
                Assert.AreEqual(ship.layer, monitor.gameObject.layer, "drawn by the dock's camera");
                Assert.AreEqual(room, monitor.parent, "parented in the room");
                var face = Node(room, "garage_screen_" + key).GetComponentInChildren<Renderer>().bounds;
                Assert.Less(Vector3.Distance(monitor.position, face.center), .1f * cell, $"over the {key} monitor's face");
            }
            CollectionAssert.Contains(Words(Node(room, "Monitor left")), "NANO");
            CollectionAssert.Contains(Words(Node(room, "Monitor main")), "THE SHIP YOU FLY");
            CollectionAssert.Contains(Words(Node(room, "Monitor main")), "HP");
            hud.Close();
        }

        [Test]
        public void AShipStandsAtItsRealSizeAndTheMainMonitorComparesItWithTheShipYouFly()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var nano = BoundsOf(Open(hud, "nano").Docked).size;
            var screen = Open(hud, "maxt");
            var maxt = BoundsOf(screen.Docked).size;
            Assert.Greater(Mathf.Max(maxt.x, maxt.z) / Mathf.Max(nano.x, nano.z), 1.6f, "a Max Transporter (14.4 cells) dwarfs a Nano (6.6)");
            var main = Node(Room(), "Monitor main");
            var words = Words(main);
            CollectionAssert.Contains(words, "AGAINST YOUR NANO");
            CollectionAssert.Contains(words, "3500 +3 400", "the Max Transporter's HP and how much more that is");
            ShipShape Of(string id) => GameData.Load().Get(Ships.Topic()).Single(c => c.Id == id).Shape;
            int Cells(string id) => Of(id).W * Of(id).H * Mathf.Max(1, Of(id).Floors);
            CollectionAssert.Contains(words, Cells("maxt") + " +" + (Cells("maxt") - Cells("nano")), "the grid as a number of cells (the user, card #479)");
            Assert.IsFalse(words.Any(w => w.StartsWith("SPEED")), "a ship has no speed without engines");
            var bars = main.GetComponentsInChildren<Image>(true).Where(i => i.name == "Bar").Select(i => (Color32)i.color).ToList();
            Assert.IsTrue(bars.Any(c => c.Equals(Palette.Good)), "green where it is better than the Nano");
            hud.Close();
        }

        [Test]
        public void TheDealKeyBuysAndBoardsAndTheStripShowsAnyClass()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "micro");
            Assert.AreEqual("SIGN AND PAY", screen.Action.Label);
            Assert.IsTrue(screen.Action.Interactable, "20 000 lode buys a Micro");
            Do(root, hud, screen.Action);
            var hangar = root.Driver.Sim.World.Find<Hangar>().Get(1);
            Assert.IsTrue(hangar.Owns("micro"));
            Assert.AreEqual("BOARD", screen.Action.Label);
            Do(root, hud, screen.Action);
            Assert.AreEqual("micro", root.Driver.Sim.World.Ships.Get(1).Class, "boarded");
            Assert.AreEqual("FLYING", screen.Action.Label);
            Assert.IsFalse(screen.Action.Interactable);
            Assert.AreEqual(11, screen.ShipKeys.Count, "every class is on the strip");
            Do(root, hud, screen.ShipKeys["maxt"]);
            Assert.AreEqual("maxt", screen.Chosen);
            Do(root, hud, screen.ShipKeys["nano"]);
            Assert.AreEqual("nano", screen.Chosen);
            hud.Close();
        }

        [Test]
        public void ALostShipReadsRepairAndTheRobotsRepairItWithoutHoldingAnythingUp()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
            root.Driver.Step(2);
            ref var g = ref sim.World.Find<Hangar>().Get(1);
            g.Owned.Remove("micro");
            (g.Lost ??= new List<string>()).Add("micro");
            g.Version++;
            var screen = Open(hud, "micro");
            Assert.AreEqual("REPAIR", screen.Action.Label, "a lost ship is repaired");
            Assert.IsNotNull(screen.Docked, "the lost ship stands in the dock, dark");
            Assert.IsFalse(screen.RobotsWorking);
            Do(root, hud, screen.Action);
            Assert.IsTrue(sim.World.Find<Hangar>().Get(1).Owns("micro"), "the Sim repaired at once");
            Assert.GreaterOrEqual(GarageView.RepairStart("micro"), 0f, "the repair began");
            screen.Pose(2.5f, "micro");
            Assert.IsTrue(screen.RobotsWorking, "half way: the robots at work");
            Assert.AreEqual("BOARD", screen.Action.Label, "nothing waits for them");
            CollectionAssert.Contains(Words(Node(Room(), "Monitor right")), "ROBOTS AT WORK");
            screen.Pose(6f, "micro");
            Assert.IsFalse(screen.RobotsWorking, "after five seconds they rest");
            Assert.AreEqual(-1f, GarageView.RepairStart("micro"));
            hud.Close();
        }

        /// <summary>The Micro lost and then repaired from the screen opened on it: the repair has just begun.</summary>
        static GarageScreen Repairing(HudView hud, GameRoot root)
        {
            var sim = root.Driver.Sim;
            sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
            root.Driver.Step(2);
            ref var g = ref sim.World.Find<Hangar>().Get(1);
            g.Owned.Remove("micro");
            (g.Lost ??= new List<string>()).Add("micro");
            g.Version++;
            var screen = Open(hud, "micro");
            Do(root, hud, screen.Action);
            Assert.IsTrue(screen.RobotsWorking, "the repair began");
            return screen;
        }

        [Test]
        public void ARepairStopsWhileAnotherClassIsShownAndGoesOnFromWhereItIsWhenItComesBack()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Repairing(hud, root);
            var start = GarageView.RepairStart("micro");
            Do(root, hud, screen.ShipKeys["mili"]);
            Assert.AreEqual("mili", screen.Chosen);
            Assert.IsFalse(screen.RobotsWorking, "the Mili is whole: the robots rest");
            Assert.AreEqual(-1f, screen.RepairAt);
            root.Driver.Step(Simulation.TickRate);   // a second goes by
            hud.Draw();
            Do(root, hud, screen.ShipKeys["micro"]);
            Assert.AreEqual("micro", screen.Chosen);
            Assert.IsTrue(screen.RobotsWorking, "back on the Micro: the robots work again");
            Assert.AreEqual(start, GarageView.RepairStart("micro"), "the same repair, not a new one");
            Assert.Greater(screen.RepairAt, 1f, "it goes on from where the clock is, not from the start");
            Assert.Less(screen.RepairAt, 2f);
            hud.Close();
        }

        [Test]
        public void ClosingTheScreenMidRepairHoldsNothingAndAScreenOpenedAfterItShowsTheShipWhole()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            Repairing(hud, root);
            var sim = root.Driver.Sim;
            root.Driver.Step(Simulation.TickRate);
            hud.Close();
            Assert.IsNull(hud.OpenScreen);
            sim.Send(new Command(GarageFeature.BoardOf("micro"), 1));
            root.Driver.Step(2);
            Assert.AreEqual("micro", sim.World.Ships.Get(1).Class, "the repaired ship flies at once");
            root.Driver.Step(5 * Simulation.TickRate);
            var screen = Open(hud, "micro");
            hud.Draw();
            Assert.IsFalse(screen.RobotsWorking, "over: the robots rest");
            Assert.AreEqual(-1f, GarageView.RepairStart("micro"));
            Assert.IsNotNull(screen.Docked, "the Micro stands whole in the dock");
            Assert.AreEqual("FLYING", screen.Action.Label);
            hud.Close();
        }

        [Test]
        public void OnAPhoneEveryKeyIsAFingerHighAndTheDealCardFits()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var min = HudTuning.Of(GameData.Load()).PhoneTapMin;
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1334, 750, true);
            var screen = Open(hud, "maxt");
            var size = ((RectTransform)screen.transform).sizeDelta;
            foreach (var key in screen.ShipKeys.Values.Append(screen.Action))
            {
                var rt = (RectTransform)key.transform;
                Assert.GreaterOrEqual(rt.sizeDelta.y, min, $"{key.name} is a key");
                Assert.GreaterOrEqual(rt.sizeDelta.x, min, $"{key.name} is a key");
            }
            var card = (RectTransform)screen.Action.transform.parent;
            Assert.GreaterOrEqual(card.anchoredPosition.x, 0f);
            Assert.LessOrEqual(card.anchoredPosition.x + card.sizeDelta.x, size.x + .5f, "the deal card stays on the screen");
            Assert.LessOrEqual(-card.anchoredPosition.y + card.sizeDelta.y, size.y + .5f);
            CollectionAssert.Contains(Words(card), "MAX TRANSPORTER", "the name in the GUI too, where the monitors are small");
            hud.Close();
        }
    }
}
