using System;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Jump.Sim;
using GD.Features.Jump.View;
using GD.Features.Sol.View;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GD.Features.Jump.Editor
{
    /// <summary>The flight between two systems in pictures (out/unity/fly-*.png): out of Sol toward the Narrows for the first half, into the Narrows for the second, a moment each.</summary>
    public static class JumpFlightShot
    {
        static readonly float[] Moments = { .3f, 1.2f, 1.9f, 2.4f, 3f, 4.5f, 5.5f, 7f, 7.6f, 8.1f, 8.8f, 9.8f };

        [SnapshotShot(226)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Fly("sol", false);
            Fly("narrows", true);
        }

        static void Fly(string id, bool into)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = id });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var data = GameData.Load();
            var path = JumpTuning.Of(data).Path;
            var place = root.Driver.Sim.World.Find<Place>().Get(1);
            var jump = Object.FindAnyObjectByType<JumpView>();
            const float degrees = 25f;
            root.Driver.Sim.World.Bodies.Set(1, Body.At(place.Middle + JumpFeature.Direction(into ? degrees + 180.0 : degrees) * (.9f * place.Radius)));
            root.Driver.Step(1);
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                JumpFlight flight = null;
                foreach (var t in Moments)
                {
                    if (t > path.Half != into) continue;
                    if (!flight) flight = jump.Begin(degrees * Mathf.Deg2Rad, into ? t : 0f);
                    root.Bodies.Draw();
                    flight.Fly(t - flight.Time);
                    foreach (var sky in Object.FindObjectsByType<SolView>(FindObjectsSortMode.None)) sky.Draw();
                    Snapshot.Render(cam, 1920, 1080, "fly-" + Array.IndexOf(Moments, t).ToString("00"));
                }
                flight.Stop();
            });
        }
    }
}
