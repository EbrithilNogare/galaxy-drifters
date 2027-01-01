using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Keys.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Keys.View.Tests
{
    /// <summary>Buying charges in Trade, and the numbers after it and after a fight.</summary>
    public partial class KeysViewTests
    {
        void Dock(string station)
        {
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            for (var id = 1; id < Sim.World.NextId; id++) if (Sim.World.Docks.Has(id)) { Sim.World.Docks.Get(id).Name = station; Sim.World.Bodies.Get(1) = Body.At(Sim.World.Bodies.Get(id).Pos); }
            Step(2);
            hud.Draw();
        }

        UiButton[] Tabs => hud.FrameRoot.GetComponentsInChildren<UiButton>().Where(b => b.Label == "SELL" || b.Label == "BUY" || b.Label == "SHOTS").ToArray();
        UiButton Fill(string id) => hud.FrameRoot.GetComponentsInChildren<UiButton>().SingleOrDefault(b => b.name == "Fill " + id);
        static string Words(Component of) => string.Join(" ", of.GetComponentsInChildren<UiText>().Select(t => t.Text).Where(t => t != ""));
        string Plate(string id) => Words(hud.FrameRoot.GetComponentsInChildren<Transform>().Single(t => t.name == "Shots " + id));

        [Test]
        public void TheTabIsMissingWhereNothingIsSold()
        {
            Game();
            Dock("Adit Station");
            ScreenRemote.Open("Trade", -1f, null);
            Assert.AreEqual(2, Tabs.Length, "Sell and Buy");
            Dock("Folio Station");
            hud.Draw();
            Assert.AreEqual(3, Tabs.Length);
            Tabs[2].Button.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "boost3", "dark", "leech", "cell" }, hud.FrameRoot.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Shots ")).Select(t => t.name.Substring(6)));
            Dock("Adit Station");
            hud.Draw();
            Assert.AreEqual(2, Tabs.Length, "the page is gone with the station");
            Assert.IsNull(Fill("boost3"));
        }

        [Test]
        public void OnePressFillsUpAndTheBarSaysWhatTheSimHas()
        {
            Game(("normal", 0), ("boost1", 40));
            Dock("Earth Station");
            ScreenRemote.Open("Trade", -1f, ShotsPage.Name);
            StringAssert.Contains("40 / 100", Plate("boost1"));
            var before = Sim.World.Find<Wallet>().Get(1).Free;
            Assert.AreEqual(500, before, "a new pilot's Lode");
            StringAssert.StartsWith("BUY 50 500", Words(Fill("boost1")), "as far as the Lode goes");
            Fill("boost1").Button.onClick.Invoke();
            Step(2);
            hud.Draw();
            Assert.AreEqual((90, "90"), (Count("boost1"), Bar[1].Charges));
            StringAssert.Contains("90 / 100", Plate("boost1"));
            Assert.AreEqual("NOT ENOUGH LODE.", Words(Fill("boost1")));
            Assert.IsFalse(Fill("boost1").Interactable);
            Sim.Send(new Command("debug.lode", 1, new Vec2(5000f, 0f)));
            Step(2);
            hud.Draw();
            StringAssert.StartsWith("FILL UP 100", Words(Fill("boost1")));
            Fill("boost1").Button.onClick.Invoke();
            Step(2);
            hud.Draw();
            Assert.AreEqual((100, "100", "FULL"), (Count("boost1"), Bar[1].Charges, Words(Fill("boost1"))));
        }

        [Test]
        public void AShotIsMadeReadyAtTheStationAndCountsDownInAFight()
        {
            Game(("normal", 0), ("boost1", 5));
            Dock("Earth Station");
            view.Digit(2);
            Step(2);
            Assert.IsTrue(Chosen("boost1") && Bar[1].Button.On, "chosen while docked");
            var at = new Vec2(-60f, -60f);
            var foe = Enumerable.Range(2, Sim.World.NextId - 2).Last(id => Sim.World.Npcs.Has(id) && Sim.World.Bodies.Has(id) && !Sim.World.Npcs.Get(id).Friendly);
            void Hold() { Sim.World.Bodies.Get(1) = Body.At(at); if (Sim.World.Bodies.Has(foe)) Sim.World.Bodies.Get(foe) = Body.At(at + new Vec2(12f, 0f)); }
            Hold();
            Step(2);
            Sim.Send(new Command("combat.focus", foe));
            Sim.Send(new Command("combat.fire", foe));
            for (var i = 0; i < 100 && Count("boost1") > 3; i++) { Hold(); Step(); }
            Assert.AreEqual((3, "3"), (Count("boost1"), Bar[1].Charges), "two bursts");
        }
    }
}
