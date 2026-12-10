using System.Collections;
using GD.App.View;
using GD.Core.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GD.Features.Flight.View.PlayTests
{
    /// <summary>Flight in the running game: a tap flies the player's ship there and the camera follows it.</summary>
    public class FlightPlayTest
    {
        [UnityTest]
        public IEnumerator ATapFliesTheShipAndTheCameraFollows()
        {
            SceneManager.LoadScene("Boot");
            for (var frame = 0; frame < 10; frame++) yield return null;
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.NotNull(root, "Boot has no GameRoot");
            var sim = root.Driver.Sim;
            root.Driver.Freeze();
            sim.Send(new Command(Commands.MoveTo, 1, new Vec2(5, 5)));
            root.Driver.Step(60);
            yield return null;
            var ship = root.Bodies.Of(1);
            Assert.Greater(ship.position.x, 1f, "the ship flew toward the tap");
            Assert.AreEqual(ship.position.x, Camera.main.transform.position.x, 1e-3f, "the camera follows the ship");
            var vel = sim.World.Bodies.Get(1).Vel;
            Assert.Less(Quaternion.Angle(FlightView.Facing(Mathf.Atan2(vel.Y, vel.X)), ship.rotation), 15f, "the nose points about where it flies");
        }
    }
}
