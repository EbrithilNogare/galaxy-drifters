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
        /// <summary>The user's pick "Only the end" (card #494): nothing while the pieces fly, one thud as the last ones arrive.</summary>
        [TestCase("ore.taken", 0, 42)] [TestCase("wreck.looted", 0, 42)] [TestCase("ore.taken", 21, 21)] [TestCase("ore.taken", 6, 6)]
        public void CollectingIsHeardOnceAsItIsIn(string what, int breaks, int ticks)
        {
            Game();
            var says = new Says();
            var sim = new Simulation(1, new SoundSystem(SoundTuning.Of(GameData.Load())), says);
            var me = sim.World.Create(); sim.World.Bodies.Set(me, Body.At(Vec2.Zero));
            var rock = sim.World.Create(); sim.World.Bodies.Set(rock, Body.At(Vec2.Zero)); sim.World.Pickups.Set(rock, new Pickup { Radius = 1f, Break = breaks });
            says.What = new Event(what, me, rock);
            root.Driver.Run(sim);
            var at = -1;
            for (var t = 0; t < ticks + 30; t++)
            {
                root.Driver.Step(1);
                says.What = new Event("nothing", me);
                if (at < 0 && view.Player.Played.Count > 0) at = t;
            }
            Assert.AreEqual(new[] { "collect" }, view.Player.Played.ToArray());
            Assert.AreEqual(Mathf.Max(0, ticks - Mathf.RoundToInt(.4f * Simulation.TickRate)), at, 1f, "just before the end");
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
