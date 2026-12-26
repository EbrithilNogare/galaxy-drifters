using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>A press takes a ship only where the ship is drawn (<see cref="TapShape"/>), at every heading, and a finger still gets a small one.</summary>
    public partial class CombatViewTests
    {
        const int Hauler = 5;   // Earth traffic of the start system

        /// <summary>The point at the pilots' <paramref name="height"/> that the camera sees behind (or in front of) <paramref name="at"/>: where a press on it lands.</summary>
        static Vec2 Press(float height, Vector3 at)
        {
            var eye = Object.FindAnyObjectByType<GameCamera>().Camera.transform.position;
            return SimSpace.ToSim(eye + (at - eye) * ((height - eye.y) / (at.y - eye.y)));
        }

        static List<Vector3> Drawn(GameObject model)
        {
            var points = new List<Vector3>();
            foreach (var part in ModelParts.Hull(model)) points.AddRange(part.sharedMesh.vertices.Select(v => part.transform.TransformPoint(v)));
            return points;
        }

        [Test]
        public void EveryShipsTapShapeHoldsItsWholeHullInSixCornersAndLittleElse()
        {
            var ships = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/_Game/Art/Models/Aliens", "Assets/_Game/Art/Models/Crew", "Assets/_Game/Art/Models/Hush" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("astation_") && !p.Contains("ringwork_")).ToArray();
            Assert.Greater(ships.Length, 20);
            var parts = AssetDatabase.LoadAssetAtPath<ModelSet>(CombatSetup.Asset).parts;
            foreach (var path in ships)
            {
                var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                try
                {
                    ModelParts.Fill(model, parts, false);
                    var shape = TapShape.Of(model);
                    Assert.NotNull(shape, path);
                    Assert.LessOrEqual(shape.Corners.Length, TapShape.Sides, path);
                    float left = float.MaxValue, right = float.MinValue, back = float.MaxValue, front = float.MinValue, low = float.MaxValue, high = float.MinValue;
                    foreach (var p in Drawn(model))
                    {
                        left = Mathf.Min(left, p.x); right = Mathf.Max(right, p.x); back = Mathf.Min(back, p.z); front = Mathf.Max(front, p.z); low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y);
                        Assert.IsTrue(shape.Meets(model.transform, new Ray(p + Vector3.up * 50f, Vector3.down), 0.001f, out _), $"{path}: {p} is drawn outside the shape");
                    }
                    Assert.That(shape.Low, Is.EqualTo(low).Within(.001f), path);
                    Assert.That(shape.High, Is.EqualTo(high).Within(.001f), path);
                    var area = 0f;
                    for (int i = 0; i < shape.Corners.Length; i++) { Vector2 a = shape.Corners[i], b = shape.Corners[(i + 1) % shape.Corners.Length]; area += (a.x * b.y - a.y * b.x) * .5f; }
                    Assert.Less(area, (right - left) * (front - back) * 1.02f, $"{path}: no looser than its box");
                }
                finally { Object.DestroyImmediate(model); }
            }
        }

        [Test]
        public void APressTakesAShipOnItsHullAtEveryHeadingAndNotBesideIt()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(Hauler) = Body.At(new Vec2(-14f, 6f));
            root.Driver.Step(1);
            root.Bodies.Draw();
            var ship = root.Bodies.Of(Hauler);
            var height = HeightTuning.Of(GameData.Load()).Npc;
            var shape = TapShape.Of(ship.gameObject);
            float side = shape.Corners.Max(c => Mathf.Abs(c.x));
            for (int turn = 0; turn < 360; turn += 30)
            {
                ship.rotation = Quaternion.Euler(0f, turn, 0f);
                var points = Drawn(ship.gameObject);
                for (int i = 0; i < points.Count; i += 37)
                    Assert.AreEqual(Hauler, view.Pick(Press(height, points[i])), $"turned {turn}: a press on the hull at {points[i]}");
                foreach (var x in new[] { -1f, 1f })
                    Assert.AreEqual(0, view.Pick(Press(height, ship.TransformPoint(new Vector3(x * (side + 1f), 0f, 0f)))), $"turned {turn}: a cell beside its flank is empty space");
            }
        }

        [Test]
        public void AFingerMayMissASmallShipByALittleAndAMouseMayNot()
        {
            var root = Game(out var view);
            var sim = root.Driver.Sim;
            sim.World.Bodies.Get(Hauler) = Body.At(new Vec2(-14f, 6f));
            root.Driver.Step(1);
            root.Bodies.Draw();
            var ship = root.Bodies.Of(Hauler);
            var height = HeightTuning.Of(GameData.Load()).Npc;
            ship.rotation = Quaternion.identity;
            var shape = TapShape.Of(ship.gameObject);
            var camera = Object.FindAnyObjectByType<GameCamera>().Camera;
            var slack = ClickPick.Finger(camera, ship.position, shape.Narrow);
            Assert.That(slack, Is.InRange(.3f, 2f), "the camera is as far out as it goes: the hauler is small");
            Assert.AreEqual(0f, ClickPick.Finger(camera, ship.position, 20f), "a big ship is wide enough as it is");
            float side = shape.Corners.Max(c => c.x);
            var near = Press(height, ship.TransformPoint(new Vector3(side + slack * .7f, 0f, 0f)));
            Assert.AreEqual(0, view.Pick(near), "a mouse is exact");
            Assert.AreEqual(Hauler, view.Pick(near, true), "a finger is not");
            Assert.AreEqual(0, view.Pick(Press(height, ship.TransformPoint(new Vector3(side + slack + 1f, 0f, 0f))), true), "but further out it is empty space for a finger too");
        }
    }
}
