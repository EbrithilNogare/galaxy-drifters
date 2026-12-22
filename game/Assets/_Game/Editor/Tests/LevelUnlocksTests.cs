using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Features.Levels.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    /// <summary>The level window's lane names what other features open: the Trade's module marks, and Earth's secret technology only as "???".</summary>
    public class LevelUnlocksTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void TheLaneNamesWhatTheFeaturesOpenAndKeepsTheSecret()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var window = Object.FindAnyObjectByType<LevelWindow>();
            window.Show(true);
            var all = string.Join("|", window.Lane.Scroll.Content.GetComponentsInChildren<UiText>(true).Select(t => t.Text));
            foreach (var mark in GameData.Load().Get(Mark.Topic())) Assert.That(all, Does.Contain(UiFont.Normalize(mark.Name + " modules")));
            Assert.That(all, Does.Contain("???"), "the secret technology is not told before its mission");
            Assert.That(all, Does.Not.Contain(UiFont.Normalize("Black-hole crossing")));
        }
    }
}
