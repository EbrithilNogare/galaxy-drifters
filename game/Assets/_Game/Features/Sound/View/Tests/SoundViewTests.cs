using System.Collections;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Sound.Sim;
using GD.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Event = GD.Core.Sim.Event;

namespace GD.Features.Sound.View.Tests
{
    /// <summary>The sounds on the real game: every file is there, an event of the player plays its sound, a far one none, the engines follow the speed, and in play mode something comes out of the loudspeaker, without a hole
    /// where a loop starts again.</summary>
    public class SoundViewTests
    {
        GameRoot root;
        SoundView view;

        [OneTimeSetUp]
        public void Bake() => Assert.IsEmpty(DataBake.Run(), "data/ has problems");

        [TearDown]
        public void Clean() { if (!Application.isPlaying) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }

        void Game()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            view = Object.FindAnyObjectByType<SoundView>();
        }

        /// <summary>A tick whose events are these too.</summary>
        sealed class Says : ISystem
        {
            public Event What;
            public void Tick(Simulation sim) => sim.Emit(What);
        }

        void Say(Event e)
        {
            var sim = new Simulation(1, new Says { What = e });
            var me = sim.World.Create();
            sim.World.Bodies.Set(me, Body.At(Vec2.Zero));
            root.Driver.Run(sim);
            root.Driver.Step(1);
        }

        [Test]
        public void EveryFileIsThereAndSoftAndEveryLoopHasASource()
        {
            Game();
            var all = GameData.Load().Get(Cue.Topic());
            foreach (var f in all.SelectMany(s => s.Files)) Assert.IsTrue(Resources.Load<AudioClip>("Sounds/" + f), f);
            Assert.AreEqual(all.Count(s => s.Loop != ""), view.Player.Loops.Count);
        }

        [Test]
        public void ThePlayersEventsAreHeardNearOnesTooAndFarOnesNot()
        {
            Game();
            Say(new Event("ore.taken", 1));
            StringAssert.StartsWith("ore_", view.Player.Played.Last());
            var n = view.Player.Played.Count;
            Say(new Event("ship.destroyed", 9, point: new Vec2(Ships.Cells(1500f), 0f)));
            Assert.AreEqual(n, view.Player.Played.Count, "too far away");
            Say(new Event("ship.struck", 9, point: new Vec2(5f, 0f)));
            Assert.AreEqual(n, view.Player.Played.Count, "another ship's bump is its own");
            Say(new Event("ship.destroyed", 9, point: new Vec2(Ships.Cells(400f), 0f)));
            Assert.AreEqual("blast", view.Player.Played.Last());
        }

        [Test]
        public void AKeyIsHeardAndOffIsSilent()
        {
            Game();
            var key = Kit.Button(new GameObject("Holder", typeof(RectTransform)).transform, 0, 0, 40, 20, "Key", () => { });
            SoundPrefs.SetSounds(0);
            key.Button.onClick.Invoke();
            Assert.IsEmpty(view.Player.Played);
            SoundPrefs.SetSounds(2);
            key.Button.onClick.Invoke();
            Assert.AreEqual("key", view.Player.Played.Last());
        }

        [Test]
        public void TheBeamSwellsWhileShotsComeAndFades()
        {
            Game();
            var beam = view.Player.Loops.First(l => l.Sound.Id == "beam");
            Say(new Event("laser.shot", 1));
            for (var i = 0; i < 10; i++) view.Flow(.1f);
            Assert.AreEqual(1f, beam.Level, .01f);
            beam.Move(0f, 1f, 1f, .1f);
            Assert.That(beam.Level, Is.InRange(.5f, .99f), "it does not stop at once");
        }

        [Test]
        public void TheEnginesFollowTheSpeed()
        {
            Game();
            var engine = view.Player.Loops.First(l => l.Sound.Id == "engine");
            var sim = root.Driver.Sim;
            void Fly(float share)
            {
                var full = Ships.Cells(sim.World.Stats.Get(1).Speed);
                Assert.Greater(full, 0f);
                sim.World.Bodies.Set(1, Body.At(sim.World.Bodies.Get(1).Pos, new Vec2(full * share, 0f)));
                for (var i = 0; i < 40; i++) view.Flow(.1f);
            }
            root.Driver.Thaw();
            Fly(1f);
            Assert.AreEqual(1f, engine.Level, .02f, "flat out");
            Fly(.5f);
            Assert.AreEqual(.5f, engine.Level, .02f);
            Fly(0f);
            Assert.AreEqual(0f, engine.Level, "standing still: silent");
        }

