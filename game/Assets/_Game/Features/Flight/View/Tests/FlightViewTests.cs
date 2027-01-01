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

        [TestCase(1f, 100f, 1f)]     // far from the point: flat out
        [TestCase(0.7f, 100f, 0.7f)] // a hot system: the engines run slower
        [TestCase(0.7f, 2f, 0.4f)]   // near the point: the approach speed, heat or not
        public void TheFireFollowsTheTopSpeedThePlaceAllows(float factor, float distance, float fire) =>
            Assert.That(FlightView.Fire(10f, factor, distance, 2f), Is.EqualTo(fire).Within(1e-4f));

        /// <summary>A ship that turns left dips its left side, keeps its nose on its heading, and stands upright again when it flies straight.</summary>
        [Test]
        public void AShipLeansIntoItsTurnAndComesUprightAgain()
        {
            var ship = new GameObject("Ship").transform;
            try
            {
                float heading = Mathf.PI / 2f, tick = 0f;
                const float turn = Lean.HardTick;
                for (var i = 0; i < 30; i++, tick++) { Lean.Turn(ship, heading, heading + turn, 1f, tick); heading += turn; }
                Assert.That(ship.GetComponent<Lean>().Roll, Is.EqualTo(Lean.Most).Within(.01f));
                var flat = SimSpace.Facing(heading);
                Assert.Less(Vector3.Angle(flat * Vector3.forward, ship.forward), .5f, "the nose stays on the heading");
                var left = new Vector3(-Mathf.Sin(heading), 0f, Mathf.Cos(heading));   // a quarter turn left of the way it flies
                Assert.Less((ship.rotation * (Quaternion.Inverse(flat) * left)).y, -.9f * Mathf.Sin(Lean.Most * Mathf.Deg2Rad), "its left side is down");
                for (var i = 0; i < 30; i++, tick++) Lean.Turn(ship, heading, heading, 1f, tick);
                Assert.That(Quaternion.Angle(ship.rotation, flat), Is.LessThan(.1f));
            }
            finally { Object.DestroyImmediate(ship.gameObject); }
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
                        var at = anchors[i].position;
                        Assert.Less(tip.z, at.z - Exhaust.Behind - 0.8f * Exhaust.Shorten, $"{path}: flame {i} must run south of the nozzle, straight back, a third of its old 0.8 cells at least");
                        Assert.That(Mathf.Abs(tip.x - at.x), Is.LessThan(0.05f), $"{path}: flame {i} leans sideways");
                        Assert.That(Mathf.Abs(tip.y - at.y), Is.LessThan(0.05f), $"{path}: flame {i} leaves the ship's plane");
                        Assert.Less(tip.z, half[i], $"{path}: flame {i} does not grow with thrust");
                    }
                }
                finally { Object.DestroyImmediate(body); }
            }
        }
    }
}
