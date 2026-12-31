using System.Linq;
using GD.App.View;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.CloudSave.View.Tests
{
    /// <summary>The Account screen on the real game, with no network (the Editor has no device save, so the sign-in lives in memory only): the HUD's Account button opens it, every page fits its panel
    /// on a desktop and on three phones (the lowest 1800 x 810), a phone's buttons are a finger high and its text is size 2 or more, a local check speaks under the fields, and a password field shows stars.</summary>
    public class AccountScreenTests
    {
        const float Slack = 4;   // a text line's rect starts 1.5 x its size above the line (UiText)
        const string FakeToken = "s1.abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ";   // the server's shape; not a real token

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean()
        {
            TabLock.Read = TabLock.Browser;
            AccountClient.Quitting = false;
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

        static AccountScreen Open(HudView hud, string page)
        {
            hud.Open("Account");
            var screen = hud.FrameRoot.GetComponentInChildren<AccountScreen>();
            Assert.IsNotNull(screen, "the Account button opens CloudSave's screen, not the HUD's 'not built yet'");
            screen.Pose(0f, page);
            return screen;
        }

        static void SignInHere() => SessionStore.SignIn(FakeToken, 7, "Twenty_chars_pilot77", System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 86_400_000L);

        /// <summary>A quit while a sign-out waits for its last upload runs the rest of it from the closing scene (CloudSaveView.OnDestroy): the device forgets the sign-in, and no object is made for a request.</summary>
        [Test]
        public void ASignOutWhileTheGameQuitsForgetsTheSignInAndSendsNothing()
        {
            AccountClient.Quitting = true;
            SignInHere();
            new Account().SignOutEverywhere();
            Assert.IsNotNull(SessionStore.Token, "the server was not asked, so the sign-in stays");
            new Account().SignOut();
            Assert.IsNull(SessionStore.Token, "signed out on this device");
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<AccountClient>(), "no object was made for a request");
        }

        [Test]
        public void SignedOutTheScreenSaysTheGameIsSavedOnThisDevice()
        {
            var screen = Open(Game(), "Home");
            Assert.AreEqual(AccountPage.Home, screen.Page);
            var texts = screen.GetComponentsInChildren<UiText>().Select(t => t.Text).ToList();
            CollectionAssert.Contains(texts, "SAVED ON THIS DEVICE");
            Assert.AreEqual(screen.GetComponentsInChildren<UiText>().Max(t => t.Size), screen.GetComponentsInChildren<UiText>().First(t => t.Text == "SAVED ON THIS DEVICE").Size, "the one answer is the largest thing");
            var buttons = screen.GetComponentsInChildren<Button>().Select(b => b.name).ToList();
            CollectionAssert.IsSupersetOf(buttons, new[] { "Button Sign in", "Button New account" });
        }

        [Test]
        public void ThePilotsCardShowsTheLevelAndEveryNumberTheFeaturesPutThere()
        {
            var hud = Game();
            foreach (var signedIn in new[] { false, true })
            {
                if (signedIn) SignInHere();
                var texts = Open(hud, "Home").GetComponentsInChildren<UiText>().Select(t => t.Text).ToList();
                CollectionAssert.IsSupersetOf(texts, new[] { "LEVEL 1", "RED DWARF", "SHIPS", "PLAYED", "FLOWN", "MISSIONS", "DESTROYED", "ROCKS", "JUMPS", "LODE MADE", "FLYING", "WORK", "FLEET" });
                CollectionAssert.IsSupersetOf(texts, new[] { "0 MIN", "0.0 KM" }, "a new game starts at nothing");
            }
        }

        [Test]
        public void SignedInTheNicknameIsTheLargestThing()
        {
            SignInHere();
            var screen = Open(Game(), "Home");
            Assert.AreEqual(screen.GetComponentsInChildren<UiText>().Max(t => t.Size), screen.GetComponentsInChildren<UiText>().First(t => t.Text == "TWENTY_CHARS_PILOT77").Size);
            var buttons = screen.GetComponentsInChildren<Button>().Select(b => b.name).ToList();
            CollectionAssert.IsSupersetOf(buttons, new[] { "Button Sign out", "Button Sign out everywhere", "Button Change password", "Button Delete account" });
        }

        /// <summary>Settings leaves the page less room than a screen of its own: on the lowest phone the row of keys is still whole without scrolling.</summary>
        [Test]
        public void OnTheLowestPhoneTheHomePageInSettingsShowsItsKeysWhole()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1800, 810, true);
            foreach (var signedIn in new[] { false, true })
            {
                if (signedIn) SignInHere(); else SessionStore.SignOut();
                ScreenRemote.Open("Settings", -1f, "Account");
                var screen = hud.FrameRoot.GetComponentInChildren<AccountScreen>();
                screen.Pose(0f, "Home");
                hud.Draw();
                var card = new Vector3[4]; var key = new Vector3[4];
                ((RectTransform)hud.FrameRoot.Art.Find("Notch")).GetWorldCorners(card);
                foreach (var b in screen.GetComponentsInChildren<Button>())
                {
                    ((RectTransform)b.transform).GetWorldCorners(key);
                    Assert.Greater(key[0].y, card[0].y, b.name + " is inside the panel");
                }
            }
            SessionStore.SignOut();
            ScreenRemote.Open("Settings", -1f, "Graphics");
            hud.Close();
        }

        [Test]
        public void ASecondTabSaysInTheCloudCopysLineThatItMakesNone()
        {
            var hud = Game();
            TabLock.Read = () => TabState.Theirs;
            foreach (var signedIn in new[] { false, true })
            {
                if (signedIn) SignInHere();
                var texts = Open(hud, "Home").GetComponentsInChildren<UiText>().Select(t => t.Text).ToList();
                CollectionAssert.Contains(texts, TabLock.OtherTabLine.ToUpperInvariant());
                CollectionAssert.DoesNotContain(texts, "NO CLOUD COPY YET");
            }
        }

        [Test]
        public void APressBesideSettingsDoesNotCloseItWhileAFieldHoldsText()
        {
            var hud = Game();
            ScreenRemote.Open("Settings", -1f, "Account");
            var screen = hud.FrameRoot.GetComponentInChildren<AccountScreen>();
            screen.Pose(0f, "SignIn");
            var fields = screen.GetComponentsInChildren<UiInput>();
            Assert.IsNotEmpty(fields);
            foreach (var f in fields) f.Text = "";
            fields[fields.Length - 1].Text = "half typed";
            hud.PressOutside(new Vector2(-50f, -50f), null);
            Assert.AreEqual("Settings", hud.OpenScreen, "typed words are not thrown away");
            fields[fields.Length - 1].Text = "";
            hud.PressOutside(new Vector2(-50f, -50f), null);
            Assert.IsNull(hud.OpenScreen);
        }

        [Test]
        public void InSettingsThePanelFollowsThePageAndItsTopStays()
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), 1920, 1080, false);
            ScreenRemote.Open("Settings", -1f, "Account");
            var screen = hud.FrameRoot.GetComponentInChildren<AccountScreen>();
            var card = (RectTransform)hud.FrameRoot.Art.Find("Notch");
            screen.Pose(0f, "Home");
            hud.Draw();
            var home = (card.anchoredPosition, card.sizeDelta);
            screen.Pose(0f, "NewAccount");
            hud.Draw();
            Assert.AreEqual(home.anchoredPosition, card.anchoredPosition, "the top edge stays");
            Assert.AreEqual(home.sizeDelta.x, card.sizeDelta.x);
            Assert.Less(card.sizeDelta.y, home.sizeDelta.y, "a shorter page, a lower panel");
            var corners = new Vector3[4];
            card.GetWorldCorners(corners);
            var bottom = corners[0].y;
            foreach (var key in screen.GetComponentsInChildren<Button>())
            {
                ((RectTransform)key.transform).GetWorldCorners(corners);
                Assert.Greater(corners[0].y, bottom, key.name + " is inside the panel");
            }
            var form = card.sizeDelta.y;
            hud.Draw();
            Assert.AreEqual(form, card.sizeDelta.y, "settled");
            screen.Pose(0f, "Home");
            hud.Draw();
            Assert.AreEqual(home.sizeDelta, card.sizeDelta);
            ScreenRemote.Open("Settings", -1f, "Graphics");   // the section is kept for the run: leave Settings as the other tests expect it
            hud.Close();
        }

        [Test]
        public void ALocalCheckSpeaksUnderTheFieldsAndSendsNothing()
        {
            var screen = Open(Game(), "SignIn");
            var fields = screen.GetComponentsInChildren<UiInput>();
            Assert.AreEqual(2, fields.Length, "nickname and password");
            Assert.AreEqual(TMP_InputField.ContentType.Password, fields[1].Field.contentType, "the password shows stars");
            fields[0].Text = "bad name";
            fields[1].Text = "anything at all";
            screen.GetComponentsInChildren<Button>().First(b => b.name == "Button Sign in").onClick.Invoke();
            screen.Refresh();
            var said = string.Join(" ", screen.GetComponentsInChildren<UiText>().Select(t => t.Text));
            StringAssert.Contains("A NICKNAME HAS 1 TO 32 CHARACTERS", said);
        }

        [TestCase(1920, 1080, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(1920, 1080, true)]
        [TestCase(1800, 810, true)]   // the lowest canvas the scale rule allows at scale 2: 900 x 405 art pixels, 295 inside the panel
        public void EveryPageFitsItsPanelAndAPhoneGetsFingerButtonsAndSize2(int width, int height, bool big)
        {
            var hud = Game();
            hud.DrawThrough(Object.FindAnyObjectByType<Camera>(), width, height, big);
            foreach (var (page, signedIn) in new[] { ("Home", false), ("SignIn", false), ("NewAccount", false), ("Home", true), ("ChangePassword", true), ("Delete", true), ("Restore", false) })
            {
                if (signedIn) SignInHere(); else SessionStore.SignOut();
                var screen = Open(hud, page);
                Assert.AreEqual(page, screen.Page.ToString(), "the page asked for is shown");
                var content = (RectTransform)screen.transform;
                var box = content.rect;
                var what = $"{page} {width}x{height} big={big}";
                foreach (var rt in screen.GetComponentsInChildren<Button>().Select(b => (RectTransform)b.transform)
                             .Concat(screen.GetComponentsInChildren<UiInput>().Select(f => (RectTransform)f.transform))
                             .Concat(screen.GetComponentsInChildren<UiText>().Where(t => t.transform.parent == content).Select(t => (RectTransform)t.transform)))
                {
                    var corners = new Vector3[4];
                    rt.GetWorldCorners(corners);
                    foreach (var c in corners)
                    {
                        var p = content.InverseTransformPoint(c);
                        Assert.That(p.x >= box.xMin - Slack && p.x <= box.xMax + Slack && p.y >= box.yMin - Slack && p.y <= box.yMax + Slack, Is.True, $"{what}: {rt.name} leaves the panel at {p}");
                    }
                    if (big && rt.GetComponent<Button>()) Assert.GreaterOrEqual(rt.rect.height, hud.Slots.TapMin, $"{what}: {rt.name} is a finger high");
                }
                if (big) foreach (var t in screen.GetComponentsInChildren<UiText>()) Assert.GreaterOrEqual(t.Size, 2, $"{what}: \"{t.Text}\" is size 2 or more on a phone");
            }
        }
    }
}
