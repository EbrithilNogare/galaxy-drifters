using System.Linq;
using GD.App.View;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Tests
{
    public class BootTests
    {
        [Test]
        public void BootIsTheOnlySceneInTheBuild() =>
            Assert.AreEqual(new[] { ProjectSetup.BootScene }, EditorBuildSettings.scenes.Select(s => s.path).ToArray());

        [Test]
        public void TheShipGetsEveryPart()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.NotNull(root.Ship, "GameRoot has no ship");
            var body = Object.Instantiate(root.Ship);
            try
            {
                var nodes = body.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("part:") && t.name.Contains("#"));
                Assert.Greater(nodes, 0, "the ship places no parts");
                Assert.AreEqual(nodes, GameRoot.FillParts(body, root.Parts), "some parts are missing in parts.glb");
            }
            finally { Object.DestroyImmediate(body); }
        }
    }
}
