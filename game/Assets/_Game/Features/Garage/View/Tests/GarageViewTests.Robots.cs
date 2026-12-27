using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Garage.Editor;
using GD.Features.Garage.Sim;
using GD.Features.Hud.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The dock's robots at rest: two arms behind the ship and two drones that hover.</summary>
    public partial class GarageViewTests
    {
        [Test]
        public void TwoArmsStandBehindTheShipAndTheDronesBreatheOutOfStep()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var screen = Open(hud, "nano");
            var room = Room();
            Assert.IsNotNull(Node(room, "Robot arm 1"), "two arms behind the ship");
            Assert.IsNull(Node(room, "robot_arm_2"), "and none between it and the player (user, 2026-12-27)");
            var drones = new[] { Node(room, "Robot drone 0"), Node(room, "Robot drone 1") };
            var from = drones.Select(d => d.position.y).ToArray();
            float most = 0f; var apart = false;
            for (var i = 0; i < 60; i++)
            {
                screen.Breathe(.1f);
                var moved = drones.Select((d, n) => (d.position.y - from[n]) / room.lossyScale.x).ToArray();
                most = Mathf.Max(most, Mathf.Abs(moved[0]), Mathf.Abs(moved[1])); apart |= moved[0] * moved[1] < 0f;
            }
            Assert.That(most, Is.InRange(.08f, .14f), "they rise and fall a little");
            Assert.IsTrue(apart, "not in step");
        }
    }
}
