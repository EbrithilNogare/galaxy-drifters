using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Combat.View;
using GD.Features.Fit.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>Two features together on the real game (decisions 2026-12-14: a ship flies with exactly the guns fitted): what the fitting feature fits, the combat feature draws. No laser, no gun; a heavy laser shows
    /// the heavy gun; an NPC shows the guns of data/foes.json on its first slots and nothing on the rest. It lives here, not in either feature, so removing one breaks no test of the other.</summary>
    public class GunsTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static string[] Guns(Transform model)
        {
            var anchors = CombatView.LaserAnchors(model);
            return Enumerable.Range(0, anchors.Count).Select(i => anchors[i].childCount == 0 ? null : string.Join(",", anchors[i].Cast<Transform>().Select(t => t.name))).ToArray();
        }

        [Test]
        public void AShipFliesWithExactlyTheGunsFitted()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            Snapshot.DrawAll(root);   // the pilots' models (Sol's View) as a frame draws them
            var sim = root.Driver.Sim;
            var combat = Object.FindAnyObjectByType<CombatView>();
            var shape = new FitRules(GameData.Load()).Ship("nano").Shape;
            var slot = shape.Inner + shape.Engines;
            combat.Draw();
            CollectionAssert.AreEqual(new[] { "gun:laser" }, Guns(root.Bodies.Of(1)), "the Nano starts with its pulse laser fitted, and its gun shows");
            sim.Send(new Command(FitFeature.Take, 1, new Vec2(slot, 0)));
            root.Driver.Step(2);
            combat.Draw();
            CollectionAssert.AreEqual(new string[] { null }, Guns(root.Bodies.Of(1)), "no laser fitted: no gun on the ship");
            Locker.Of(sim.World, 1).Items.Add("heavy", 1, 1);
            sim.Send(new Command(FitFeature.PlaceOf("heavy", 1), 1, new Vec2(slot, 0)));
            root.Driver.Step(2);
            combat.Draw();
            CollectionAssert.AreEqual(new[] { "gun:heavy" }, Guns(root.Bodies.Of(1)), "a heavy laser shows the heavy gun");
            var crew = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Class == "midt" && !sim.World.Npcs.Get(id).Friendly);
            var foe = GameData.Load().Get(GD.Features.Combat.Sim.Foe.Topic()).First(f => f.Id == "midt");
            var shown = Guns(root.Bodies.Of(crew));
            for (var i = 0; i < shown.Length; i++)
                Assert.AreEqual(i < foe.Guns.Length ? "gun:" + foe.Guns[i] : null, shown[i], "an NPC shows the guns of data/foes.json on its first slots, nothing on the rest");
        }
    }
}
