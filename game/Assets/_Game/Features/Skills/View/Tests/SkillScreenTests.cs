using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Skills.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Skills.View.Tests
{
    /// <summary>The skill honeycomb on the real game: every cell is there and pressable, Learn spends a point, a shut cell says why, the dot tells of a free point, nothing leaves the screen.</summary>
    public class SkillScreenTests
    {
        GameRoot root;
        HudView hud;
        SkillPlan plan;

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
            plan = new SkillPlan(GameData.Load());
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Earn(int xp) { root.Driver.Sim.Send(new Command("levels.grant", 1, new Vec2(xp, 0))); root.Driver.Step(2); }

        SkillScreen Screen() { hud.Open(SkillsView.Screen); return Object.FindAnyObjectByType<SkillScreen>(); }

        [Test]
        public void LearnSpendsAPointAndAShutCellSaysWhy()
        {
            Assert.IsFalse(SkillsView.CanSpend(plan, root.Driver.Sim, 1), "level 1 has no point");
            Earn(2000);
            Assert.IsTrue(SkillsView.CanSpend(plan, root.Driver.Sim, 1));
            var screen = Screen();
            Assert.AreEqual(plan.Skills.Count + 1, screen.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i => i.name.StartsWith("Skill ", System.StringComparison.Ordinal)));
            screen.Pose(0f, "mining-4");
            Assert.IsFalse(screen.Key.Interactable);
            screen.Pose(0f, "mining-1");
            Assert.IsTrue(screen.Key.Interactable, string.Join(" | ", screen.Words));
            screen.Key.Button.onClick.Invoke();
            root.Driver.Step(1);
            screen.Refresh();
            Assert.IsTrue(SkillsFeature.Of(root.Driver.Sim.World, 1).Value.Has(plan.IndexOf("mining-1")));
            CollectionAssert.Contains(screen.Words, "Learned");
            Assert.IsNull(screen.Key);
        }

        [Test]
        public void TheSignTakesAllPointsBackAtASecondPress()
        {
            Earn(2000);
            var sim = root.Driver.Sim;
            sim.Send(new Command(SkillsFeature.LearnOf("mining-1"), 1));
            root.Driver.Step(1);
            var docks = sim.World.Docks;
            var dock = Enumerable.Range(1, sim.World.NextId - 1).First(i => docks.Has(i) && sim.World.Bodies.Has(i));
            sim.World.Bodies.Set(1, Body.At(sim.World.Bodies.Get(dock).Pos));
            var screen = Screen();
            sim.World.Find<Antimatter>().Set(1, new Antimatter());
            for (var round = 0; round < 2; round++)
            {
                screen.Pose(0f, "Sign");
                screen.Key.Button.onClick.Invoke();
                StringAssert.AreEqualIgnoringCase("Yes, " + plan.Tuning.ResetCost + UiWords.AM, screen.Key.Label);
                Assert.AreEqual(1, SkillsFeature.Of(sim.World, 1).Value.Count, "nothing yet");
                screen.Key.Button.onClick.Invoke();
                root.Driver.Step(1);
                screen.Refresh();
                if (round == 0) { CollectionAssert.Contains(screen.Words, "Not enough Antimatter."); Antimatter.Give(sim.World, 1, 60); }
            }
            Assert.AreEqual((0, 10), (SkillsFeature.Of(sim.World, 1).Value.Count, sim.World.Find<Antimatter>().Get(1).Amount));
        }

        [Test]
        public void EverySkillHasAPicture()
        {
            var data = GameData.Load();
            foreach (var s in data.Get(SkillStat.Topic())) CollectionAssert.Contains(Icons.Ids, s.Icon, s.Id);
            foreach (var s in plan.Skills.Where(s => s.IsBig)) CollectionAssert.Contains(Icons.Ids, s.Icon, s.Id);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(667, 375, true)]
        public void NothingLeavesTheScreenOrRunsIntoTheKey(int w, int h, bool big)
        {
            Earn(2000);
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, w, h, big);
            var screen = Screen();
            foreach (var id in new[] { "Sign", "mining-1", "mining-4", "free-jumps", "long-shift", "plain-speech" })
            {
                screen.Pose(0f, id);
                var size = ((RectTransform)screen.transform).sizeDelta;
                foreach (var cell in screen.GetComponentsInChildren<UnityEngine.UI.Image>().Where(i => i.name.StartsWith("Skill ", System.StringComparison.Ordinal)))
                {
                    var r = cell.rectTransform; var at = r.anchoredPosition;
                    Assert.IsTrue(at.x >= -1 && -at.y >= -1 && at.x + r.sizeDelta.x <= size.x && -at.y + r.sizeDelta.y <= size.y + 1, cell.name + " " + at + " in " + size);
                }
                if (screen.Key == null) continue;
                var key = (RectTransform)screen.Key.transform;
                var words = screen.GetComponentInChildren<UnityEngine.UI.ScrollRect>().viewport;
                Assert.LessOrEqual(-words.anchoredPosition.y + words.sizeDelta.y, -key.anchoredPosition.y, id + ": the words reach the key");
                // a text's place is the foot of its letters
                foreach (var t in words.GetComponentsInChildren<UiText>().Where(t => t.Color.Equals((Color32)Palette.Bad)))
                    Assert.LessOrEqual(-((RectTransform)t.transform).anchoredPosition.y, words.sizeDelta.y, id + ": \"" + t.Text + "\" is cut off");
            }
        }
    }
}
