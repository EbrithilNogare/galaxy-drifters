using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Missions.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>"Lights off" on the screen: the first mark says what to do, the way to the next one is drawn, and who is seen is told to start again.</summary>
    public class LightsLineTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        static FieldInfo Carried => typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static);

        [TearDown]
        public void Clean() { Carried.SetValue(null, null); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

        [Test]
        public void TheFirstMarkPutsTheLightsOffAndBeingSeenSaysGoBack()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var all = GameData.Load().Get(MainMission.Topic());
            var trail = all.Single(m => m.Id == "lights-off");
            var save = new SaveData { System = "lohun", X = trail.Goal.At.X, Y = trail.Goal.At.Y - 60f, Level = 40, Xp = 220000 };
            save.Missions = new MissionsSave { Track = MissionsFeature.Main, Done = all.Select(m => m.Id).TakeWhile(id => id != trail.Id).ToList() };
            Carried.SetValue(null, save);
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var line = Object.FindAnyObjectByType<LightsLine>();
            var signs = Object.FindAnyObjectByType<TrailView>();
            line.Draw(); signs.Draw();
            Assert.IsNull(line.Text);
            Assert.AreEqual((1, 0), (signs.Signs, signs.Lines), "only the first mark");

            root.Driver.Sim.World.Bodies.Set(1, Body.At(trail.Goal.At));
            root.Driver.Step(2);
            line.Draw(); signs.Draw();
            Assert.AreEqual((LightsLine.Off, true), (line.Text, line.Dark));
            Assert.AreEqual((2, 1), (signs.Signs, signs.Lines), "the next mark and the way to it");

            root.Driver.Sim.World.Ships.Get(1).CombatUntil = root.Driver.Sim.Tick + 100;
            root.Driver.Step(2);
            line.Draw(); signs.Draw();
            Assert.AreEqual((LightsLine.Seen, false), (line.Text, line.Dark));
            Assert.AreEqual((1, 0), (signs.Signs, signs.Lines));
        }
    }
}
