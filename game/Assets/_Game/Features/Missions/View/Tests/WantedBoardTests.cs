using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>The Wanted board on the Contracts tab of the real game: only at a station of the race whose language the pilot reads, Take only from the bounty's level, a won one says so and has no key.</summary>
    public class WantedBoardTests
    {
        const float X = -310f, Y = 45f;   // Flint Station of the Krett (data/systems.json)

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static (string[] Words, bool Take) Board(string system, float x, float y, int xp, string language, string won = null)
        {
            var save = new SaveData { System = system, X = x, Y = y, Xp = xp };
            if (language != null) save.Lab.Done.Add(language);
            save.Missions.Done.AddRange(new[] { "night-shift", "past-mars", "copper" });
            if (won != null) save.Bounties.Won.Add(won);
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, save);
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            hud.Open(MissionsView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
            screen.Show(MissionsScreen.TabContracts);
            screen.OpenBounty("shardback");
            return (screen.GetComponentsInChildren<UiText>().Select(t => t.Text).ToArray(), screen.GetComponentsInChildren<Button>().Any(b => b.GetComponentsInChildren<UiText>().Any(t => t.Text == "TAKE")));
        }

        [Test]
        public void ItStandsAtTheRacesStationForWhoReadsTheLanguageAndNowhereElse()
        {
            var here = Board("kilns", X, Y, 300000, "krett");
            CollectionAssert.Contains(here.Words, "WANTED AT FLINT STATION");
            CollectionAssert.Contains(here.Words, "SHARDBACK");
            Assert.IsTrue(here.Take);
            CollectionAssert.DoesNotContain(Board("kilns", X, Y, 300000, null).Words, "SHARDBACK", "without the language");
            CollectionAssert.DoesNotContain(Board("sol", 89f, 6f, 300000, "krett").Words, "SHARDBACK", "at Earth Station");
        }

        [Test]
        public void BelowItsLevelAndOnceWonItHasNoKey()
        {
            var early = Board("kilns", X, Y, 0, "krett");
            CollectionAssert.Contains(early.Words, "FROM LEVEL 18");
            Assert.IsFalse(early.Take);
            var won = Board("kilns", X, Y, 300000, "krett", "shardback");
            CollectionAssert.Contains(won.Words, "WON");
            Assert.IsFalse(won.Take);
        }
    }
}
