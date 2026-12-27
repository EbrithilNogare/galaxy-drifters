using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hush.Editor;
using GD.Features.Hush.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Hush.View.Tests
{
    /// <summary>The Hush's View on the real game in the Hollow: the model list is current, nothing of it is made elsewhere, a star is dark until it wakes and then brightens slowly and never in a jump, and one that nobody sees is a ripple in the dark. How one falls apart takes Combat too: Editor/Tests/HushMeetsCombatTests.</summary>
    public class HushViewTests
    {
        GameRoot root;
        HushView view;

        Simulation Sim => root.Driver.Sim;
        World World => Sim.World;
        static readonly Vec2 Off = new Vec2(6f, -40f);
        Vec2 Beside => view.Stars.Count > 0 ? HushFeature.Of(GameData.Load(), "hollow").Stars[0].At + Off : default;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Game(string system = "hollow")
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system });
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            view = Object.FindAnyObjectByType<HushView>();
            Snapshot.DrawAll(root);
        }

        ref HushSwarm Swarm
        {
            get
            {
                var all = World.Find<HushSwarm>();
                var id = 1;
                while (!all.Has(id)) id++;
                return ref all.Get(id);
            }
        }

        void Stay(int ticks, Vec2 at)
        {
            for (var i = 0; i < ticks; i++)
            {
                World.Bodies.Set(1, Body.At(at));
                root.Driver.Step(1);
            }
            Snapshot.DrawAll(root); Snapshot.DrawAll(root);
        }

        [Test]
        public void TheModelListIsTheDatas()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(HushSetup.Asset);
            Assert.NotNull(set, $"{HushSetup.Asset} is missing: run HushSetup");
            CollectionAssert.AreEqual(HushSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run HushSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void AnotherSystemHasNothingOfIt()
        {
            Game("leaving");
            Assert.IsNull(view.Stars);
            Assert.AreEqual((0, 0, (string)null), (view.Ships, view.Marks.Count, view.Line.Text));
        }

        [Test]
        public void AStarIsDarkUntilItWakesAndThenBrightensWithoutAJump()
        {
            Game();
            Stay(2, Beside);
            Assert.AreEqual(3, view.Stars.Count);
            var asleep = view.Stars.CrackOf(0).maxColorComponent;
            Assert.IsFalse(view.Marks.Any(m => m.Kind == DarkKind.Glow), "asleep nothing of it shines through the dark");
            Swarm.Left = 1;
            Stay(2, Beside);
            Assert.AreEqual(HushPhase.Waking, Swarm.Phase);
            Assert.AreEqual(HushLine.HereText, view.Line.Text);
            var top = 0f; var step = 0f; var last = view.Stars.CrackOf(0).maxColorComponent;
            while (Swarm.Phase == HushPhase.Waking)
            {
                Stay(3, Beside);
                var now = view.Stars.CrackOf(0).maxColorComponent;
                step = Mathf.Max(step, Mathf.Abs(now - last)); last = now; top = Mathf.Max(top, now);
            }
            Assert.Greater(top, 10f * asleep, "it burns at the end");
            Assert.Less(step, .06f * top, "in a tenth of a second it changes by a few percent at most: nothing flashes");
            Assert.IsTrue(view.Marks.Any(m => m.Kind == DarkKind.Glow && m.Strength > .5f), "and shines through the dark");
            Assert.AreEqual(0f, view.Stars.LitOf(1), "the others sleep on");
        }

        [Test]
        public void OneThatNobodySeesIsARippleInTheDark()
        {
            Game();
            Swarm.Left = 1;
            Stay(2, Beside);
            Swarm.Left = 1;
            Stay(6 * Simulation.TickRate, Beside);
            Assert.AreEqual(7, view.Ships);
            var one = Swarm.Members[0];
            void Hold(float away, int ticks) { for (var i = 0; i < ticks; i++) { World.Bodies.Set(1, Body.At(Beside)); World.Bodies.Set(one, Body.At(Beside + new Vec2(away, 0f))); root.Driver.Step(1); } World.Bodies.Set(one, Body.At(Beside + new Vec2(away, 0f))); Snapshot.DrawAll(root); Snapshot.DrawAll(root); }
            bool Ripple() => view.Marks.Any(m => m.Kind == DarkKind.Ripple && (SimSpace.ToSim(m.At) - World.Bodies.Get(one).Pos).Length < 1f && m.Strength > .05f);
            Hold(45f, 3);
            Assert.IsTrue(Ripple(), "far off: only a ripple");
            Hold(12f, 3);
            Assert.IsFalse(Ripple(), "close up it is seen");
        }

        [TestCase(200f, 0f, "east")]
        [TestCase(-150f, 150f, "north-west")]
        [TestCase(0f, -200f, "south")]
        public void TheWarningSaysWhereTheStarLies(float x, float y, string way) => StringAssert.EndsWith("in the " + way, HushLine.Waking(new Vec2(x, y), 90f));
    }
}
