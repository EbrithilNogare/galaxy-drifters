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
    /// <summary>The Umbra's places on the screen: the voice sends out waves; the harbour says to fly slowly, that it is quiet enough, or that the ship was too loud.</summary>
    public class SoundPlaceTests
    {
        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        static FieldInfo Carried => typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static);

        [TearDown]
        public void Clean() { Carried.SetValue(null, null); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

        static GameRoot Game(string mission, float away)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var all = GameData.Load().Get(MainMission.Topic());
            var goal = all.Single(m => m.Id == mission).Goal.At;
            var save = new SaveData { System = "uloh", X = goal.X + away, Y = goal.Y, Level = 40, Xp = 220000 };
            save.Missions = new MissionsSave { Track = MissionsFeature.Main, Done = all.Select(m => m.Id).TakeWhile(id => id != mission).ToList() };
            var kit = StartKit.Of(GameData.Load());   // with an engine: a ship that cannot fly is never loud
            save.Flying = kit.Ship; save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new GD.Core.Sim.ShipSetup { Ship = kit.Ship, Fitting = new System.Collections.Generic.List<Placed>(kit.Fitting) });
            Carried.SetValue(null, save);
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            return root;
        }

        [Test]
        public void TheVoiceSendsOutWaves()
        {
            var root = Game("voice-dark", 60f);
            Assert.AreEqual(MissionsFeature.Main, root.Driver.Sim.World.Find<Orders>().Get(1).Track, "drawn without being tracked");
            var place = Object.FindAnyObjectByType<SoundPlace>();
            place.Draw();
            Assert.AreEqual((true, (string)null), (place.Of("voice-dark").Shown, place.Text));
        }

        [Test]
        public void TheHarbourSaysHowToComeIn()
        {
            var root = Game("their-harbour", 150f);
            Assert.AreEqual(MissionsFeature.Main, root.Driver.Sim.World.Find<Orders>().Get(1).Track, "heard without being tracked");
            var goal = GameData.Load().Get(MainMission.Topic()).Single(m => m.Id == "their-harbour").Goal.At;
            var place = Object.FindAnyObjectByType<SoundPlace>();
            string Say(float away, float speed, int ticks = 1)
            {
                for (var i = 0; i < ticks; i++)
                {
                    root.Driver.Sim.World.Bodies.Set(1, new Body { Pos = goal + new Vec2(away, 0f), Vel = new Vec2(0f, speed) });
                    root.Driver.Step(1);
                }
                place.Draw();
                return place.Text;
            }
            Assert.IsNull(Say(250f, 0f), "far away");
            Assert.AreEqual(SoundPlace.Slow, Say(150f, 100f), "before the circle, too fast");
            Assert.AreEqual(SoundPlace.Hush, Say(120f, 0f));
            Assert.AreEqual(SoundPlace.Loud, Say(120f, 100f, MissionsSystem.Grace + 2));
            Assert.AreEqual(SoundPlace.Loud, Say(120f, 0f), "slow now is too late");
            Assert.AreEqual(SoundPlace.Hush, Say(140f, 0f, 2), "outside again: another try");
        }
    }
}
