using System;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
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
    /// <summary>The flight between two systems in pictures (out/unity/fly-*.png): out of Sol toward the Narrows for the first half, into the Narrows for the second, a moment each. With the environment variable
    /// <c>GD_FLYHALF</c> set, a small picture every half second too (flyhalf-00.png to -20.png): the old system going black, the black, the new one coming out of it.</summary>
    public static class JumpFlightShot
    {
        static readonly float[] Moments = { .3f, 1.2f, 1.9f, 2.4f, 3f, 4.5f, 5.5f, 7f, 7.6f, 8.1f, 8.8f, 9.8f };

        [SnapshotShot(226)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            var halves = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GD_FLYHALF"));
            Fly("sol", false, halves);
            Fly("narrows", true, halves);
        }

        static void Fly(string id, bool into, bool halves)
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
                Series(Moments.Where(t => t > path.Half == into).ToArray(), "fly-", 1920, t => Array.IndexOf(Moments, t));
                if (halves) Series(Enumerable.Range(into ? 10 : 0, into ? 11 : 10).Select(i => i * .5f).ToArray(), "flyhalf-", 640, t => Mathf.RoundToInt(t * 2f));

                void Series(float[] moments, string name, int width, Func<float, int> number)
                {
                    JumpFlight flight = null;
                    foreach (var t in moments)
                    {
                        if (!flight) flight = jump.Begin(degrees * Mathf.Deg2Rad, into ? t : 0f);
                        root.Bodies.Draw();
                        flight.Fly(t - flight.Time);
                        // what a frame of play would do after it
                        foreach (var sky in Object.FindObjectsByType<SolView>(FindObjectsSortMode.None)) sky.Draw();
                        foreach (var dust in Object.FindObjectsByType<Dust>(FindObjectsSortMode.None)) if (dust.enabled) dust.Draw();
                        foreach (var fire in Object.FindObjectsByType<Exhaust>(FindObjectsSortMode.None)) fire.Refresh();
                        Snapshot.Render(cam, width, width * 9 / 16, name + number(t).ToString("00"));
                    }
                    flight.Stop();
                    Snapshot.DrawAll(root);
                }
            });
        }
    }
}
