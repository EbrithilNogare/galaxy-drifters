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
    /// Its volumes are a section of the Settings screen.</summary>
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
        PickupTuning pickups;
        int[] last;   // per sound: its newest play, and in from whose beam it is
        readonly System.Collections.Generic.List<(int tick, Cue cue, float volume)> due = new System.Collections.Generic.List<(int, Cue, float)>();   // the sounds that say a collecting is over, and when
        int[] cues;   // which sound each loop of the player is
        MoodReader reader;
        float[] turned;   // per loop: how loud its mood lets it be now

        /// <summary>What goes on, as the music hears it (the tests read it).</summary>
        public Mood Mood { get; private set; }

        public SoundPlayer Player => player;

        public static SoundView Start(ViewContext view)
        {
            var self = new GameObject("Sound").AddComponent<SoundView>();
            self.view = view;
            self.tuning = SoundTuning.Of(view.Data);
            self.player = SoundPlayer.For(view.Data, self.transform);
            var list = view.Data.Get(Cue.Topic());
            self.sounds = new Cue[list.Count]; self.rests = new SoundRest[list.Count];
            self.heard = new float[list.Count]; self.until = new float[list.Count]; self.from = new int[list.Count]; self.last = new int[list.Count];
            self.pickups = PickupTuning.Of(view.Data);
            for (var i = 0; i < list.Count; i++)
            {
                self.sounds[i] = list[i];
                self.rests[i] = new SoundRest(list[i], self.tuning);
                foreach (var on in list[i].On) Add(self.by, on, i);
                foreach (var off in list[i].Off) Add(self.ends, off, i);
            }
            self.cues = new int[self.player.Loops.Count];
            self.reader = new MoodReader(self.tuning);
            self.turned = new float[self.cues.Length];
            for (var k = 0; k < self.turned.Length; k++) self.turned[k] = 1f;
            for (var k = 0; k < self.cues.Length; k++) for (var i = 0; i < list.Count; i++) if (list[i].Id == self.player.Loops[k].Sound.Id) self.cues[k] = i;
            view.Driver.Ticked += self.Tick;
            view.Hud.Screen(Section, (content, big) => SoundPane.Build(content, big, view, self.tuning, self));
            view.Hud.Section(Section, Section);
            return self;
        }

        readonly int[] tried = { -1, -1, -1, -1 };   // a slider being dragged, until the Sim has its order

        /// <summary>Hear this volume of a group now (its slider is being dragged).</summary>
        public void Try(int group, int volume) => tried[group] = volume;

        /// <summary>A slider was let go: what makes no sound by itself just now is heard once (effects, and the master over it).</summary>
        public void Sample(int group)
        {
            if (group > 1) return;
            var fit = System.Array.Find(sounds, s => s.Id == "fit");
            if (fit != null) player.Play(fit.Files[0], fit.Volume * Volume(view.Driver.Sim?.World, fit.Group), 1f, 0f);
        }

        /// <summary>How loud a group is, 0 to 1, the master included; a slider being dragged counts as chosen.</summary>
        public float Volume(World world, string group)
        {
            int At(int g)
            {
                var chosen = SoundFeature.Level(tuning, world, view.Player, g);
                if (tried[g] == chosen) tried[g] = -1;
                return tried[g] < 0 ? chosen : tried[g];
            }
            return At(0) * At(System.Array.IndexOf(SoundFeature.Groups(), group)) / (float)(SoundFeature.Loudest * SoundFeature.Loudest);
        }

        void OnDestroy()
        {
            if (view?.Driver) view.Driver.Ticked -= Tick;
        }

        static void Add(Dictionary<string, List<int>> to, string name, int sound) { if (!to.TryGetValue(name, out var at)) to[name] = at = new List<int>(); at.Add(sound); }

        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items) Hear(e, sim.World, sim.Tick);
            Due(sim.Tick);
        }

        /// <summary>The sounds that are due, on the Sim's own clock: it is the clock of what they stand for.</summary>
        void Due(int tick)
        {
            for (var i = due.Count - 1; i >= 0; i--)
            {
                if (tick < due[i].tick) continue;
                player.Play(due[i].cue.Files[0], due[i].volume, 1f, 0f);
                due.RemoveAt(i);
            }
        }

        void Hear(in Event e, World world, int tick)
        {
            if (AudioListener.pause || !player.Unlocked) return;   // a sound started now would wait and burst out with all the others later
            if (ends.TryGetValue(e.Type, out var over)) foreach (var i in over)
                {
                    if (from[i] != e.Entity) continue;
                    until[i] = 0f;
                    if (sounds[i].Loop == "") { player.End(last[i], sounds[i].Fall); last[i] = 0; }
                }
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
                var volume = Volume(world, s.Group);
                if (volume <= 0f) continue;
                var loud = rests[i].Ask(now) * near * volume;
                if (loud <= 0f) continue;
                if (s.Lead > 0f)
                {
                    var ticks = world != null && world.Pickups.Has(e.Other) ? world.Pickups.Get(e.Other).Ticks(pickups) : pickups.BreakTicks;
                    due.Add((tick + Mathf.Max(0, ticks - Mathf.RoundToInt(s.Lead * Simulation.TickRate)), s, loud));
                    continue;
                }
                last[i] = player.Play(s.Files[Random.Range(0, s.Files.Length)], loud, 1f + Random.Range(-s.Pitch, s.Pitch), side);
                if (s.Off.Length > 0) from[i] = e.Other;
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
            player.Fade(dt);
            var push = Thrust();
            if (view.Driver.Sim is { } sim) Mood = reader.Read(sim.World, view.Player, sim.Tick);
            for (var k = 0; k < cues.Length; k++)
            {
                var loop = player.Loops[k];
                var i = cues[k];
                var s = loop.Sound;
                var volume = Volume(view.Driver.Sim?.World, s.Group);
                if (s.Moods != null) turned[k] = Mathf.MoveTowards(turned[k], s.Moods[(int)Mood], dt / s.Turns);
                var wanted = s.Loop == Cue.Always ? turned[k] : s.Loop == Cue.Thrust ? push : s.Ready < 1f && view.Rushing ? 1f : Time.unscaledTime < until[i] ? heard[i] * s.Ready : 0f;
                loop.Move(wanted, Mathf.SmoothStep(s.Low, s.High, loop.Level), volume, dt);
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

    /// <summary>The Sound section of the Settings screen: four sliders. While one is dragged the change is heard; let go, it is an order to the Sim, so it is in the save and follows the account.</summary>
    static class SoundPane
    {
        public static void Build(RectTransform pane, bool big, ViewContext view, SoundTuning tuning, SoundView sound)
        {
            float size = big ? 1.6f : 1f;
            int high = big ? view.Hud.TapMin : 24, gap = big ? 8 : 4, y = 0, w = (int)pane.sizeDelta.x;
            var titles = new[] { "Master", "Effects", "Engines", "Background" };
            for (var g = 0; g < titles.Length; g++)
            {
                var group = g;
                var slider = Kit.SliderRow(pane, titles[g], 0, SoundFeature.Loudest, 1, SoundFeature.Level(tuning, view.Driver.Sim?.World, view.Player, g), ref y, size, high, gap, w);
                slider.name = titles[g];
                slider.Moving = v => sound.Try(group, v);
                slider.Chosen = v => { view.Driver.Sim?.Send(new Command(SoundFeature.SetTo(group, v), view.Player)); sound.Sample(group); };
            }
        }
    }
}
