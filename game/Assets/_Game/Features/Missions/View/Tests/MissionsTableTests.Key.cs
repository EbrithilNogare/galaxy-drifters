using System.Linq;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using NUnit.Framework;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>The big key of the Active tab: what it says is what a press does, for every mission.</summary>
    public partial class MissionsTableTests
    {
        World World => root.Driver.Sim.World;

        void Stand(bool docked) => World.Bodies.Get(1) = Body.At(docked ? World.Bodies.Get(2).Pos : new Vec2(420f, -260f));

        void HoldIron(int n) { var items = World.Find<Hold>().Get(1).Items; items.Add("iron", n - items.Of("iron")); }

        string Label(MissionsScreen screen, string order = MissionsFeature.Main)
        {
            screen.Show(MissionsScreen.TabActive, order);
            return screen.BigKey?.Label;
        }

        [Test]
        public void TheKeyFollowsTheLessonsOfTheFirstMission()
        {
            Orders(0);
            var screen = Open();
            string At(int step, int iron, bool docked)
            {
                World.Find<Orders>().Get(1).Step = step;
                World.Find<Orders>().Get(1).Track = MissionsFeature.Main;
                HoldIron(iron); Stand(docked);
                return Label(screen);
            }
            Assert.AreEqual("Take the order", At(0, 0, true));
            Assert.AreEqual("Show on the map", At(1, 12, true), "40 are asked: handing in 12 would undo the lesson");
            Assert.AreEqual("Set course to Earth Station", At(2, 40, false));
            Assert.AreEqual("Hand in", At(2, 40, true));
            Assert.AreEqual("Show on the map", At(3, 0, true), "nothing to sell yet");
            Assert.AreEqual("Open Trade", At(3, 20, true), "this load is the player's own");
            Assert.AreEqual("Open Trade", At(4, 0, true));
            Assert.AreEqual("Hand in", At(5, 20, true));
            HoldIron(0);
        }

        [Test]
        public void AFullHoldGoesHomeAndAPieceIsForOneOrder()
        {
            Orders(Chain.Length, Iron(9000), Iron(150));
            var screen = Open();
            Stand(false);
            HoldIron(200);
            Assert.AreEqual("Show on the map", Label(screen, "c0"), "room for more");
            Assert.AreEqual("Show on the map", Label(screen, "c1"), "the 200 are for the first contract");
            HoldIron(World.Find<Hold>().Get(1).Capacity);
            Assert.AreEqual("Set course to Earth Station", Label(screen, "c0"));
            Assert.IsTrue(screen.WordsRoom.GetComponentsInChildren<UiText>().Any(t => t.Text.StartsWith("The hold is full", System.StringComparison.OrdinalIgnoreCase)));
            Stand(true);
            Assert.AreEqual("Hand in", Label(screen, "c0"));
            Assert.AreNotEqual("Hand in", Label(screen, "c1"));
            HoldIron(0);
        }

        [Test]
        public void WhatTheKeySaysIsWhatAPressDoesForEveryMission()
        {
            var opened = (id: "", tab: "");
            var before = ScreenRemote.Open;
            var screen = Open();
            ScreenRemote.Open = (id, _, tab) => opened = (id, tab);
            try
            {
                for (var main = 0; main < Chain.Length; main++)
                    foreach (var docked in new[] { false, true })
                        foreach (var order in new[] { Story(main), "c0", "c1", "c2" })
                        {
                            Orders(main, Iron(), new Job { Resource = "cobalt", N = 300, To = "shallows" }, new Job { Resource = "cobalt", N = 300, To = "shallows", Aboard = true });
                            World.Find<Orders>().Get(1).Step = 99;
                            Stand(docked);
                            var at = $"{Chain[main]}, {order}, docked {docked}";
                            var label = Label(screen, order);
                            Assert.IsNotNull(label, at);
                            if (label == "Load" || label == "Hand in" || label == "Hand over") { Assert.IsTrue(docked, at + ": " + label); continue; }
                            root.Driver.Sim.Send(new Command(Commands.Stop, 1));   // the course of the press before
                            root.Driver.Step(1);
                            Stand(docked);
                            opened = ("", "");
                            screen.BigKey.Value.Click();
                            root.Driver.Step(3);
                            var moves = World.Bodies.Get(1).Vel.Length > .01f;
                            Assert.AreEqual("Map", opened.id, at + ": " + label);
                            var here = opened.tab == "Universe-sol";
                            if (label == "Show on the map") Assert.IsTrue(here && !moves, $"{at}: {label}, the Map opens on {opened.tab}, moves {moves}");
                            else
                            {
                                StringAssert.StartsWith("Set course to ", label, at);
                                Assert.AreEqual(here, moves, $"{at}: {label}, the Map opens on {opened.tab}");
                                if (!here) Assert.AreEqual("Set course to " + screen.Table.SystemName, label, at + ": the table shows the same system");
                            }
                        }
            }
            finally { ScreenRemote.Open = before; }
        }
    }
}
