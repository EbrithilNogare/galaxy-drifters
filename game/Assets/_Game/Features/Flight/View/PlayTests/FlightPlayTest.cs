using System.Collections;
using GD.App.View;
using GD.Core.Sim;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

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

        /// <summary>A real mouse press on a key of the GUI flies nowhere; the same press beside it does.</summary>
        [UnityTest]
        public IEnumerator APressOnTheGuiDoesNotFlyTheShip()
        {
            SceneManager.LoadScene("Boot");
            for (var frame = 0; frame < 10; frame++) yield return null;
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Driver.Freeze();
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;   // a test run's window never has the focus
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>("TestMouse");
            var canvas = new GameObject("TestKey", typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.GetComponent<Canvas>().sortingOrder = 1000;
                var key = new GameObject("Key", typeof(Image)).GetComponent<RectTransform>();
                key.SetParent(canvas.transform, false);
                var spot = new Vector2(Screen.width * .5f, Screen.height * .3f);
                key.position = spot;
                yield return null;

                var before = root.Driver.Sim.World.Bodies.Get(1).Pos;
                yield return Press(mouse, spot);
                root.Driver.Step(30);
                Assert.Less((root.Driver.Sim.World.Bodies.Get(1).Pos - before).Length, 1e-3f, "a press on the key flew the ship");

                key.gameObject.SetActive(false);
                yield return Press(mouse, spot);
                root.Driver.Step(30);
                Assert.Greater((root.Driver.Sim.World.Bodies.Get(1).Pos - before).Length, .1f, "the same press without the key flies it");
            }
            finally
            {
                Object.Destroy(canvas);
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        static IEnumerator Press(Mouse mouse, Vector2 at)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
            yield return null;
        }
    }
}
