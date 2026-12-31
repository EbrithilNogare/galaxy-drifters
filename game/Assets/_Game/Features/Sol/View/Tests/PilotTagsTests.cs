using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.View.Tests
{
    /// <summary>The labels over the friendly pilots (the shared 3D label in its quiet look): the rank as the player's star badge, the name always, HP and shield only on the focused pilot, no flicker.</summary>
    public class PilotTagsTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(90);
            return root;
        }

        static int Tagged(GameRoot root, SolView sol)
        {
            sol.Tags.Use(1920, 1080, false);
            sol.Draw();
            for (int id = 1; id < root.Driver.Sim.World.NextId; id++) if (sol.Tags.LabelOf(id) is { Active: true }) return id;
            Assert.Fail("no friendly pilot has a label on the screen");
            return 0;
        }

        [Test]
        public void ALabelStaysOnTheExactProjectionOfTheFootAboveItsShipWhileTheCameraPansSmoothly()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var camera = Object.FindAnyObjectByType<GameCamera>();
            var model = root.Bodies.Of(id);
            var start = camera.Focus;
            float worst = 0f;
            ShipLabels.Panels(new Rect[0]);   // no panel in the way: every label stands over its ship
            for (int i = 0; i < 80; i++)
            {
                camera.LookAt(start + new Vector3(i * .037f, 0f, i * .023f));   // a smooth pan, a fraction of a pixel a frame
                sol.Draw();
                var label = sol.Tags.LabelOf(id);
                Assert.IsTrue(label is { Active: true }, $"the label stays on the screen in frame {i}");
                var foot = sol.Tags.Labels.Foot(model.position, ShipLabels.RadiusOf(model), true);
                var vp = camera.Camera.WorldToViewportPoint(foot);   // the camera's own projection of the point above the ship
                var at = camera.Camera.WorldToViewportPoint(label.Position);
                worst = Mathf.Max(worst, new Vector2(at.x - vp.x, at.y - vp.y).magnitude);
                Assert.Greater(vp.y, camera.Camera.WorldToViewportPoint(model.position).y, "above the ship, not over its hull");
            }
            Assert.Less(worst, 1e-4f, "the label sits on the projection of its foot in every frame of the pan (the engine moves it, nothing is rounded to a pixel)");
        }

        [Test]
        public void TheRankIsTheStarOfThePlayersBadgeAndAGameWithoutRanksShowsTheLevel()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var level = root.Driver.Sim.World.Npcs.Get(id).Level;
            var rank = sol.Slots.Rank(level).Value;
            var badge = sol.Tags.LabelOf(id).Badge;
            Assert.NotNull(badge, "a star badge");
            Assert.AreEqual(rank.Step, badge.StepsShown, "a small star for each step in the class, as on the HUD");
            Assert.AreEqual(Color32.Lerp(rank.Color, Palette.White, .35f), badge.StarColor, "the class's colour, as the HUD mixes it");
            Assert.IsFalse(sol.Tags.LabelOf(id).LevelShown, "the star replaces the number");

            var was = sol.Slots.Rank;
            sol.Slots.Rank = null;
            try
            {
                sol.Draw();
                Assert.IsNull(sol.Tags.LabelOf(id).Badge, "no ranks in the game: no badge");
                Assert.AreEqual("L" + level, sol.Tags.LabelOf(id).LevelText, "the level's number");
            }
            finally { sol.Slots.Rank = was; }
        }

        [Test]
        public void TheBarsShowOnlyOnTheFocusedPilotAndFollowTheHpAndShieldAFeatureGivesElseTheyAreFull()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var was = (sol.Slots.Focused, sol.Slots.Vitals);
            try
            {
                sol.Slots.Focused = () => 0;
                sol.Draw();
                Assert.IsFalse(sol.Tags.LabelOf(id).BarsShown, "nobody is focused: the name alone");
                sol.Slots.Focused = () => id;
                sol.Slots.Vitals = (sim, e) => null;
                sol.Draw();
                Assert.IsTrue(sol.Tags.LabelOf(id).BarsShown, "the focused pilot shows its bars");
                Assert.AreEqual((1f, 1f), (sol.Tags.LabelOf(id).HpShare, sol.Tags.LabelOf(id).ShieldShare), "a friendly pilot has no fight numbers: both bars full (look only)");
                sol.Slots.Vitals = (sim, e) => e == id ? new VitalsMark(30f, 100f, 0f, 0f) : (VitalsMark?)null;
                sol.Draw();
                Assert.AreEqual(.3f, sol.Tags.LabelOf(id).HpShare, .011f, "its HP");
                Assert.AreEqual(0f, sol.Tags.LabelOf(id).ShieldShare, .011f, "no shield: an empty track");
                sol.Slots.Vitals = (sim, e) => e == id ? new VitalsMark(100f, 100f, 25f, 50f) : (VitalsMark?)null;
                sol.Draw();
                Assert.AreEqual(.5f, sol.Tags.LabelOf(id).ShieldShare, .011f, "its shield");
                sol.Slots.Focused = () => id + 1000;
                sol.Draw();
                Assert.IsFalse(sol.Tags.LabelOf(id).BarsShown, "the focus moved on: the bars go");
                sol.Slots.Focused = null;
                sol.Draw();
                Assert.IsFalse(sol.Tags.LabelOf(id).BarsShown, "no feature says who is focused: no bars");
            }
            finally { (sol.Slots.Focused, sol.Slots.Vitals) = was; }
        }

        [Test]
        public void TheNameIsAlwaysThereAndSmallerThanAnEnemysAndNeverUnderTheLegibleMinimum()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var label = sol.Tags.LabelOf(id);
            Assert.IsNotEmpty(label.Name, "the call sign");
            Assert.IsFalse(label.BarsShown, "bars only on focus");
            Assert.AreEqual(sol.Tags.Labels.Quiet.Name, label.NameText.Size, 1e-4f);
            Assert.Less(sol.Tags.Labels.Quiet.Name, sol.Tags.Labels.Look.Name, "smaller than the name over an enemy (playtest 5)");
            sol.Tags.Use(2532, 1170, true);
            try
            {
                sol.Draw();
                Assert.GreaterOrEqual(sol.Tags.LabelOf(id).NameText.Size, .7f, "on a phone not smaller than the desktop's: it is read on a small screen");
            }
            finally { sol.Tags.Auto(); }
        }

        [Test]
        public void TheWordsAreMadeAgainOnlyWhenTheLevelOrTheNameChanges()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var words = sol.Tags.LabelOf(id).Name;
            for (int i = 0; i < 5; i++) { sol.Draw(); Assert.AreSame(words, sol.Tags.LabelOf(id).Name, "the same string object: nothing was made again"); }
        }
    }
}
