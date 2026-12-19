using System.Collections.Generic;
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
    /// <summary>The name tags over the friendly pilots (playtest 5: smaller names, the rank as the player's star badge, then HP and shield, no flicker).</summary>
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
            sol.Draw();
            for (int id = 1; id < root.Driver.Sim.World.NextId; id++) if (sol.Tags.AnchorOf(id).HasValue) return id;
            Assert.Fail("no friendly pilot has a tag on the screen");
            return 0;
        }

        [Test]
        public void ATagStaysOnTheExactProjectionOfItsPointAboveTheShipWhileTheCameraPansSmoothly()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var camera = Object.FindAnyObjectByType<GameCamera>();
            var model = root.Bodies.Of(id);
            var extents = ModelParts.BoundsOf(model.gameObject).extents;
            var above = model.position + new Vector3(0f, 0f, Mathf.Max(extents.x, extents.z) + PilotTags.Lift);   // the world point the tag hangs on
            var start = camera.Focus;
            var units = sol.Tags.Units;
            float worst = 0f, worstSnapped = 0f;
            for (int i = 0; i < 80; i++)
            {
                camera.LookAt(start + new Vector3(i * .037f, 0f, i * .023f));   // a smooth pan, a fraction of a pixel a frame
                sol.Draw();
                var at = sol.Tags.AnchorOf(id);
                Assert.IsTrue(at.HasValue, $"the tag stays on the screen in frame {i}");
                var vp = camera.Camera.WorldToViewportPoint(above);   // the camera's own projection, not the tag's formula
                var exact = new Vector2(vp.x * units.x, -(1f - vp.y) * units.y);
                worst = Mathf.Max(worst, (at.Value - exact).magnitude * sol.Tags.Scale);   // real pixels
                var snapped = new Vector2(Pixel.Round(at.Value.x), Pixel.Round(at.Value.y));   // what the old whole-unit snap made of the same frame
                worstSnapped = Mathf.Max(worstSnapped, (snapped - exact).magnitude * sol.Tags.Scale);
            }
            Assert.Less(worst, .01f, "the tag sits on the exact projection to a hundredth of a pixel in every frame of the pan");
            Assert.Greater(worstSnapped, .5f, "the old whole-unit snap was more than half a pixel off in some frame of the same pan (so this pan can tell the two apart)");
        }

        [Test]
        public void TheRankIsTheStarOfThePlayersBadgeAndAGameWithoutRanksShowsTheLevel()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var level = root.Driver.Sim.World.Npcs.Get(id).Level;
            var rank = sol.Slots.Rank(level).Value;
            var badge = sol.Tags.BadgeOf(id);
            Assert.NotNull(badge, "a star badge");
            Assert.AreEqual(rank.Step, badge.StepsShown, "a small star for each step in the class, as on the HUD");
            Assert.AreEqual(Color32.Lerp(rank.Color, Palette.White, .35f), badge.StarColor, "the class's colour, as the HUD mixes it");
            StringAssert.StartsWith(rank.Letter + rank.Step + " ", sol.Tags.TextOf(id));

            var was = sol.Slots.Rank;
            sol.Slots.Rank = null;
            try
            {
                sol.Draw();
                Assert.IsNull(sol.Tags.BadgeOf(id), "no ranks in the game: no badge");
                StringAssert.StartsWith("L" + level + " ", sol.Tags.TextOf(id), "the level's number");
            }
            finally { sol.Slots.Rank = was; }
        }

        [Test]
        public void TheBarsFollowTheHpAndTheShieldAFeatureGivesAndAFriendlyPilotsAreFull()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            Assert.IsNull(sol.Slots.Vitals?.Invoke(root.Driver.Sim, id), "Combat has no HP for a friendly pilot (never fought)");
            Assert.AreEqual((1f, 1f), sol.Tags.BarsOf(id), "so both bars show, always full (look only)");

            var was = sol.Slots.Vitals;
            try
            {
                sol.Slots.Vitals = (sim, e) => e == id ? new VitalsMark(30f, 100f, 0f, 0f) : (VitalsMark?)null;
                sol.Draw();
                Assert.AreEqual((.3f, -1f), sol.Tags.BarsOf(id), "HP only: no shield, no shield bar");
                sol.Slots.Vitals = (sim, e) => e == id ? new VitalsMark(100f, 100f, 25f, 50f) : (VitalsMark?)null;
                sol.Draw();
                Assert.AreEqual((1f, .5f), sol.Tags.BarsOf(id), "both bars, each its share");
                sol.Slots.Vitals = null;
                sol.Draw();
                Assert.AreEqual((-1f, -1f), sol.Tags.BarsOf(id), "no feature: no bars");
            }
            finally { sol.Slots.Vitals = was; }
        }

        [Test]
        public void TheWordsAreMadeAgainOnlyWhenTheLevelOrTheNameChanges()
        {
            var root = Game();
            var sol = Object.FindAnyObjectByType<SolView>();
            var id = Tagged(root, sol);
            var words = sol.Tags.TextOf(id);
            var seen = new List<string>();
            for (int i = 0; i < 5; i++) { sol.Draw(); seen.Add(sol.Tags.TextOf(id)); }
            foreach (var s in seen) Assert.AreSame(words, s, "the same string object: nothing was made again");
        }
    }
}
