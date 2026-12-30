using System.Linq;
using GD.App.Sim;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.Features.Lairs.Editor;
using GD.Features.Lairs.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace GD.Features.Lairs.View.Tests
{
    /// <summary>The lairs' View on the real game in the Fence: the model list is current, nothing of it is made in Sol or far from a lair, the ships fly their members' models and paints, a mine blinks and goes by
    /// its fuse, the storm is there only while the Sim has one, the HUD says why the shield stands still, everything goes with the game, and a frame allocates nothing. What it takes Combat or the Map to see: Editor/Tests/LairShowTests.</summary>
    public class LairsViewTests
    {
        GameRoot root;
        LairsView view;

        World World => root.Driver.Sim.World;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        void Game(string system = "fence")
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = system });
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            view = Object.FindAnyObjectByType<LairsView>();
            Snapshot.DrawAll(root);
        }

        ref Lair Of(string id, out int entity)
        {
            var lairs = World.Find<Lair>();
            for (entity = 1; entity < World.NextId; entity++) if (lairs.Has(entity) && lairs.Get(entity).Id == id) return ref lairs.Get(entity);
            throw new System.InvalidOperationException("no lair " + id);
        }

        /// <summary>The player there, drawn (twice: the camera follows in the first frame).</summary>
        void Put(Vec2 at, int ticks = 1)
        {
            World.Bodies.Set(1, Body.At(at));
            root.Driver.Step(ticks);
            Snapshot.DrawAll(root); Snapshot.DrawAll(root);
        }

        static Color Accent(Transform ship) => ship.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).First(m => m && m.name == ShipPaint.Accent).GetColor("baseColorFactor");

        [Test]
        public void TheModelListIsTheDatas()
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(LairsSetup.Asset);
            Assert.NotNull(set, $"{LairsSetup.Asset} is missing: run LairsSetup");
            CollectionAssert.AreEqual(LairsSetup.Wanted(), set.models.Select(e => e.id).ToArray(), "out of date: run LairsSetup");
            foreach (var e in set.models) Assert.NotNull(e.model, e.id);
        }

        [Test]
        public void SolHasNothingOfItAndFarFromALairNoMineOrStormIsMade()
        {
            Game("sol");
            Assert.AreEqual((0, 0, (string)null), (view.Ships, view.Places, view.Line.Text));
            Game();
            Assert.AreEqual((6, 0), (view.Ships, view.Places), "the ships fly from the start, the places wait for the camera");
        }

        [Test]
        public void OruFliesTheLeadersModelInTheWakefulsRedWithAnAccentOfHisOwn()
        {
            Game();
            ref var l = ref Of("oru", out _);
            Transform boss = root.Bodies.Of(l.Boss), raider = root.Bodies.Of(l.Escort[0]);
            Assert.AreEqual(("maxf", "mili"), (boss.name, raider.name));
            Assert.AreNotEqual(Accent(boss), Accent(raider));
            Assert.Greater(ModelParts.BoundsOf(boss.gameObject).size.z, 1.5f * ModelParts.BoundsOf(raider.gameObject).size.z);
            Assert.AreEqual("hush_boss", root.Bodies.Of(Of("quiet", out _).Boss).name);
        }

        [Test]
        public void AMineLiesDimBlinksInsideItsCircleAndIsGone()
        {
            Game();
            ref var l = ref Of("oru", out var id);
            Put(l.At + new Vec2(0f, 100f));
            var mines = view.MinesOf(id);
            Assert.AreEqual((30, 0, 0), (mines.Shown, mines.LampsLit, mines.Warnings));
            var look = LairTuning.Of(GameData.Load()).Look;
            l.Fuse[3] = 36;
            view.Draw();
            Assert.AreEqual((30, 1, 1), (mines.Shown, mines.LampsLit, mines.Warnings), "lit at once");
            var lit = 0;
            for (int f = 36; f > 0; f--) { l.Fuse[3] = f; view.Draw(); lit += mines.LampsLit; Assert.AreEqual(1, mines.Warnings); }
            Assert.That(lit, Is.InRange(14, 26), "it blinks: lit about half of the time");
            var ring = view.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Mine warning");
            Assert.AreEqual(7f, ring.transform.localScale.x, "the circle is the blast of the data");
            l.Fuse[3] = Lair.Gone;
            view.Draw();
            Assert.AreEqual((29, 0, 0), (mines.Shown, mines.LampsLit, mines.Warnings));
            Assert.Greater(look.BlinkEndHz, look.BlinkHz);
        }

        [Test]
        public void TheFieldGoesOutWithItsBossAndABlastIsToldAsBigAsItHurts()
        {
            Game();
            ref var l = ref Of("oru", out var id);
            Put(l.Mines[0] + new Vec2(6f, 0f));
            var mines = view.MinesOf(id);
            var blasts = 0;
            var context = (ViewContext)typeof(LairsView).GetField("view", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(view);
            context.Blasts.Happened += (at, radius, tick, hurts) => { blasts++; Assert.AreEqual((7f, true), (radius, hurts)); };
            while (l.Fuse[0] != Lair.Gone) root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.GreaterOrEqual(blasts, 1);
            World.Destroy(l.Boss);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.Greater(mines.Shown, 20, "they shrink away, they do not burst");
            root.Driver.Step(60);
            Snapshot.DrawAll(root);
            Assert.AreEqual(0, mines.Shown);
        }

        [Test]
        public void TheStormIsThereOnlyWhileTheSimHasOneAndTheHudSaysWhatItDoes()
        {
            Game();
            ref var l = ref Of("quiet", out var id);
            var hud = Object.FindAnyObjectByType<HudView>().Slots;
            Put(l.At + new Vec2(0f, l.Storm + 6f));
            Assert.AreEqual(1f, view.StormOf(id).Strength);
            Assert.IsNull(view.MinesOf(id));
            Assert.AreEqual((false, (string)null), (hud.IsHalted(HudSlots.Shield, root.Driver.Sim, 1), view.Line.Text), "outside");
            Put(l.At + new Vec2(0f, l.Storm - 1f));
            Assert.AreEqual((true, LairLine.StormText), (hud.IsHalted(HudSlots.Shield, root.Driver.Sim, 1), view.Line.Text));
            Assert.IsFalse(hud.IsHalted(HudSlots.Hp, root.Driver.Sim, 1));
            root.Driver.Step(200);
            Snapshot.DrawAll(root);
            Assert.IsNull(view.Line.Text, "a few seconds, then the bar alone says it");
            World.Destroy(l.Boss);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            Assert.Greater(view.StormOf(id).Strength, 0.9f, "it clears slowly");
            Assert.IsFalse(hud.IsHalted(HudSlots.Shield, root.Driver.Sim, 1), "the shield is free at once");
            root.Driver.Step(150);
            Snapshot.DrawAll(root);
            Assert.AreEqual(0f, view.StormOf(id).Strength);
            Assert.IsEmpty(view.GetComponentsInChildren<MeshRenderer>(), "nothing of it is drawn");
        }

        [Test]
        public void AnotherGameTakesEverythingAway()
        {
            Game();
            Put(Of("oru", out _).At + new Vec2(0f, 100f));
            Put(Of("quiet", out _).At + new Vec2(0f, 60f));
            Assert.AreEqual(2, view.Places);
            root.Driver.Run(NewGame.In("sol", 1, GameData.Load(), out _));
            root.Driver.Step(3);
            Snapshot.DrawAll(root);
            Assert.AreEqual((0, 0, (string)null), (view.Places, view.Ships, view.Line.Text));
            Assert.IsEmpty(view.GetComponentsInChildren<MeshRenderer>(true));
        }

        /// <summary>The Hive's mouth does that now, drawn (nothing hunts here, so a tick would shut it again: only drawn).</summary>
        int Mouth(MawPhase phase)
        {
            ref var l = ref Of("hive", out var id);
            l.Mouth = phase; l.MouthLeft = 10; l.Alarmed = true;
            view.Draw();
            return id;
        }

        [Test]
        public void ABreathShowsHowFarItBitesAndTheWordsSayWhatToDo()
        {
            Game("hollow");
            Put(Of("hive", out _).At + new Vec2(0f, 55f));
            var id = Mouth(MawPhase.Shut);
            Assert.AreEqual(((0f, 0f), LairLine.ShutText), (view.BreathOf(id), view.Line.Text));
            Mouth(MawPhase.Opens);
            Assert.AreEqual(20f, view.BreathOf(id).Ring, "the circle is the bite of the data");
            Assert.That(view.BreathOf(id).Dust, Is.InRange(.1f, .5f));
            Mouth(MawPhase.Breathes);
            Assert.AreEqual((1f, 20f), view.BreathOf(id));
            Mouth(MawPhase.Shut);
            Assert.AreEqual((0f, 0f), view.BreathOf(id));
            Assert.IsFalse(view.GetComponentsInChildren<LineRenderer>().Any(r => r.enabled));
            root.Driver.Run(NewGame.In("sol", 1, GameData.Load(), out _));
            root.Driver.Step(3);
            Snapshot.DrawAll(root);
            Assert.IsEmpty(view.GetComponentsInChildren<LineRenderer>(true), "nothing of it stays in another game");
        }

        [Test]
        public void AFrameOfABreathAllocatesNothing()
        {
            Game("hollow");
            Put(Of("hive", out _).At + new Vec2(0f, 55f));
            Mouth(MawPhase.Breathes); view.Draw();
            Assert.That(() => view.Draw(), Is.Not.AllocatingGCMemory());
        }

        [TestCase("oru")]
        [TestCase("quiet")]
        public void AFrameAllocatesNothing(string lair)
        {
            Game();
            ref var l = ref Of(lair, out _);
            Put(l.At + new Vec2(0f, 60f), 5);
            if (l.Fuse.Length > 0) l.Fuse[2] = 20;
            view.Draw(); view.Draw();
            Assert.That(() => view.Draw(), Is.Not.AllocatingGCMemory());
        }
    }
}
