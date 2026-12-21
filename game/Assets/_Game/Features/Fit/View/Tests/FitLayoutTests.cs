using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Fit.View.Tests
{
    /// <summary>What the Fit screen draws at its left and right (playtest 5): the floor keys top down, the module list under Inner, Engines and Lasers, and the least size of a key and a list tile on a phone.</summary>
    public class FitLayoutTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        sealed class Rig
        {
            public HudView Hud;
            public GameRoot Root;
            public FitScreen Screen;
        }

        static Rig Open()
        {
            var rig = new Rig { Hud = FitPickTests.Fitted(out var root, out _, out _), Root = root };
            var items = Locker.Of(root.Driver.Sim.World, 1).Items;
            items.Add("repair", 1, 1); items.Add("thruster", 1, 1); items.Add("laser", 1, 1);
            rig.Hud.Open(FitView.Screen);
            rig.Screen = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            return rig;
        }

        [Test]
        public void TheFloorKeysReadFromTheHullDownToFloorOne()
        {
            var rig = Open();
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, rig.Screen.KeyLayers, "Max Fighter: Hull, 2, 1");
            rig.Root.Driver.Sim.World.Ships.Get(1).Class = "nano";
            rig.Root.Driver.Step(2);
            Snapshot.DrawAll(rig.Root);
            rig.Hud.Close();
            rig.Hud.Open(FitView.Screen);
            var nano = rig.Hud.FrameRoot.GetComponentInChildren<FitScreen>();
            CollectionAssert.AreEqual(new[] { 1, 0 }, nano.KeyLayers, "a one-floor ship: Hull, 1");
        }

        [Test]
        public void TheListIsGroupedUnderInnerEnginesAndLasers()
        {
            var rig = Open();
            CollectionAssert.AreEqual(new[] { "Inner", "Engines", "Lasers" }, rig.Screen.Headings);
        }

        [Test]
        public void OnAPhoneKeysAndListTilesAreAtLeastAFingerTall()
        {
            foreach (var tapMin in new[] { 56, 72 })
            {
                Assert.GreaterOrEqual(FitScreen.KeyHeight(true, tapMin), tapMin);
                foreach (var inner in new[] { 120, 150, 200, 260, 330 })
                {
                    var cols = FitScreen.Columns(inner, 5, tapMin, true);
                    Assert.GreaterOrEqual((inner - (cols - 1) * 5) / cols, Mathf.Min(tapMin, inner), $"tap {tapMin}, list {inner} wide: {cols} across");
                }
            }
        }
    }
}