        [Test]
        public void OffAndOnAgainTheMusicSwellsFromNothing()
        {
            Game();
            var music = view.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 60; i++) view.Flow(.1f);
            Assert.AreEqual(1f, music.Level, .01f);
            SoundPrefs.SetMusic(0); view.Flow(.1f);
            Assert.AreEqual(0f, music.Level);
            SoundPrefs.SetMusic(2); view.Flow(.1f);
            Assert.Less(music.Level, .1f);
        }

        [UnityTest]
        public IEnumerator InPlayModeTheMusicIsHeardAndHasNoHoleWhereItStartsAgain()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            yield return new EnterPlayMode();
            SoundPlayer player = null;
            for (var i = 0; i < 300 && !player; i++) { player = Object.FindAnyObjectByType<SoundPlayer>(); yield return null; }
            Assert.IsTrue(player, "the player is there");
            var music = player.Loops.First(l => l.Sound.Id == "music");
            for (var t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 5f;) yield return null;
            Assert.AreEqual(1f, music.Level, .01f, "swelled");
            var first = music.Playing;
            var before = first.time;
            first.time = first.clip.length - 4f;   // near its end
            var samples = new float[1024];
            var parts = new System.Collections.Generic.List<float>();   // the loudness of each quarter of a second
            float sum = 0f, began = Time.realtimeSinceStartup, power = 1f, slowest = 0f;
            var both = first.GetComponents<AudioSource>().Where(s => s.clip == first.clip).ToArray();
            int n = 0, part = 0;
            var swapped = false;
            while (Time.realtimeSinceStartup - began < 6f)
            {
                yield return null;
                slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
                swapped |= music.Playing != first;
                power = Mathf.Min(power, both.Sum(s => s.volume * s.volume) / Mathf.Pow(music.Sound.Volume * SoundPrefs.MusicVolume, 2f));   // the two together are always as loud as one
                AudioListener.GetOutputData(samples, 0);
                sum += samples.Sum(x => x * x) / samples.Length; n++;
                if ((int)((Time.realtimeSinceStartup - began) * 4f) == part) continue;
                parts.Add(Mathf.Sqrt(sum / n)); sum = 0f; n = 0; part = (int)((Time.realtimeSinceStartup - began) * 4f);
            }
            float least = parts.Skip(1).Min(), most = parts.Average();
            Debug.Log($"SOUNDCHECK start {before:0.00} s, loudness over the seam: least {least:0.0000}, mean {most:0.0000}, swapped {swapped}, power {power:0.00}, slowest frame {slowest:0.00} s, audio clock {before / 5f:0.0}x");
            Assert.IsTrue(swapped, "the other source took over");
            Assert.IsTrue(music.Playing.isPlaying);
            Assert.AreEqual(2, both.Length);
            Assert.Greater(power, .98f, "the end fades exactly as the start swells");
            var card = before < 7f && slowest < .2f;   // GitHub's machine has no sound card: its sound clock runs at another speed and little of it can be listened to
            if (card && most > 0f) Assert.Greater(least, most * .25f, "no hole");
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator TheBlendHoldsWhenTheSoundsClockRunsFiveTimesFasterThanTheGames()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            yield return new EnterPlayMode();
            SoundView game = null;
            for (var i = 0; i < 300 && !game; i++) { game = Object.FindAnyObjectByType<SoundView>(); yield return null; }
            game.enabled = false;   // the test moves the loop itself
            var music = game.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 10; i++) { music.Move(1f, 1f, 1f, 1f); yield return null; }
            var first = music.Playing;
            var both = first.GetComponents<AudioSource>().Where(s => s.clip == first.clip).ToArray();
            first.time = first.clip.length - 5f;
            var power = 1f;
            for (var began = Time.realtimeSinceStartup; Time.realtimeSinceStartup - began < 2f;)
            {
                music.Move(1f, 5f, 1f, Time.unscaledDeltaTime / 5f);
                power = Mathf.Min(power, both.Sum(s => s.volume * s.volume) / Mathf.Pow(music.Sound.Volume, 2f));
                yield return null;
            }
            Assert.AreNotSame(first, music.Playing);
            Assert.Greater(power, .98f);
            Assert.IsTrue(music.Playing.isPlaying);
            yield return new ExitPlayMode();
        }
    }
}
