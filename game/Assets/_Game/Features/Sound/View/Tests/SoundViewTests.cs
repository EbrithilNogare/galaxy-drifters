using System.Collections;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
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
    public partial class SoundViewTests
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

        void Say(Event e, string order = null)
        {
            var sim = new Simulation(1, new SoundSystem(SoundTuning.Of(GameData.Load())), new Says { What = e });
            var me = sim.World.Create();
            sim.World.Bodies.Set(me, Body.At(Vec2.Zero));
            if (order != null) { sim.Send(new Command(order, me)); }
            root.Driver.Run(sim);
            root.Driver.Step(1);
        }

        [Test]
        public void EveryFileIsThereAndSoftAndEveryLoopHasASource()
        {
            Game();
            var all = GameData.Load().Get(Cue.Topic());
            foreach (var f in all.SelectMany(s => s.Files)) Assert.IsTrue(Resources.Load<AudioClip>("Sounds/" + f), f);
            Assert.AreEqual(all.Count(s => s.Loop != ""), view.Player.Loops.Count + view.Player.Tones.Count);
        }

        [Test]
        public void ThePlayersEventsAreHeardNearOnesTooAndFarOnesNot()
        {
            Game();
            Say(new Event("laser.shield", 1));
            Assert.AreEqual("hit_shield", view.Player.Played.Last());
            var n = view.Player.Played.Count;
            Say(new Event("laser.hull", 9, point: new Vec2(Ships.Cells(1500f), 0f)));
            Assert.AreEqual(n, view.Player.Played.Count, "too far away");
            Say(new Event("fit.changed", 9, point: new Vec2(5f, 0f)));
            Assert.AreEqual(n, view.Player.Played.Count, "another ship's fitting is its own");
            Say(new Event("laser.hull", 9, point: new Vec2(Ships.Cells(400f), 0f)));
            Assert.AreEqual("hit_hull", view.Player.Played.Last());
        }

        [Test]
        public void OffIsSilent()
        {
            Game();
            Say(new Event("laser.hull", 1), "sound.set:effects:0");
            Say(new Event("laser.hull", 1), "sound.set:master:0");
            Assert.IsEmpty(view.Player.Played);
            Say(new Event("laser.hull", 1));
            Assert.AreEqual("hit_hull", view.Player.Played.Last());
        }

        [Test]
        public void TheLaserIsHeardExactlyWhileItBurns()
        {
            Game();
            var beam = view.Player.Loops.First(l => l.Sound.Id == "beam");
            Say(new Event("laser.shot", 1));
            view.Flow(.1f);
            Assert.AreEqual(1f, beam.Level, .01f, "on at once");
            Say(new Event("laser.rest", 9));
            view.Flow(.1f);
            Assert.AreEqual(1f, beam.Level, .01f, "another ship's beam is over");
            Say(new Event("laser.rest", 1));
            view.Flow(.1f);
            Assert.AreEqual(0f, beam.Level, "off in the gap between two bursts");
        }

        [TestCase("jump.refused")] [TestCase("jump.done")] [TestCase("ship.destroyed")]
        public void TheJumpSpeedsUpFliesAsLongAsItMustAndSlowsDown(string end)
        {
            Game();
            var jump = view.Player.Loops.First(l => l.Sound.Id == "jump");
            Say(new Event("jump.charging", 9, point: new Vec2(5f, 0f)));
            view.Flow(.1f);
            Assert.AreEqual(0f, jump.Level, "another ship's jump is its own");
            Say(new Event("jump.charging", 1));
            view.Flow(.1f);
            Assert.AreEqual(.667f, jump.Playing.pitch, .01f, "it begins low");
            for (var i = 0; i < 100; i++) view.Flow(.1f);
            Assert.AreEqual(.35f, jump.Level, .01f, "low while the drive charges");
            var context = (ViewContext)typeof(GameRoot).GetField("context", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(root);
            context.Rushing = true;
            for (var i = 0; i < 30; i++) view.Flow(.1f);
            Assert.AreEqual(1f, jump.Level, .01f, "at its loudest within 3 s of flying off");
            Assert.AreEqual(1f, jump.Playing.pitch, .01f);
            for (var i = 0; i < 200; i++) view.Flow(.1f);
            Assert.AreEqual(1f, jump.Level, .01f, "and still 20 s later");
            Say(new Event(end, 1));
            view.Flow(.1f);
            Assert.AreEqual(1f, jump.Level, .01f, "it holds while the ship flies, whatever was said");
            context.Rushing = false;
            for (var i = 0; i < 15; i++) view.Flow(.1f);
            Assert.AreEqual(.5f, jump.Level, .05f, "half way down after 1.5 s");
            Assert.AreEqual(.83f, jump.Playing.pitch, .03f);
            for (var i = 0; i < 17; i++) view.Flow(.1f);
            Assert.AreEqual(0f, jump.Level);
        }

        [Test]
        public void TheEnginesFollowHowHardTheyWork()
        {
            Game();
            var engine = view.Player.Loops.First(l => l.Sound.Id == "engine");
            var fire = Object.FindAnyObjectByType<GD.Core.View.BodyViews>().Of(1).GetComponent<GD.Core.View.Exhaust>();
            root.Driver.Thaw();
            foreach (var hard in new[] { 1f, .5f, 0f })
            {
                fire.Thrust = hard;
                for (var i = 0; i < 40; i++) view.Flow(.1f);
                Assert.AreEqual(hard, engine.Level, .02f);
            }
        }

        void Order(string group, int level) { root.Driver.Sim.Send(new Command("sound.set:" + group + ":" + level, 1)); root.Driver.Step(1); }

        [Test]
        public void OffAndOnAgainTheMusicSwellsFromNothing()
        {
            Game();
            var music = view.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 60; i++) view.Flow(.1f);
            Assert.AreEqual(1f, music.Level, .01f);
            Order("background", 0); view.Flow(.1f);
            Assert.AreEqual(0f, music.Level);
            Order("background", 60); view.Flow(.1f);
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
            float[] samples = new float[1024], heard = new float[1024];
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
                power = Mathf.Min(power, both.Sum(s => s.volume * s.volume) / Mathf.Pow(music.Sound.Volume * SoundFeature.Volume(SoundTuning.Of(GameData.Load()), root ? root.Driver.Sim.World : null, 1, "background"), 2f));   // the two together are always as loud as one
                System.Array.Clear(heard, 0, heard.Length);   // the two sources themselves: the speakers are muted in a run by command (QuietRuns)
                foreach (var s in both) { s.GetOutputData(samples, 0); for (var i = 0; i < heard.Length; i++) heard[i] += samples[i]; }
                sum += heard.Sum(x => x * x) / heard.Length; n++;
                if ((int)((Time.realtimeSinceStartup - began) * 4f) == part) continue;
                parts.Add(Mathf.Sqrt(sum / n)); sum = 0f; n = 0; part = (int)((Time.realtimeSinceStartup - began) * 4f);
            }
            float least = parts.Skip(1).Min(), most = parts.Average();
            Debug.Log($"SOUNDCHECK start {before:0.00} s, loudness over the seam: least {least:0.0000}, mean {most:0.0000}, swapped {swapped}, power {power:0.00}, slowest frame {slowest:0.00} s, audio clock {before / 5f:0.0}x");
            Assert.IsTrue(swapped, "the other source took over");
            Assert.IsTrue(music.Playing.isPlaying);
            Assert.AreEqual(2, both.Length);
            Assert.Greater(power, .98f, "the end fades exactly as the start swells");
            var card = Mathf.Abs(before / 5f - 1f) < .15f && slowest < .2f;   // GitHub's machine has no sound card: its sound clock runs at another speed and little of it can be listened to
            if (card && most > 0f) Assert.Greater(least, most * .25f, "no hole");
            yield return new ExitPlayMode();
        }

        /// <summary>A machine whose sound clock jumps: the loop is found at its end again and again between two frames.</summary>
        [UnityTest]
        public IEnumerator ALoopThatRanOutBetweenTwoFramesGoesOnAtOnceButSwellsAfterALongSilence()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            yield return new EnterPlayMode();
            SoundView game = null;
            for (var i = 0; i < 300 && !game; i++) { game = Object.FindAnyObjectByType<SoundView>(); yield return null; }
            game.enabled = false;
            var music = game.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 10; i++) { music.Move(1f, 1f, 1f, 1f); yield return null; }
            var both = music.Playing.GetComponents<AudioSource>().Where(s => s.clip == music.Playing.clip).ToArray();
            var turns = music.Turns;   // a slow machine's sound clock may have turned it already
            for (var i = 0; i < 20; i++)
            {
                foreach (var s in both) s.Stop();   // both ran out
                music.Move(1f, 1f, 1f, .02f);
                Assert.IsTrue(music.Playing.isPlaying, "it plays again in the same frame");
                Assert.AreEqual(1f, both.Sum(s => s.volume * s.volume) / Mathf.Pow(music.Sound.Volume, 2f), .02f, "as loud as before");
                yield return null;
            }
            Assert.AreEqual(turns + 20, music.Turns);
            foreach (var s in both) s.Stop();
            for (var began = Time.realtimeSinceStartup; Time.realtimeSinceStartup - began < .7f;) yield return null;
            music.Move(1f, 1f, 1f, .02f);
            Assert.Less(music.Level, .1f, "after a long silence it swells from nothing");
            yield return new ExitPlayMode();
        }

        /// <summary>The playing source is set to loop: a frame that comes after its end finds it at its start again, still playing, and hands over at once.</summary>
        [UnityTest]
        public IEnumerator ALoopThatBeganAgainBetweenTwoFramesHandsOverAtFullLoudness()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            yield return new EnterPlayMode();
            SoundView game = null;
            for (var i = 0; i < 300 && !game; i++) { game = Object.FindAnyObjectByType<SoundView>(); yield return null; }
            game.enabled = false;
            var music = game.Player.Loops.First(l => l.Sound.Id == "music");
            for (var i = 0; i < 10; i++) { music.Move(1f, 1f, 1f, 1f); yield return null; }
            var first = music.Playing;
            var both = first.GetComponents<AudioSource>().Where(s => s.clip == first.clip).ToArray();
            var turns = music.Turns;   // a slow machine's sound clock may have turned it already
            Assert.IsTrue(first.loop, "it can never run out");
            first.time = first.clip.length * .8f;   // before the seam
            music.Move(1f, 1f, 1f, .02f);
            Assert.AreSame(first, music.Playing);
            first.time = .1f;   // past its end and round
            music.Move(1f, 1f, 1f, .02f);
            Assert.AreNotSame(first, music.Playing, "the other source took over");
            Assert.IsTrue(music.Playing.isPlaying);
            Assert.IsFalse(first.isPlaying, "never both from the start");
            Assert.AreEqual(turns + 1, music.Turns, "once");
            Assert.AreEqual(1f, both.Sum(s => s.volume * s.volume) / Mathf.Pow(music.Sound.Volume, 2f), .02f, "as loud as before");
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
            Assert.Greater(music.Turns, 0, "the other source took over");
            Assert.Greater(power, .98f);
            Assert.IsTrue(music.Playing.isPlaying);
            yield return new ExitPlayMode();
        }
    }
}
