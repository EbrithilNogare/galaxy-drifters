using System;
using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Missions.Editor;
using GD.Features.Missions.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace GD.Features.Missions.View.Tests
{
    /// <summary>The holo table of the Missions screen on a desktop: what its hologram shows, plates that stay apart and in the picture, a briefing that does not scroll on a 1920 x 1080 screen, a press that
    /// chooses another order, the picture let go with the screen, a panel as high as the lists, frames that allocate nothing, and a model list that is up to date.</summary>
    public partial class MissionsTableTests
    {
        static readonly string[] Chain = { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "home-aurelite", "three-four", "slowly-wehla", "burn", "map-wrecks", "out-dark", "lights-off", "tesk-ledger", "voice-dark", "to-keep-the-relay", "tesk-price", "their-harbour", "missing-sun", "what-is-left", "the-listener", "glass-hums", "go-on" };

        GameRoot root;
        HudView hud;
        /// <summary>Every mission, read once after the bake: reading the data takes long, and the tests here ask for each mission many times.</summary>
        static MainMission[] missions;

        [OneTimeSetUp]
        public void Bake()
        {
            Assert.IsEmpty(DataBake.Run(), "data/ has problems");
            missions = GameData.Load().Get(MainMission.Topic()).ToArray();
        }

        [SetUp]
        public void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            foreach (var sol in Object.FindObjectsByType<GD.Features.Sol.View.SolView>(FindObjectsSortMode.None)) sol.Draw();
            hud = Object.FindAnyObjectByType<HudView>();
            hud.Draw();
        }

        [TearDown]
        public void Clean()
        {
            hud.Close();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static bool Beside(string id) => missions.Single(m => m.Id == id).Side;

        /// <summary>The key of the order of <c>Chain[main]</c>: the main one's, or the side mission's own.</summary>
        static string Story(int main) => Beside(Chain[main]) ? MissionsFeature.SideKey(Chain[main]) : MissionsFeature.Main;

        /// <summary>The missions of the chain before <paramref name="main"/> are done; the contracts taken are <paramref name="jobs"/>. The Wakeful story is done, so no card of it stands in the row.</summary>
        void Orders(int main, params Job[] jobs)
        {
            ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);
            o.MainDone = Chain.Take(main).Where(id => !Beside(id)).ToList();
            o.SideDone = missions.Where(m => m.Arc == "wakeful").Select(m => m.Id).Concat(Chain.Take(main).Where(Beside)).ToList();
            o.Active = jobs.ToList();
            o.Progress = 0;
            o.Version++;
        }

        MissionsScreen Open(int w = 1920, int h = 1080, string order = MissionsFeature.Main)
        {
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, w, h, false);
            hud.Open(MissionsView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
            Assert.IsNotNull(screen, "the Missions screen did not open");
            screen.Show(MissionsScreen.TabActive, order);
            return screen;
        }

        static Job Iron(int n = 150) => new Job { Resource = "iron", N = n, Pay = n * 12 / 10 };

        static TableKind[] Kinds(MissionsScreen s) => s.Table.Things.Select(t => t.Kind).ToArray();
        static TableThing Next(MissionsScreen s) => s.Table.Things[s.Table.Next];

        [Test]
        public void TheModelListHasTheTableAndEveryModelTheHologramCanShow()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(MissionsSetup.Asset);
            Assert.NotNull(set, $"{MissionsSetup.Asset} is missing: run MissionsSetup");
            CollectionAssert.AreEqual(MissionsSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run MissionsSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void ADeliveryACollectAHuntAndAnotherSystemStandOnTheTable()
        {
            Orders(1);
            var screen = Open();
            Assert.IsTrue(screen.TableShown, "no table");
            Assert.AreEqual("sol", screen.Table.System);
            Assert.AreEqual("Earth Station", Next(screen).Name, "load first");
            CollectionAssert.Contains(Kinds(screen), TableKind.Miners);
            CollectionAssert.Contains(Kinds(screen), TableKind.Player);
            Assert.GreaterOrEqual(screen.TableLegs, 1, "a course to the miners");

            Orders(0);
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual(TableKind.Rock, Next(screen).Kind, "iron lacks: the rocks");

            Orders(4);
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual("sieve", screen.Table.System);
            Assert.AreEqual(TableKind.Foe, Next(screen).Kind);
            CollectionAssert.AreEqual(new[] { TableKind.Jump, TableKind.Foe, TableKind.Player }, Kinds(screen), "the jump first; you are shown too");
            Assert.IsTrue(screen.GetComponentsInChildren<UiText>().Any(t => string.Equals(t.Text, screen.Table.SystemName, StringComparison.OrdinalIgnoreCase)), "its name at the jump");

            Orders(3);
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual(TableKind.Hidden, Next(screen).Kind);
            Assert.AreEqual("fence", screen.Table.System);
        }

        [Test]
        public void TheHologramFollowsTheOpenStepWhileTheScreenIsOpen()
        {
            Orders(1);
            var screen = Open();
            ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);
            o.Progress = 1;   // the parts are aboard
            o.Version++;
            hud.Draw();
            Assert.AreEqual(TableKind.Miners, Next(screen).Kind);

            Orders(0);
            hud.Draw();
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual(TableKind.Rock, Next(screen).Kind);
            root.Driver.Sim.World.Find<Hold>().Get(1).Items.Add("iron", 115);   // enough mined
            hud.Draw();
            Assert.AreEqual("Earth Station", Next(screen).Name);
            Assert.AreEqual("Hand in", screen.Table.NextWords);
        }

        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(2048, 1536)]
        public void PlatesKeepApartAndStayInThePicture(int w, int h)
        {
            var screen = Open(w, h);
            for (var main = 0; main < Chain.Length; main++)
            {
                Orders(main, Iron(), Iron(250), new Job { Resource = "cobalt", N = 300, To = "shallows", Aboard = true });
                foreach (var order in new[] { Story(main), "c0", "c2" })
                {
                    screen.Show(MissionsScreen.TabActive, order);
                    var plates = screen.Plates;
                    var size = screen.TableSize;
                    Assert.IsNotEmpty(plates, main + " " + order);
                    for (var i = 0; i < plates.Count; i++)
                    {
                        var p = plates[i];
                        Assert.That(p.xMin >= 0 && p.yMin >= 0 && p.xMax <= size.x && p.yMax <= size.y, $"{main} {order}: plate {i} {p} leaves the picture {size}");
                        for (var j = 0; j < i; j++) Assert.IsFalse(p.Overlaps(plates[j]), $"{main} {order}: plates {j} and {i} overlap: {plates[j]} {p}");
                    }
                }
            }
        }

        [TestCase(1920, 1080, false)]
        [TestCase(1280, 720, false)]
        [TestCase(2340, 1080, true)]
        [TestCase(844, 390, true)]
        public void TheWordsFitTheirRoomAndTheTableStaysWhateverTheOrder(int w, int h, bool phone)
        {
            root.Driver.Sim.World.Find<Cells>().Get(1).Count = 0;   // the longest words: every need unmet
            hud.DrawThrough(Object.FindAnyObjectByType<GameCamera>().Camera, w, h, phone);
            hud.Open(MissionsView.Screen);
            var screen = hud.FrameRoot.GetComponentInChildren<MissionsScreen>();
            var jobs = new[] { Iron(9000), new Job { Resource = "cobalt", N = 9000, To = "greyfield" }, new Job { Resource = "copper", N = 9000, To = "sieve", Aboard = true } };
            var picture = Vector2.zero;
            for (var main = 0; main < Chain.Length; main++)
            {
                Orders(main, jobs);
                foreach (var order in new[] { Story(main), "c0", "c1", "c2" })
                {
                    screen.Show(MissionsScreen.TabActive, order);
                    Assert.IsTrue(screen.TableShown);
                    if (picture == Vector2.zero) picture = screen.TableSize;
                    Assert.AreEqual(picture, screen.TableSize, $"mission {main}, {order}: choosing another order moves the screen");
                    foreach (var r in screen.Plates) Assert.IsTrue(r.xMin >= 0f && r.xMax <= picture.x && r.yMin >= 0f && r.yMax <= picture.y, $"mission {main}, {order}: the plate {r} leaves the picture {picture}");
                    var room = screen.WordsRoom.rect;
                    foreach (var text in screen.WordsRoom.GetComponentsInChildren<UiText>())
                    {
                        var foot = -((RectTransform)text.transform).anchoredPosition.y + UiFont.Cap * text.Size;
                        Assert.LessOrEqual(foot, room.height + 1f, $"mission {main}, {order}: \"{text.Text}\" runs into the keys");
                        Assert.LessOrEqual(UiFont.Width(text.Text, 1) * text.Size, room.width + 1f, $"mission {main}, {order}: \"{text.Text}\" is wider than its room");
                    }
                }
            }
        }

        [Test]
        public void TheStepToDoNowStandsNearestYouAreYourOwnShipAndTheFuelCellsStarMoves()
        {
            Orders(4);
            var screen = Open();
            var feet = Enumerable.Range(0, screen.Table.Things.Count).Select(i => screen.ThingRect(i).yMax).ToArray();
            Assert.AreEqual(feet.Max(), feet[0], "the first step is lowest in the picture");
            Assert.AreEqual(root.Driver.Sim.World.Ships.Get(1).Class, screen.Table.Things[screen.Table.Player].Model);
            var cell = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == "Thing " + screen.Table.SystemName);
            Assert.AreEqual(1, cell.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Count(m => m && m.shader.name == "GD/CellStar"));
        }
        [Test]
        public void TheTableIsLetGoWithTheScreenAndWithTheTab()
        {
            Orders(1);
            var screen = Open();
            var camera = screen.TableCamera;
            Assert.IsTrue(camera);
            screen.Show(MissionsScreen.TabContracts);
            Assert.IsFalse(camera, "gone with the tab");
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            camera = screen.TableCamera;
            var texture = screen.TableTexture;
            hud.Close();
            Assert.IsFalse(camera, "gone with the screen");
            Assert.IsFalse(texture && texture.IsCreated());
        }

        [Test]
        public void TheContractsAndDonePanelsAreAsHighAsTheirListsAndKeepTheirTopAndWidth()
        {
            Orders(1);
            var screen = Open();
            var card = (RectTransform)hud.FrameRoot.Art.Find("Notch");
            Vector2 full = card.sizeDelta, top = card.anchoredPosition;
            Assert.AreEqual(hud.FrameRoot.Height - 24, full.y, "Active takes the whole page");
            foreach (var tab in new[] { MissionsScreen.TabContracts, MissionsScreen.TabDone })
            {
                screen.Show(tab);
                Assert.Less(card.sizeDelta.y, full.y, "tab " + tab);
                Assert.AreEqual(full.x, card.sizeDelta.x);
                Assert.AreEqual(top, card.anchoredPosition);
            }
            screen.Show(MissionsScreen.TabActive, MissionsFeature.Main);
            Assert.AreEqual(full, card.sizeDelta);
        }

        [Test]
        public void NoOrderShowsTheSystemYouAreInAndTheKey()
        {
            Orders(Chain.Length);
            var screen = Open(order: null);
            screen.Show(MissionsScreen.TabActive);
            Assert.IsTrue(screen.TableShown);
            Assert.AreEqual("sol", screen.Table.System);
            Assert.IsTrue(screen.GetComponentsInChildren<UiText>().Any(t => string.Equals(t.Text, "No orders. Take a contract.", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(0, screen.TableLegs);
        }

        [Test]
        public void TheDashesRunAtMostThirtyTimesASecondAndNoFrameAllocates()
        {
            Orders(1);
            var screen = Open();
            screen.Tick(.1f);
            var before = screen.TableDraws;
            for (var i = 0; i < 120; i++) screen.Tick(1f / 120);
            Assert.That(screen.TableDraws - before, Is.InRange(20, 31), "the course's dashes");
            Assert.That(() => screen.Tick(.05f), Is.Not.AllocatingGCMemory());

            Orders(Chain.Length);
            screen.Show(MissionsScreen.TabActive);
            screen.Tick(.1f);
            screen.Tick(.1f);
            before = screen.TableDraws;
            for (var i = 0; i < 60; i++) screen.Tick(1f / 60);
            Assert.AreEqual(before, screen.TableDraws, "nothing moves: nothing is drawn");
        }
    }
}
