using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.CloudSave.Sim;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.CloudSave.View.Tests
{
    /// <summary>The Admin section on the real game, with no network: only a signed-in admin has it, every page stays inside the panel's width, a phone's keys are a finger high, and a change that costs the player something is asked first.</summary>
    public class AdminScreenTests
    {
        const string FakeToken = "s1.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ";   // the server's shape; not a real token

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            SessionStore.SignOut();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static HudView Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
            return hud;
        }

        static void SignIn(string role) => SessionStore.SignIn(FakeToken, 7, "Pilot", System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 86_400_000L, role);

        static bool HasSection => SettingsSections.All.Any(s => s.Id == AdminMenu.Section);

        static AdminList Players() => new AdminList(new[]
        {
            new AdminPlayer(1, new string('W', 32), "player", 1800000000000, 1800000000000, 1800000000000),
            new AdminPlayer(2, "Anna", "admin", 1800000000000, 0, 0),
        }, 2, 3, 41);

        [Test]
        public void OnlyASignedInAdminHasTheSectionAndSigningOutForgetsTheList()
        {
            Game();
            Assert.IsFalse(HasSection, "signed out");
            SignIn("player");
            Assert.IsFalse(HasSection, "a player");
            SignIn("helper");
            Assert.IsFalse(HasSection, "a role this game does not know");
            SignIn("admin");
            Assert.IsTrue(HasSection);
            var menu = AdminMenu.Stage(Players());
            SessionStore.SignOut();
            Assert.IsFalse(HasSection);
            Assert.IsNull(menu.List);
            Assert.IsNull(menu.Player);
            Assert.AreEqual(AdminPage.List, menu.Page);
        }

        static AdminScreen Open(HudView hud)
        {
            ScreenRemote.Open("Settings", -1f, AdminMenu.Section);
            hud.Draw();
            var screen = hud.FrameRoot.GetComponentInChildren<AdminScreen>();
            Assert.IsNotNull(screen);
            return screen;
        }

        [Test]
        public void DisablingAsksFirst()
        {
            var hud = Game();
            SignIn("admin");
            var menu = AdminMenu.Stage(Players(), 1);
            var screen = Open(hud);
            screen.GetComponentsInChildren<Button>().First(b => b.name == "Button Disable").onClick.Invoke();
            screen.Refresh();
            Assert.AreEqual(AdminPage.Confirm, menu.Page);
            Assert.IsFalse(menu.Busy, "nothing is sent before the answer");
            StringAssert.Contains("DISABLE ANNA?", string.Join(" ", screen.GetComponentsInChildren<UiText>().Select(t => t.Text)));
            screen.GetComponentsInChildren<Button>().First(b => b.name == "Button Back").onClick.Invoke();
            Assert.AreEqual(AdminPage.Player, menu.Page);
            ScreenRemote.Open("Settings", -1f, "Graphics");   // the section is kept for the run
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(844, 390, true)]
        public void EveryPageStaysInsideItsWidthAndAPhoneGetsFingerKeysAndSize2(int width, int height, bool big)
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, big);
            SignIn("admin");
            foreach (var page in new[] { AdminPage.List, AdminPage.Player, AdminPage.Password, AdminPage.Confirm })
            {
                var menu = AdminMenu.Stage(Players());
                if (page == AdminPage.Confirm) menu.Disable(); else menu.Show(page, AccountWire.NoAnswer);
                var screen = Open(hud);
                var content = (RectTransform)screen.transform;
                var last = (RectTransform)hud.FrameRoot.GetComponentsInChildren<UiButton>().First(b => b.name == "Button Credits").transform;
                Assert.LessOrEqual(last.anchoredPosition.x + last.sizeDelta.x, ((RectTransform)last.parent).sizeDelta.x, $"{width}x{height}: the row of tabs with Admin in it ends inside the page");
                foreach (var part in screen.GetComponentsInChildren<RectTransform>().Where(r => r.parent == content))
                {
                    var corners = new Vector3[4];
                    part.GetWorldCorners(corners);
                    foreach (var c in corners)
                    {
                        var x = content.InverseTransformPoint(c).x;
                        Assert.That(x >= content.rect.xMin - 4 && x <= content.rect.xMax + 4, Is.True, $"{page} {width}x{height}: {part.name} leaves the page at {x}");
                    }
                }
                if (!big) continue;
                foreach (var b in screen.GetComponentsInChildren<Button>()) Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, hud.Slots.TapMin, $"{page}: {b.name} is a finger high");
                foreach (var t in screen.GetComponentsInChildren<UiText>().Where(t => t.Text.Length > 0)) Assert.GreaterOrEqual(t.Size, 2, $"{page}: \"{t.Text}\" is size 2 or more");
            }
            ScreenRemote.Open("Settings", -1f, "Graphics");
        }
    }
}
