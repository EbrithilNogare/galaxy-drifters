using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Intro.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Intro.View.Tests
{
    /// <summary>The intro film on the real game: the model list is current, a game driven by a tool starts without the film, every shot builds, and the game waits while it plays and goes on when it is skipped or over.</summary>
    public class IntroViewTests
    {
        int seen;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Remember() => seen = PlayerPrefs.GetInt(IntroView.SeenKey, 0);

        [TearDown]
        public void Clean()
        {
            if (seen == 0) PlayerPrefs.DeleteKey(IntroView.SeenKey); else PlayerPrefs.SetInt(IntroView.SeenKey, seen);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static IntroView Game(out GameRoot root)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            return Object.FindAnyObjectByType<IntroView>();
        }

        [Test]
        public void TheModelListIsCurrent()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(IntroSetup.Asset);
            Assert.NotNull(set, $"{IntroSetup.Asset} is missing: run IntroSetup");
            CollectionAssert.AreEqual(IntroSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run IntroSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void AGameDrivenByAToolStartsWithoutTheFilm()
        {
            var intro = Game(out var root);
            Assert.NotNull(intro);
            Assert.IsFalse(intro.Playing);
            Assert.IsFalse(root.Driver.Frozen);
        }

        [Test]
        public void EveryShotStandsOnTheStageAndTheFilmEndsByItself()
        {
            var intro = Game(out var root);
            intro.Play();
            Assert.IsTrue(intro.Playing);
            Assert.IsTrue(root.Driver.Frozen, "the world waits");
            Assert.AreEqual(1, PlayerPrefs.GetInt(IntroView.SeenKey, 0), "noted on the device");
            for (var i = 0; i < intro.Film.Count; i++)
            {
                intro.Seek(i, 1f);
                var wanted = intro.Film[i].Things.Sum(t => t.Count);
                Assert.AreEqual(wanted, intro.Things, intro.Film[i].Id);
            }
            intro.Seek(0, 0f);
            for (var i = 0; i < 60 && intro.Playing; i++) intro.Advance(.5f);
            Assert.IsFalse(intro.Playing);
            Assert.IsFalse(root.Driver.Frozen);
        }

        [Test]
        public void SkipEndsItAtOnceAndTheGameGoesOn()
        {
            var intro = Game(out var root);
            intro.Play();
            intro.Skip();
            Assert.IsFalse(intro.Playing);
            Assert.IsFalse(root.Driver.Frozen);
            Assert.IsNull(intro.Root, "no canvas left over the game");
        }

        [Test]
        public void AGameThatWasStandingStillStaysSo()
        {
            var intro = Game(out var root);
            root.Driver.Freeze();
            intro.Play();
            intro.Skip();
            Assert.IsTrue(root.Driver.Frozen);
        }
    }
}
