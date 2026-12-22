using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sound.Sim;
using GD.UI;
using UnityEngine;
using Event = GD.Core.Sim.Event;

namespace GD.Features.Sound.View
{
    /// <summary>Listens to the game and plays its sounds (docs/design/14-sound.md): each tick's events by name, as data/sounds.json says, so it knows no other feature; how hard the player's engines work (Core's <see cref="Exhaust"/>).
    /// Its two volumes are a section of the Settings screen.</summary>
    public sealed class SoundView : MonoBehaviour
    {
        public const string Section = "Sound";

        ViewContext view;
        SoundTuning tuning;
        SoundPlayer player;
        readonly Dictionary<string, List<int>> by = new Dictionary<string, List<int>>();   // an event's name → the sounds it plays
        Cue[] sounds;
        SoundRest[] rests;
        readonly Dictionary<string, List<int>> ends = new Dictionary<string, List<int>>();   // an event's name → the loops it ends
        int[] from;   // whose event a loop plays for
        float[] heard, until;   // per sound that loops on events: how loud its last one was and when it is over
        int[] cues;   // which sound each loop of the player is

        public SoundPlayer Player => player;

        public static SoundView Start(ViewContext view)
        {
            var self = new GameObject("Sound").AddComponent<SoundView>();
            self.view = view;
            self.tuning = SoundTuning.Of(view.Data);
            SoundPrefs.Start(self.tuning);
            self.player = SoundPlayer.For(view.Data, self.transform);
            var list = view.Data.Get(Cue.Topic());
            self.sounds = new Cue[list.Count]; self.rests = new SoundRest[list.Count];
            self.heard = new float[list.Count]; self.until = new float[list.Count]; self.from = new int[list.Count];
            for (var i = 0; i < list.Count; i++)
            {
                self.sounds[i] = list[i];
                self.rests[i] = new SoundRest(list[i], self.tuning);
                foreach (var on in list[i].On) Add(self.by, on, i);
                foreach (var off in list[i].Off) Add(self.ends, off, i);
            }
            self.cues = new int[self.player.Loops.Count];
            for (var k = 0; k < self.cues.Length; k++) for (var i = 0; i < list.Count; i++) if (list[i].Id == self.player.Loops[k].Sound.Id) self.cues[k] = i;
            view.Driver.Ticked += self.Tick;
            view.Hud.Screen(Section, (content, big) => SoundPane.Build(content, big, view.Hud.TapMin));
            view.Hud.Section(Section, Section);
            return self;
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tick;
        }

        static void Add(Dictionary<string, List<int>> to, string name, int sound) { if (!to.TryGetValue(name, out var at)) to[name] = at = new List<int>(); at.Add(sound); }

        void Tick(Simulation sim) { foreach (var e in sim.Events.Items) Hear(e, sim.World); }

        void Hear(in Event e, World world)
        {
            if (AudioListener.pause || !player.Unlocked) return;   // a sound started now would wait and burst out with all the others later
            if (ends.TryGetValue(e.Type, out var over)) foreach (var i in over) if (from[i] == e.Entity) until[i] = 0f;
            if (!by.TryGetValue(e.Type, out var list)) return;
            foreach (var i in list)
            {
                var s = sounds[i];
                float near = 1f, side = 0f;
                if (e.Entity != view.Player)
                {
                    if (s.Mine || !Where(e, world, out var way)) continue;
                    near = tuning.Others * tuning.Nearness(way.Length / Ships.Cells(1f));
                    side = Mathf.Clamp(way.X / Ships.Cells(tuning.Hear), -1f, 1f) * tuning.Side;
                    if (near <= .001f) continue;
                }
                var now = Time.unscaledTime;
                if (s.Loop != "")
                {
                    if (now < until[i] && from[i] != e.Entity && heard[i] > near) continue;   // two ships firing: the louder one
                    heard[i] = near; from[i] = e.Entity; until[i] = now + s.Hold;
                    continue;
                }
                if (SoundPrefs.SoundsVolume <= 0f) continue;
                player.Play(s.Files[Random.Range(0, s.Files.Length)], rests[i].Ask(now) * near * SoundPrefs.SoundsVolume, 1f + Random.Range(-s.Pitch, s.Pitch), side);
            }
        }

        /// <summary>The way from the player to where it happened: the event's own point, else its ship's.</summary>
        bool Where(in Event e, World world, out Vec2 way)
        {
            way = default;
            if (world == null || !world.Bodies.Has(view.Player)) return false;
            var at = e.Point;
            if (at.X == 0f && at.Y == 0f) { if (!world.Bodies.Has(e.Entity)) return false; at = world.Bodies.Get(e.Entity).Pos; }
            way = at - world.Bodies.Get(view.Player).Pos;
            return true;
        }

        void Update() => Flow(Time.unscaledDeltaTime);

        /// <summary>One frame of the loops (the tests call it; they have none).</summary>
        public void Flow(float dt)
        {
            if (AudioListener.pause || !player.Unlocked) return;
            dt = Mathf.Min(dt, .1f);
            var push = Thrust();
            for (var k = 0; k < cues.Length; k++)
            {
                var loop = player.Loops[k];
                var i = cues[k];
                var s = loop.Sound;
                var volume = s.Loop == Cue.Always ? SoundPrefs.MusicVolume : SoundPrefs.SoundsVolume;
                var wanted = s.Loop == Cue.Always ? 1f : s.Loop == Cue.Thrust ? push : Time.unscaledTime < until[i] ? heard[i] : 0f;
                loop.Move(wanted, Mathf.Lerp(s.Low, s.High, loop.Level), volume, dt);
            }
        }

        /// <summary>How hard the player's engines work, 0 to 1: the length of their fire (0 while the clock stands).</summary>
        float Thrust()
        {
            if (view.Driver.Frozen) return 0f;
            var ship = view.Bodies.Of(view.Player);
            return ship && ship.TryGetComponent<Exhaust>(out var fire) ? Mathf.Clamp01(fire.Thrust) : 0f;
        }
    }

    /// <summary>The Sound section of the Settings screen: the two volumes. A press applies at once and is kept on the device.</summary>
    static class SoundPane
    {
        public static void Build(RectTransform pane, bool big, int tapMin)
        {
            float size = big ? 1.6f : 1f;
            int high = big ? tapMin : 24, gap = big ? 8 : 4, y = 0, w = (int)pane.sizeDelta.x;
            Kit.Choices(pane, "Sounds", "Engines, lasers, hits", SoundTuning.LevelNames(), SoundPrefs.Sounds, SoundPrefs.SetSounds, ref y, size, high, gap, w);
            Kit.Choices(pane, "Music", "The deep hum of space", SoundTuning.LevelNames(), SoundPrefs.Music, SoundPrefs.SetMusic, ref y, size, high, gap, w);
            Kit.Note(pane, "The settings apply at once and stay on this device, not in your account.", y + gap, size, w);
        }
    }
}
