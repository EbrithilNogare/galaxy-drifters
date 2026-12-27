using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hush.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The Hush on screen where two features meet: Combat draws one that falls apart (<see cref="Apart"/>) on the model the Hush's View made, from the pieces cut beforehand, and gives it its own look back when it is whole.</summary>
    public class HushMeetsCombatTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void EveryShipThatMendsIsCutIntoItsPieces()
        {
            var cut = Resources.Load<ApartModels>(ApartModels.Resource);
            Assert.NotNull(cut, "run ApartSetup (Features/Combat/Editor)");
            foreach (var p in GameData.Load().Get(HushPlan.Topic()))
                foreach (var m in p.Members)
                {
                    Assert.IsTrue(cut.Find(m.Model, out var e), m.Model + " is not cut: run ApartSetup");
                    Assert.Greater(e.mesh.vertexCount, 500, m.Model);
                    Assert.That(e.hearts.Length, Is.InRange(4, ApartModels.MostPieces));
                    Assert.LessOrEqual(e.paints.Length, ApartModels.MostPaints);
                }
        }

        [Test]
        public void OneInPiecesIsDrawnSoUntilItIsWhole()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "hollow" });
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var world = root.Driver.Sim.World;
            var beside = HushFeature.Of(GameData.Load(), "hollow").Stars[0].At + new Vec2(6f, -40f);
            var swarms = world.Find<HushSwarm>();
            var id = 1;
            while (!swarms.Has(id)) id++;
            var one = 0;
            void Hold(int ticks)
            {
                for (var i = 0; i < ticks; i++)
                {
                    world.Bodies.Set(1, Body.At(beside));
                    if (one != 0) world.Bodies.Set(one, Body.At(beside + new Vec2(12f, 0f)));
                    root.Driver.Step(1);
                }
                if (one != 0) world.Bodies.Set(one, Body.At(beside + new Vec2(12f, 0f)));
                Snapshot.DrawAll(root); Snapshot.DrawAll(root);
            }
            swarms.Get(id).Left = 1; Hold(2);
            swarms.Get(id).Left = 1; Hold(6 * Simulation.TickRate);
            one = swarms.Get(id).Members[0];
            Hold(3);
            var combat = Object.FindAnyObjectByType<CombatView>();
            var body = root.Bodies.Of(one);
            int Seen() => body.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled);
            var own = Seen();
            world.Npcs.Get(one).Apart = 30 * Simulation.TickRate; world.Find<Fighter>().Get(one).Hp = 0f;
            Hold(5 * Simulation.TickRate);
            Assert.AreEqual(1, combat.Pieces.Count);
            Assert.Greater(combat.Pieces.OpenOf(one), .7f);
            Assert.AreEqual(1, Seen(), "one draw for all of it");
            world.Npcs.Get(one).Apart = 2;
            Hold(3);
            Assert.AreEqual(0, combat.Pieces.Count);
            Assert.AreEqual(own, Seen(), "its own look again");
        }
    }
}
