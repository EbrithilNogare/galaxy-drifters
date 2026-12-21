using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Rim.Editor;
using GD.Features.Rim.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Rim.View.Tests
{
    /// <summary>The Rim's View on the real game: the model list is current, nothing is drawn inside the system, the warning says the right words at the right place, a storm draws rocks in the air with streaks and a burst
    /// when one lands, the arrow points to the star, and everything stays under its hard cap.</summary>
    public class RimViewTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static GameRoot Game(out RimView view)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            view = Object.FindAnyObjectByType<RimView>();
            view.Use(1920, 1080, false);   // a batch-mode camera has no screen size: the arrow is sized for a picture
            view.PoseTime = 10f;
            view.Draw();
            return root;
        }

        static Place Circle(GameRoot root) => root.Driver.Sim.World.Find<Place>().Get(1);

        static void Put(GameRoot root, float share)
        {
            var c = Circle(root);
            root.Driver.Sim.World.Bodies.Set(1, Body.At(c.Middle + new Vec2(c.Radius * share, 0)));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
        }

        [Test]
        public void TheModelListHasTheStones()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(RimSetup.Asset);
            Assert.NotNull(set, $"{RimSetup.Asset} is missing: run RimSetup");
            CollectionAssert.AreEqual(RimSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run RimSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void InsideTheSystemNothingIsDrawnAndNothingIsSaid()
        {
            var root = Game(out var view);
            Assert.That((view.Falling, view.FieldShown, view.BitsAlive, view.Warning.Shown), Is.EqualTo((0, 0, 0, RimWarning.Mode.None)));
            Put(root, 0.5f);
            view.Draw();
            Assert.That((view.Falling, view.FieldShown, view.Warning.Shown), Is.EqualTo((0, 0, RimWarning.Mode.None)), "half way out: still nothing");
            Put(root, 1f - 40f / 975f);
            view.Draw();
            Assert.That(view.Warning.Shown, Is.EqualTo(RimWarning.Mode.None), "40 cells inside the rim: the pill waits for warnCells (25), whatever the size of the system");
        }

        [Test]
        public void NearTheRimThePillWarnsAndTheFieldIsSeenButNoRockFalls()
        {
            var root = Game(out var view);
            Put(root, 0.99f);   // about 10 cells inside the rim (975 cells of radius): inside the 25 cells of data/rim.json warnCells
            root.Driver.Step(90);
            view.Draw();
            Assert.That(view.Warning.Shown, Is.EqualTo(RimWarning.Mode.Near));
            Assert.That(view.Arrow.Shown, Is.False, "no arrow yet");
            Assert.That(view.Falling, Is.EqualTo(0), "no rock falls inside");
            Assert.That(view.FieldShown, Is.GreaterThan(0), "the drifting field beyond the rim is already in sight");
        }

        [Test]
        public void OutsideRocksFallWithStreaksBurstAndTheArrowPointsToTheStar()
        {
            var root = Game(out var view);
            Put(root, 1.12f);
            int most = 0, streaks = 0, bursts = 0;
            var storms = root.Driver.Sim.World.Find<Storm>();
            for (int i = 0; i < 80; i++)
            {
                var landed = storms.Get(1).Landed;
                root.Driver.Step(1);
                Snapshot.DrawAll(root);
                most = Mathf.Max(most, view.Falling); streaks = Mathf.Max(streaks, view.StreaksShown);
                if (storms.Get(1).Landed > landed && view.BitsAlive > 0) bursts++;
            }
            Assert.That(view.Warning.Shown, Is.EqualTo(RimWarning.Mode.Storm));
            Assert.That(view.Arrow.Shown, Is.True, "the arrow to the star");
            Assert.That(view.Arrow.Canvas.renderMode, Is.EqualTo(RenderMode.WorldSpace), "it follows the ship, so it is in the 3D scene, not on the GUI's screen");
            var ship = root.Bodies.Of(1).position;
            Assert.That(Vector3.Distance(view.Arrow.Position, ship), Is.LessThan(20f), "on the ship, a little toward the camera");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(view.Arrow.Angle, 270f)), Is.LessThan(25f), "the star is west of the ship: the arrow points left (a turn of 270 degrees from straight down)");
            var was = (view.Arrow.Position, view.Arrow.Angle);
            view.Draw();
            Assert.That((view.Arrow.Position, view.Arrow.Angle), Is.EqualTo(was), "nothing moved: the arrow stands exactly where it stood (no snapping to pixels)");
            Assert.That(most, Is.InRange(1, RimTuning.Of(GameData.Load()).MaxRocks), "rocks in the air, under the cap");
            Assert.That(streaks, Is.GreaterThan(0), "each with a streak");
            Assert.That(bursts, Is.GreaterThan(0), "a burst for the rocks that landed");
            Assert.That(view.BitsAlive, Is.LessThanOrEqualTo(RimBits.Capacity));
            Assert.That(view.FieldShown, Is.InRange(1, RimTuning.Of(GameData.Load()).Look.FieldPool), "the field, under its cap");
        }

        [Test]
        public void TheFieldIsOnlyOutsideAndNeverMovesItsRocksBetweenFrames()
        {
            var root = Game(out var view);
            var place = Circle(root);
            var look = RimTuning.Of(GameData.Load()).Look;
            var field = new RimField(view.transform, look, new[] { new GameObject("stone") });
            int found = 0;
            for (int ix = 28; ix <= 108; ix++)   // squares round the rim east of the star (x = 754: square 68)
                for (int iz = -40; iz <= 40; iz++)
                {
                    var rock = field.RockOf(ix, iz, place);
                    if (!rock.HasValue) continue;
                    found++;
                    Assert.That((rock.Value - place.Middle).Length, Is.GreaterThan(place.Radius), "outside the circle only");
                    Assert.That(field.RockOf(ix, iz, place), Is.EqualTo(rock), "the same place every time");
                }
            Assert.That(found, Is.GreaterThan(100));
            field.Destroy();
        }
    }
}
