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
            o.SideDone.Clear();
            var missions = GameData.Load().Get(MainMission.Topic());
            var side = missions.Any(m => m.Id == mission && m.Side);
            foreach (var m in missions.TakeWhile(m => m.Id != mission)) (m.Side ? o.SideDone : o.MainDone).Add(m.Id);   // the side ones stand after the main ones
            o.Track = side ? MissionsFeature.SideKey(mission) : MissionsFeature.Main; o.Progress = progress; o.Step = 0;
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
        public void AHuntContractCountsItsKillsThenSaysToReport()
        {
            ref var o = ref Mine();
            o.Active.Clear();
            o.Active.Add(new Job { Foe = "krett_scout", FoeSystem = "trikk", N = 5, Done = 3 });
            o.Track = MissionsFeature.Contract(0); o.Step = 1000;
            CollectionAssert.AreEqual(new[] { "Contract", "3/5 Krett scouts in Trikk" }, Lines());
            Mine().Active[0] = new Job { Foe = "mili", FoeSystem = "breakers", N = 8, Done = 0 };
            CollectionAssert.AreEqual(new[] { "Contract", "0/8 Wakeful raiders", "in The Breakers" }, Lines(), "too long for one glance");
            Mine().Active[0] = new Job { Foe = "krett_scout", FoeSystem = "trikk", N = 5, Done = 5 };
            CollectionAssert.AreEqual(new[] { "Contract", "Report to Earth Station" }, Lines());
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
