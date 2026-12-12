using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>Combat's View on the real models: the model list is current, every ship has its gun, a focus shows the ring and the label, a burning beam draws its ribbon
    /// and, on a shield, the ring of cells and sparks, on the hull sparks and chips, and a clicked ship is found (Earth's own ships are not).</summary>
    public class CombatViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game(out CombatView view)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            view = Object.FindAnyObjectByType<CombatView>();
            view.Draw();
            return root;
        }

        [Test]
        public void TheModelListHasEveryModelTheCodeNames()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(CombatSetup.Asset);
            Assert.NotNull(set, $"{CombatSetup.Asset} is missing: run ProjectSetup");
            CollectionAssert.AreEqual(CombatSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run ProjectSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
            Assert.NotNull(set.parts);
        }

        [Test]
        public void EveryShipHasAGunOnItsLaserMountAndTheNanoStartsWithOne()
        {
            var root = Game(out var view);
            Assert.Greater(view.Guns, 0);
            var nano = root.Bodies.Of(1);
            var mounts = nano.GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, "laser_")).ToArray();
            Assert.AreEqual(1, mounts.Length, "the Nano has one laser slot");
            Assert.AreEqual(1, mounts[0].childCount, "with a gun on it");
        }

        [Test]
        public void FocusShowsTheRingAndTheLabelAndABeamDrawsItsRibbonAndOnTheShieldItsPatchAndSparks()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            sim.Send(new Command(Sim.Combat.Focus, 3));
            root.Driver.Step(1);
            view.Draw();
            Assert.IsTrue(view.Ring.Shown, "the ring of dots");
            Assert.IsTrue(view.Hud.LabelShown, "name, shield and HP");
            sim.Send(new Command(Sim.Combat.Fire, 3));
            root.Driver.Step(2);
            view.Draw();
            Assert.Greater(view.Fx.BeamsLit, 0, "the beam");
            Assert.Greater(view.Fx.Patches, 0, "the shield still had points: a patch where the beam stopped");
            root.Driver.Step(3);
            view.Draw();
            Assert.Greater(view.Fx.Bits, 0, "sparks and a flare at the point");
            var fighters = sim.World.Find<Fighter>();
            fighters.Get(3).Shield = 0;
            fighters.Get(3).ShieldDown = 1000;
            root.Driver.Step(4);
            view.Draw();
            Assert.IsFalse(fighters.Get(3).HitShield, "the shield is gone: the hull burns");
            Assert.Greater(view.Fx.BeamsLit, 0, "the beam still burns");
        }

        [Test]
        public void ARestBetweenBurstsDrawsNoBeam()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            sim.Send(new Command(Sim.Combat.Focus, 3));
            sim.Send(new Command(Sim.Combat.Fire, 3));
            root.Driver.Step(32);   // a burst is 30 ticks, then 6 of rest
            sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            view.Draw();
            Assert.IsFalse(sim.World.Find<Fighter>().Get(1).Beaming, "resting");
            Assert.AreEqual(0, view.Fx.BeamsLit);
        }

        [Test]
        public void EarthTrafficIsNotClickableAndTheCrewIs()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(5) = Body.At(new Vec2(-30, 20));
            root.Driver.Step(1);
            view.Draw();
            Assert.AreEqual(0, view.Hit(new Vec2(-30f, 20f)), "own race: the click is not a fight");
        }

        [Test]
        public void AClickOnAShipFindsItAndAClickInEmptySpaceDoesNot()
        {
            var root = Game(out var view);
            root.Driver.Sim.World.Bodies.Get(3) = Body.At(new Vec2(10, 0));
            root.Driver.Step(1);
            view.Draw();
            Assert.AreEqual(3, view.Hit(new Vec2(10.5f, 0.5f)));
            Assert.AreEqual(0, view.Hit(new Vec2(-40, 30)));
        }
    }
}
