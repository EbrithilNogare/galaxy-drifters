using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.View;
using GD.Features.Flight.View;
using GD.Features.Garage.Sim;
using GD.Features.Garage.View;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The loss of the player's ship in the View (task lost-ship-flow, docs/design/04-combat-death.md → Ship loss): the camera stays at the place while the lost ship bursts, then the Garage opens by itself on the lost class with a line about it, and the repair
    /// that follows plays on its picture without holding anything up. The loss is staged as the fight does it (a system first in the tick puts the free ship in and emits Core's ship.lost), in the whole game and, one feature at a time, without Combat and without the Garage.</summary>
    public partial class LossFlowTests
    {
        const int ExplosionTicks = 60;   // data/combat.json explosionSeconds 2

        /// <summary>Loses the ship the way the fight does: the free ship, and Core's event with the place.</summary>
        sealed class Loser : ISystem
        {
            public int Who;

            public void Tick(Simulation sim)
            {
                if (Who == 0 || !sim.World.Ships.Has(Who)) return;
                var at = sim.World.Bodies.Get(Who).Pos;
                sim.World.Ships.Get(Who).Class = "nano";
                sim.Emit(new GD.Core.Sim.Event(ShipEvents.Lost, Who, point: at));
                Who = 0;
            }
        }

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            ScreenRemote.Open = null;
            GarageView.Forget();
            ShipPicture.FreeAll();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static Simulation NewSim(out Loser loser)
        {
            var data = GameData.Load();
            loser = new Loser();
            var systems = new List<ISystem> { loser };
            systems.AddRange(GD.App.Sim.FeatureList.Systems(data));
            var sim = new Simulation(GameRoot.Seed, systems.ToArray());
            GD.App.Sim.NewGame.Start(sim, data, null, 0);
            return sim;
        }

        static GameRoot Game(out Loser loser)
        {
            GarageView.Forget();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Run(NewSim(out loser));
            root.Driver.Freeze();
            root.Driver.Step(3);
            Frame(root);
            return root;
        }

        /// <summary>One frame of every View that draws, in the order the game runs them.</summary>
        static void Frame(GameRoot root)
        {
            root.Draw();
            root.Bodies.Draw();
            foreach (var flight in Object.FindObjectsByType<FlightView>(FindObjectsSortMode.None)) flight.Draw();
            Object.FindAnyObjectByType<CombatView>()?.Draw();
            Object.FindAnyObjectByType<HudView>()?.Draw();
        }

        static void Step(GameRoot root, int ticks)
        {
            root.Driver.Step(ticks);
            Frame(root);
        }

        static void Do(GameRoot root, string type, float x = 0f)
        {
            root.Driver.Sim.Send(new Command(type, 1, new Vec2(x, 0f)));
            Step(root, 2);
        }

        /// <summary>The player over the station with the lode for a Micro, flying it.</summary>
        static void FlyMicro(GameRoot root)
        {
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(2).Pos);
            Do(root, "debug.lode", 20000f);
            Do(root, GarageFeature.BuyOf("micro"));
            Do(root, GarageFeature.BoardOf("micro"));
            Assert.AreEqual("micro", sim.World.Ships.Get(1).Class);
        }

        static Vec2 Station(GameRoot root) => root.Driver.Sim.World.Bodies.Get(2).Pos;
        static GameCamera Cam() => Object.FindAnyObjectByType<GameCamera>();
        static HudView Hud() => Object.FindAnyObjectByType<HudView>();
        static CombatView Combat() => Object.FindAnyObjectByType<CombatView>();

        [Test]
        public void TheCameraStaysWhereTheShipWasLostWhileItBurstsThenTheGarageOpensOnTheLostClass()
        {
            var root = Game(out var loser);
            FlyMicro(root);
            var at = Station(root);
            loser.Who = 1;
            root.Driver.Step(1);
            Frame(root);
            Assert.IsTrue(Combat().Exploding, "the lost Micro bursts");
            Assert.IsTrue(Cam().Holding);
            Assert.AreEqual(at.X, Cam().Focus.x, 0.01f, "the camera stays at the place, where the follow of the new ship would have taken it away");
            Assert.AreEqual(at.Y, Cam().Focus.z, 0.01f);
            Assert.AreEqual("nano", root.Driver.Sim.World.Ships.Get(1).Class, "the Sim has put the free ship in at once");
            Assert.IsNull(Hud().OpenScreen, "no screen while it bursts");
            Assert.Greater(Combat().Breakup.Parts, 3, "the pieces of the model");
            Step(root, 40);
            Assert.IsTrue(Combat().Exploding, "two seconds are 60 ticks");
            Assert.IsNull(Hud().OpenScreen);
            Step(root, ExplosionTicks - 40 + 1);
            Assert.IsFalse(Combat().Exploding);
            Assert.IsFalse(Cam().Holding, "the camera is the ship's again");
            var ship = root.Bodies.Of(1).position;
            Assert.AreEqual(ship.x, Cam().Focus.x, 0.01f, "and looks at it");
            Assert.AreEqual("Garage", Hud().OpenScreen, "the Garage opens by itself");
            Assert.AreEqual("micro", GarageView.Chosen, "on the lost class");
            Assert.AreEqual("Your Micro was lost with its cargo.", GarageView.Notice("micro"));
            Assert.IsTrue(root.Driver.Sim.World.Find<Hangar>().Get(1).HasLost("micro"));
        }

        [Test]
        public void WhatAVaultKeptIsNamedInTheLineOfTheGarage()
        {
            var root = Game(out var loser);
            FlyMicro(root);
            loser.Who = 1;
            Step(root, 1);
            root.Driver.Sim.World.Find<Hold>().Get(1).Items.Add("iron", 2750);   // what the Sim leaves of the cargo after a loss (TeskModulesTests)
            Step(root, ExplosionTicks + 1);
            Assert.AreEqual("Your Micro was lost. Its vault saved 2750 pieces of cargo.", GarageView.Notice("micro"));
        }

        [Test]
        public void TheFreeShipLostComesBackWithALineThatANewOneIsReady()
        {
            var root = Game(out var loser);
            loser.Who = 1;
            Step(root, 1);
            Assert.IsTrue(Combat().Exploding);
            Step(root, ExplosionTicks + 1);
            Assert.AreEqual("Garage", Hud().OpenScreen);
            Assert.AreEqual("nano", GarageView.Chosen);
            Assert.AreEqual("Your Nano was lost. A new one is ready.", GarageView.Notice("nano"));
        }

        [Test]
        public void APressSkipsTheRestOfTheExplosionAndMovesNothing()
        {
            var root = Game(out var loser);
            FlyMicro(root);
            loser.Who = 1;
            Step(root, 1);
            var before = root.Driver.Sim.World.Bodies.Get(1).Pos;
            Assert.IsTrue(Combat().Claim(Vector2.zero, Vec2.Zero, 1), "a press on the world is taken");
            Frame(root);
            Assert.IsTrue(Combat().Exploding, "a press in the first half second is only taken: the player was pressing already");
            Step(root, 20);
            Assert.IsTrue(Combat().Claim(Vector2.zero, Vec2.Zero, 1));
            Frame(root);
            Assert.IsFalse(Combat().Exploding, "later it ends the explosion");
            Assert.IsFalse(Cam().Holding);
            Assert.AreEqual("Garage", Hud().OpenScreen);
            Assert.AreEqual(before, root.Driver.Sim.World.Bodies.Get(1).Pos, "no move was ordered");
        }

        [Test]
        public void ASecondLossAnOpenScreenAndAReloadAllEndCleanlyWithThePlayerAtTheStation()
        {
            var root = Game(out var loser);
            FlyMicro(root);
            Hud().Open("Map");
            Assert.AreEqual("Map", Hud().OpenScreen);
            loser.Who = 1;
            Step(root, 1);
            Assert.IsNull(Hud().OpenScreen, "a screen left open would hide the explosion: it is closed");
            Step(root, 20);
            root.Driver.Sim.World.Ships.Get(1).Class = "micro";   // boarded again in a hurry
            loser.Who = 1;
            Step(root, 1);
            Assert.IsTrue(Combat().Exploding, "it bursts again");
            Step(root, ExplosionTicks - 2);
            Assert.IsTrue(Combat().Exploding, "from the second loss on, the first one's seconds do not count");
            Step(root, 5);
            Assert.IsFalse(Combat().Exploding);
            Assert.AreEqual("Garage", Hud().OpenScreen, "the Garage opens once");

            Hud().Close();
            FlyMicro(root);
            loser.Who = 1;
            Step(root, 1);
            Assert.IsTrue(Combat().Exploding);
            root.Driver.Run(NewSim(out _));   // a game loaded in the middle of it
            Frame(root);
            Assert.IsFalse(Combat().Exploding, "the Sim was replaced: the show ends where it stands");
            Assert.IsFalse(Cam().Holding);
            Assert.IsNull(Hud().OpenScreen, "and nobody opens a screen about a loss this game never had");
        }

        [Test]
        public void ARepairPlaysFiveSecondsOnThePictureAndNothingWaitsForIt()
        {
            var root = Game(out var loser);
            FlyMicro(root);
            loser.Who = 1;
            Step(root, 1);
            Step(root, ExplosionTicks + 1);
            Assert.AreEqual("Garage", Hud().OpenScreen);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(1) = Body.At(Station(root));   // to the station: the Sim deals only over a dock
            Assert.AreEqual(-1f, GarageView.RepairStart("micro"));
            Do(root, GarageFeature.BuyOf("micro"));
            var start = GarageView.RepairStart("micro");
            Assert.GreaterOrEqual(start, 0f, "the repair began when the Sim made it");
            Assert.IsTrue(sim.World.Find<Hangar>().Get(1).Owns("micro"), "the Sim repaired at once");
            Do(root, GarageFeature.BoardOf("micro"));
            Assert.AreEqual("micro", sim.World.Ships.Get(1).Class, "boarded at once, during the animation");
            Assert.AreEqual(start, GarageView.RepairStart("micro"), "boarding does not restart it");
            Step(root, 30);
            Hud().Open("Garage");   // the screen is made again
            Frame(root);
            Assert.AreEqual(start, GarageView.RepairStart("micro"), "a rebuild goes on from where it was");
            Do(root, GarageFeature.BoardOf("nano"));
            Assert.AreEqual("nano", sim.World.Ships.Get(1).Class, "another class at once");
            Step(root, 130);
            Assert.AreEqual(-1f, GarageView.RepairStart("micro"), "after five seconds it is done and gone");
            Hud().Close();
            Assert.IsNull(Hud().OpenScreen);
        }
    }
}
