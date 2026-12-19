using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.View;
using GD.Features.Garage.Sim;
using GD.Features.Garage.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The loss with a finger still down, and with only one of the two features in the game.</summary>
    public partial class LossFlowTests
    {
        [Test]
        public void AFingerHeldDownWhenTheShipIsLostSteersTheNewOneNoMore()
        {
            var root = Game(out var loser);
            var pointer = Object.FindAnyObjectByType<PointerInput>();
            var held = typeof(PointerInput).GetField("held", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            held.SetValue(pointer, true);
            Step(root, 1);
            Assert.IsTrue((bool)held.GetValue(pointer), "it steers as long as the ship lives");
            loser.Who = 1;
            Step(root, 1);
            Assert.IsFalse((bool)held.GetValue(pointer), "the woken ship stays in its dock, where the Garage deals");
        }

        /// <summary>A game with only one View feature started, no Hud, no scene (a Sim of the whole game under it): what that feature does alone.</summary>
        static ViewContext Alone(out TickDriver driver, out Loser loser, out GameCamera camera)
        {
            var data = GameData.Load();
            driver = new GameObject("Driver").AddComponent<TickDriver>();
            var sim = NewSim(out loser);
            driver.Run(sim);
            driver.Freeze();
            camera = GameCamera.Create();
            var bodies = BodyViews.Create(driver);
            var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = "micro";
            bodies.Add(1, model);
            return new ViewContext(driver, camera, bodies, data, 1);
        }

        [Test]
        public void WithoutTheGarageTheExplosionEndsAtTheShip()
        {
            var view = Alone(out var driver, out var loser, out var camera);
            var combat = CombatView.Start(view);
            driver.Step(3);
            view.Bodies.Draw();
            combat.Draw();
            var opened = new List<string>();
            ScreenRemote.Open = (id, _, _) => opened.Add(id);
            loser.Who = 1;
            driver.Step(1);
            combat.Draw();
            Assert.IsTrue(combat.Exploding);
            Assert.IsTrue(camera.Holding);
            driver.Step(ExplosionTicks + 1);
            combat.Draw();
            Assert.IsFalse(combat.Exploding);
            Assert.IsFalse(camera.Holding);
            var ship = view.Bodies.Of(1).position;
            Assert.AreEqual(ship.x, camera.Focus.x, 0.01f, "back at the ship");
            CollectionAssert.AreEqual(new[] { "" }, opened, "nothing but the closing of a screen: no Garage in this game");
        }

        [Test]
        public void WithoutCombatTheGarageStillOpensAtOnceOnTheLostClass()
        {
            var view = Alone(out var driver, out var loser, out _);
            GarageView.Start(view);
            driver.Step(3);
            var opened = new List<(string id, string tab)>();
            ScreenRemote.Open = (id, _, tab) => opened.Add((id, tab));
            var sim = driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            sim.Send(new Command("debug.lode", 1, new Vec2(20000f, 0f)));
            driver.Step(2);
            sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
            driver.Step(2);
            sim.Send(new Command(GarageFeature.BoardOf("micro"), 1));
            driver.Step(2);
            loser.Who = 1;
            driver.Step(1);
            Assert.AreEqual(2, opened.Count, "the screen that was open is closed, then the Garage opens: nothing waits for an explosion that is not in the game");
            Assert.AreEqual("", opened[0].id);
            Assert.IsNull(opened[0].tab);
            Assert.AreEqual("Garage", opened[1].id);
            Assert.AreEqual("micro", opened[1].tab);
            Assert.AreEqual("Your Micro was lost with its cargo.", GarageView.Notice("micro"));
        }
    }
}
