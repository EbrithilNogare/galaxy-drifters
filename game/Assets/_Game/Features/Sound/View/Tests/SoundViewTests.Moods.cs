using System.Collections;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Sound.Sim;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace GD.Features.Sound.View.Tests
{
    /// <summary>The music follows what goes on (docs/design/14-sound.md).</summary>
    public partial class SoundViewTests
    {
        /// <summary>In a dark system the music goes down slowly, and comes back in the light.</summary>
        [Test]
        public void TheMusicTurnsDownInTheDark()
        {
            Game();
            var music = view.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 60; i++) view.Flow(.1f);
            var world = root.Driver.Sim.World;
            world.Bodies.Get(1) = Body.At(new Vec2(0f, 420f));
            var light = world.Conditions.Has(1) ? world.Conditions.Get(1) : default;
            world.Conditions.Set(1, new Conditions { View = 500f });
            for (var i = 0; i < 20; i++) view.Flow(.1f);
            Assert.That(music.Level, Is.GreaterThan(.7f).And.LessThan(.95f), "slowly");
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            Assert.That(view.Mood, Is.EqualTo(GD.Features.Sound.Sim.Mood.Dark));
            Assert.AreEqual(music.Sound.Moods[(int)GD.Features.Sound.Sim.Mood.Dark], music.Level, .01f);
            world.Conditions.Set(1, light);
            for (var i = 0; i < 120; i++) view.Flow(.1f);
            Assert.AreEqual(1f, music.Level, .01f);
        }

        /// <summary>A fight brings the belt, a hard one the deep pushes; afterwards they go again and single tones come back.</summary>
        [Test]
        public void AFightBringsItsLayersAndTheCalmTheTones()
        {
            Game();
            SoundLoop Of(string id) => view.Player.Loops.First(l => l.Sound.Id == id);
            var tones = view.Player.Tones.Single();
            var world = root.Driver.Sim.World;
            world.Bodies.Get(1) = Body.At(new Vec2(0f, 420f));
            for (var i = 0; i < 400; i++) view.Flow(.1f);
            Assert.That(tones.Begun, Is.InRange(3, 9), "40 s of calm");
            Assert.AreEqual(0f, Of("music_fight").Level);
            var hunters = Enumerable.Range(0, SoundTuning.Of(GameData.Load()).HardFrom).Select(_ => { var id = world.Create(); world.Bodies.Set(id, Body.At(new Vec2(20f, 420f))); world.Npcs.Set(id, new Npc { Class = "mili", Follow = 1 }); return id; }).ToArray();
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            Assert.AreEqual(1f, Of("music_seen").Level, .01f, "noticed");
            Assert.AreEqual(0f, Of("music_fight").Level, "nobody shot yet");
            var begun = tones.Begun;
            world.Ships.Get(1).CombatUntil = int.MaxValue;
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            Assert.AreEqual(1f, Of("music_fight").Level, .01f);
            Assert.AreEqual(1f, Of("music_hard").Level, .01f);
            Assert.AreEqual(begun, tones.Begun, "no tones in a fight");
            Assert.AreEqual(0f, tones.Level);
            foreach (var h in hunters) world.Npcs.Remove(h);
            root.Driver.Step(Simulation.Ticks(SoundTuning.Of(GameData.Load()).FightHolds) + 1);
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            foreach (var id in new[] { "music_seen", "music_fight", "music_hard" }) Assert.AreEqual(0f, Of(id).Level, id);
            Assert.Greater(tones.Level, .9f);
        }

        /// <summary>The layers of a fight play in step, also when one joins late and when they begin their round again.</summary>
        [UnityTest]
        public IEnumerator TheLayersOfAFightKeepStep()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            yield return new EnterPlayMode();
            SoundView game = null;
            for (var i = 0; i < 300 && !game; i++) { game = Object.FindAnyObjectByType<SoundView>(); yield return null; }
            game.enabled = false;
            var seen = game.Player.Loops.First(l => l.Sound.Id == "music_seen");
            var fight = game.Player.Loops.First(l => l.Sound.Id == "music_fight");
            var round = seen.Sound.Round;
            for (var i = 0; i < 10; i++) { seen.Move(1f, 1f, 1f, 1f); yield return null; }
            float clock = seen.Playing.time, real = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - real < 1f) { seen.Move(1f, 1f, 1f, .02f); yield return null; }
            var card = Mathf.Abs((seen.Playing.time - clock) / (Time.realtimeSinceStartup - real) - 1f) < .2f;   // GitHub's machine has no sound card: its sound clock jumps, so there only the joining itself can be measured
            seen.Playing.time = round - 1f;
            seen.Move(1f, 1f, 1f, .02f);
            yield return null;
            var before = seen.Place;
            fight.Move(1f, 1f, 1f, 1f);
            Assert.That(fight.Place, Is.InRange(before - .05f, seen.Place + .05f), "it joined where the other one was");
            var turns = seen.Turns;
            for (var began = Time.realtimeSinceStartup; (seen.Turns == turns || fight.Turns == 0) && Time.realtimeSinceStartup - began < 20f;) { seen.Move(1f, 1f, 1f, .02f); fight.Move(1f, 1f, 1f, .02f); yield return null; }
            Assert.Greater(seen.Turns, turns, "its round was over");
            Assert.Greater(fight.Turns, 0);
            var apart = Mathf.Abs(seen.Place - fight.Place);
            if (card) Assert.Less(Mathf.Min(apart, round - apart), .1f, "still in step");
            yield return new ExitPlayMode();
        }
    }
}
