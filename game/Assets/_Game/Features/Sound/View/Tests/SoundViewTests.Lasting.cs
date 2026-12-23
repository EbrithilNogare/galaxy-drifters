using System.Collections;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Sound.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Event = GD.Core.Sim.Event;

namespace GD.Features.Sound.View.Tests
{
    /// <summary>The sounds that are as long as what they stand for.</summary>
    public partial class SoundViewTests
    {
        /// <summary>The user's rule: a sound for something that lasts begins and ends with it.</summary>
        [TestCase("ore.taken", 0, 42, 5)] [TestCase("wreck.looted", 0, 42, 5)] [TestCase("ore.taken", 21, 21, 5)] [TestCase("ore.taken", 12, 12, 1)]
        public void CollectingIsCountedInTapsFromItsStartToItsEnd(string what, int breaks, int ticks, int taps)
        {
            Game();
            var says = new Says();
            var sim = new Simulation(1, new SoundSystem(SoundTuning.Of(GameData.Load())), says);
            var me = sim.World.Create(); sim.World.Bodies.Set(me, Body.At(Vec2.Zero));
            var rock = sim.World.Create(); sim.World.Bodies.Set(rock, Body.At(Vec2.Zero)); sim.World.Pickups.Set(rock, new Pickup { Radius = 1f, Break = breaks });
            says.What = new Event(what, me, rock);
            root.Driver.Run(sim);
            var at = new System.Collections.Generic.List<int>();
            for (var t = 0; t < ticks + 30; t++)
            {
                root.Driver.Step(1);
                says.What = new Event("nothing", me);
                while (at.Count < view.Player.Played.Count) at.Add(t);
            }
            Assert.AreEqual(taps, at.Count, string.Join(" ", view.Player.Played));
            Assert.AreEqual("collect_5", view.Player.Played.Last(), "it ends on the highest");
            Assert.AreEqual(0, at[0], "it begins with the collecting");
            var ring = view.Player.Length("collect_5") * Simulation.TickRate;
            if (taps > 1)
            {
                Assert.AreEqual("collect_1", view.Player.Played[0]);
                Assert.AreEqual(ticks, at.Last() + ring, 1.5f, "it ends with the collecting");
                for (var i = 2; i < at.Count; i++) Assert.AreEqual(at[1] - at[0], at[i] - at[i - 1], 1.01f, "evenly");
            }
        }

        [Test]
        public void AHitEndsWhenTheBeamDoes()
        {
            Game();
            Say(new Event("laser.hull", 1, 7));
            var plays = view.Player.GetComponents<AudioSource>();
            float Loud() => plays.Where(a => a.clip && a.clip.name == "hit_hull").Sum(a => a.volume);
            var full = Loud();
            Assert.Greater(full, 0f);
            Say(new Event("laser.rest", 8));
            view.Flow(.1f);
            Assert.AreEqual(full, Loud(), 1e-4f, "another ship's beam is over");
            Say(new Event("laser.rest", 7));
            view.Flow(.1f);
            Assert.AreEqual(full * .8f, Loud(), full * .02f, "it fades");
            for (var i = 0; i < 5; i++) view.Flow(.1f);
            Assert.AreEqual(0f, Loud());
        }

        [Test]
        public void ASliderIsHeardWhileItIsDraggedAndSavedWhenLetGo()
        {
            Game();
            var world = root.Driver.Sim.World;
            Assert.AreEqual(.6f, view.Volume(world, "effects"), 1e-5f);
            view.Try(1, 20);
            Assert.AreEqual(.2f, view.Volume(world, "effects"), 1e-5f, "heard at once");
            view.Try(0, 50);
            Assert.AreEqual(.1f, view.Volume(world, "effects"), 1e-5f, "the master turns it down too");
            Order("effects", 20); Order("master", 50);
            Assert.AreEqual(.1f, view.Volume(world, "effects"), 1e-5f, "the same once the game has it");
            Order("master", 100);
            Assert.AreEqual(.2f, view.Volume(world, "effects"), 1e-5f, "and the slider's try is forgotten");
        }
    }
}
