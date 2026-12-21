using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.View;
using GD.Features.Map.Sim;
using NUnit.Framework;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View.Tests
{
    /// <summary>The orders on the Galaxy map (decisions: design 03 "Chart Table"): flags, counts, the chips, the card's way there and what Set course asks of the Map.</summary>
    public partial class MapViewTests
    {
        /// <summary>Adds three orders by hand through Core's flag slot, as Missions does: a tracked collect in Sol (where the game's own first order stands too), a find in The Fence and a hunt in The Sieve.</summary>
        static void OrdersOn(HudView hud)
        {
            hud.Slots.Flags((sim, player, into) =>
            {
                into.Add(new OrderFlag("sol", FlagKinds.Collect, "c0", "150 Iron", true));
                into.Add(new OrderFlag("fence", FlagKinds.Find, "c1", "An impossible star", false));
                into.Add(new OrderFlag("sieve", FlagKinds.Hunt, "c2", "Five Wakeful", false));
            });
        }

        static FlagSpot SpotIn(MapScreen screen, string system) => screen.Spots.FirstOrDefault(s => s.Orders[0].System == system);

        static void PressFlag(MapScreen screen, string system)
        {
            var hit = screen.GetComponentsInChildren<Image>(true).First(i => i.name == "Hit flag " + system);
            ExecuteEvents.Execute(hit.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);
        }

        [Test]
        public void AFlagStandsOnEachSystemWithAnOrderAndSeveralOrdersAreOneFlagWithACount()
        {
            var hud = Game();
            OrdersOn(hud);
            var screen = Open(hud);
            screen.Pose(5f, "Galaxy");
            Assert.IsNotNull(SpotIn(screen, "fence"));
            Assert.IsNotNull(SpotIn(screen, "sieve"));
            var sol = SpotIn(screen, "sol");
            Assert.GreaterOrEqual(sol.Count, 2, "the tracked collect and the game's own order are one flag");
            Assert.IsTrue(sol.Tracked, "the tracked order lights its flag");
            var names = screen.GetComponentsInChildren<Image>(true).Select(i => i.name).ToArray();
            CollectionAssert.Contains(names, "Flag sol");
            CollectionAssert.Contains(names, "Flag fence");
            CollectionAssert.Contains(Words(screen).Select(w => w.ToUpperInvariant()).ToArray(), "X" + sol.Count);   // the GUI draws capitals
            screen.Pose(5f, "System");
            Assert.IsFalse(screen.GetComponentsInChildren<Image>(true).Any(i => i.name.StartsWith("Flag ")), "flags are the Galaxy level's");
        }

        [Test]
        public void TheChipsKeepOneKindAndAPressOnAFlagOpensThePlateWithTheWayThere()
        {
            var hud = Game();
            hud.DrawThrough(UnityEngine.Object.FindAnyObjectByType<UnityEngine.Camera>(), 1920, 1080, false);   // a stage tall enough for the whole plate
            OrdersOn(hud);
            var screen = Open(hud);
            screen.Pose(5f, "Galaxy");
            Button Chip(string name) => screen.GetComponentsInChildren<Button>(true).First(b => b.name == "Chip " + name);
            Assert.IsFalse(Chip("Deliver").interactable, "no delivery among the orders");
            Chip("Find").onClick.Invoke();
            Assert.AreEqual(1, screen.Spots.Count);
            Chip("All").onClick.Invoke();
            Assert.GreaterOrEqual(screen.Spots.Count, 3);
            PressFlag(screen, "fence");
            Assert.AreEqual("fence", new MapPlan(GameData.Load()).Systems[screen.SystemPicked].Id);
            var words = string.Join(" ", Words(screen));
            Assert.That(words, Does.Contain("An impossible star").IgnoreCase.And.Contain("Route: 2 jumps, 2 fuel cells").IgnoreCase, "Sol, The Narrows, The Fence");
        }

        [Test]
        public void SetCourseOpensTheMapOnTheOrdersSystemWithItsFlagPickedWhateverChipWasLeftOn()
        {
            var hud = Game();
            OrdersOn(hud);
            var screen = Open(hud);
            screen.Pose(5f, "Galaxy");
            screen.GetComponentsInChildren<Button>(true).First(b => b.name == "Chip Hunt").onClick.Invoke();
            Assert.IsNull(SpotIn(screen, "fence"), "the Hunt chip hides the find");
            hud.Open("Missions");
            ScreenRemote.Open("Map", -1f, "Galaxy-fence");   // what Set course asks of the HUD
            screen = hud.FrameRoot.GetComponentInChildren<MapScreen>();
            Assert.AreEqual(MapState.Galaxy, screen.Level);
            Assert.AreEqual("fence", new MapPlan(GameData.Load()).Systems[screen.SystemPicked].Id);
            Assert.IsNotNull(SpotIn(screen, "fence"), "opening on a flag clears the chip that hid it");
        }
    }
}
