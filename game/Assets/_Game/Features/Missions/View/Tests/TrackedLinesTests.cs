using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>The tracked order under the HUD's status block: its name, then one short line per goal with the count first, and nothing about how or where.</summary>
    public class TrackedLinesTests
    {
        GameRoot root;
        HudView hud;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        ref Orders Mine() => ref root.Driver.Sim.World.Find<Orders>().Get(1);

        List<string> Lines() => Enumerable.Range(0, hud.Slots.LineCount).Select(i => hud.Slots.ReadLine(i, root.Driver.Sim, 1) ?? "").Where(t => t.Length > 0 && !t.StartsWith("Salvage", System.StringComparison.Ordinal)).ToList();

        void Track(string mission, int progress)
        {
            ref var o = ref Mine();
            o.MainDone.Clear();
            foreach (var id in GameData.Load().Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != mission)) o.MainDone.Add(id);
            o.Track = MissionsFeature.Main; o.Progress = progress; o.Step = 0;
        }

        [Test]
        public void ACollectOrderIsItsNameAndItsCount()
        {
            Track("copper", 125);
            CollectionAssert.AreEqual(new[] { "Copper from the Narrows", "125/200 Copper" }, Lines());
            Track("copper", 0);
            root.Driver.Sim.World.Find<Hold>().Get(1).Items.Add("copper", 200);
            CollectionAssert.AreEqual(new[] { "Copper from the Narrows", "200/200 Copper", "0/200 to Earth Station" }, Lines(), "all of it aboard: where it goes");
        }

        [Test]
        public void EveryMissionFitsUnderTheStatusBlock()
        {
            var missions = GameData.Load().Get(MainMission.Topic());
            foreach (var m in missions)
            {
                Track(m.Id, 0);
                Mine().Step = m.Steps.Length;   // past the teaching chain
                var lines = Lines();
                Assert.AreEqual(m.Name, lines[0]);
                Assert.That(lines.Count, Is.InRange(2, 3), m.Id);
                foreach (var line in lines) Assert.LessOrEqual(line.Length, 34, m.Id + ": \"" + line + "\" is too long for a glance");
            }
        }
    }
}
