using System.Linq;
using GD.Core.View;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GD.Features.Flight.View.Tests
{
    /// <summary>Flight's View on the real models: every ship's nose points where the Sim's heading says.</summary>
    public class FlightViewTests
    {
        const string Ships = "Assets/_Game/Art/Models/Ships", Parts = "Assets/_Game/Art/Models/parts.glb";

        static Vector3 Middle(GameObject body, string kind)
        {
            var anchors = body.GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, kind)).ToArray();
            Assert.IsNotEmpty(anchors, $"{body.name} has no {kind} anchor");
            return anchors.Aggregate(Vector3.zero, (sum, t) => sum + t.position) / anchors.Length;
        }

        [TestCase(Mathf.PI / 2, 0f, 1f)]   // north
        [TestCase(0f, 1f, 0f)]             // east
        [TestCase(-Mathf.PI / 2, 0f, -1f)] // south
        public void EveryShipsNosePointsAtTheHeading(float heading, float x, float z)
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Parts);
            var ships = AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { Ships }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.IsNotEmpty(ships);
            foreach (var path in ships)
            {
                var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    ModelParts.Fill(body, parts);
                    body.transform.SetPositionAndRotation(Vector3.zero, FlightView.Facing(heading));
                    var nose = Middle(body, "laser_") - Middle(body, "engine_"); // guns sit forward, engines at the stern
                    nose.y = 0;
                    Assert.Less(Vector3.Angle(nose, new Vector3(x, 0, z)), 1f, $"{path}: nose {nose}");
                }
                finally { Object.DestroyImmediate(body); }
            }
        }

        [Test]
        public void EveryShipsFireBurnsBehindItsSternAndGrowsWithThrust()
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Parts);
            var ships = AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { Ships }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            foreach (var path in ships)
            {
                var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    ModelParts.Fill(body, parts);
                    ModelParts.Mount(body, parts, "engine_", "part:thruster");
                    var fire = Exhaust.Fit(body);
                    body.transform.SetPositionAndRotation(Vector3.zero, FlightView.Facing(Mathf.PI / 2)); // heading north: the stern is south
                    Assert.Greater(fire.FlameCount, 0, $"{path}: no engine anchor");
                    fire.Thrust = 0.5f; fire.Refresh();
                    var half = Enumerable.Range(0, fire.FlameCount).Select(fire.TipOf).Select(t => t.z).ToArray();
                    fire.Thrust = 1f; fire.Refresh();
                    var anchors = body.GetComponentsInChildren<Transform>(true).Where(t => ModelParts.IsAnchor(t.name, "engine_")).ToArray();
                    for (var i = 0; i < fire.FlameCount; i++)
                    {
                        var tip = fire.TipOf(i);
                        Assert.Less(tip.z, anchors[i].position.z - Exhaust.Behind + 0.05f, $"{path}: flame {i} points the wrong way: it must end south of the nozzle");
                        Assert.Less(tip.z, half[i], $"{path}: flame {i} does not grow with thrust");
                    }
                }
                finally { Object.DestroyImmediate(body); }
            }
        }
    }
}
