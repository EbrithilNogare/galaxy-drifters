using System.Collections.Generic;
using GD.Data;
using GD.Features.Sound.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Sound.View
{
    /// <summary>The loudspeaker: holds the clips, the loops and a few sources for the short sounds. While playing there is one for the whole run, so the music goes on when a jump builds the game again.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        const int Voices = 8;

        static SoundPlayer kept;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly List<SoundLoop> loops = new List<SoundLoop>();
        int next, serial;
        readonly int[] whose = new int[Voices];   // which play a voice is on: a voice taken by a newer sound is no longer the old one's
        readonly float[] fades = new float[Voices];   // volume lost a second, 0 = none

        /// <summary>False on the web until the first tap or key: a browser keeps quiet till then, and the music shall swell when it is heard, not before.</summary>
        public bool Unlocked { get; private set; } = Application.platform != RuntimePlatform.WebGLPlayer;

        public List<SoundLoop> Loops => loops;
        /// <summary>The single tones of the music.</summary>
        public List<SoundTones> Tones { get; } = new List<SoundTones>();
        /// <summary>The files of the short sounds started so far, the newest last (the tests read it).</summary>
        public List<string> Played { get; } = new List<string>();

        /// <param name="owner">In the editor's tests and pictures the player goes with the game it belongs to.</param>
        public static SoundPlayer For(DataSet data, Transform owner)
        {
            if (kept) return kept;
            var go = new GameObject("Sound player");
            var self = go.AddComponent<SoundPlayer>();
            if (Application.isPlaying) { DontDestroyOnLoad(go); kept = self; } else go.transform.SetParent(owner, false);
            if (!FindAnyObjectByType<AudioListener>()) go.AddComponent<AudioListener>();   // every sound is flat: it does not matter where the ears are
            for (var i = 0; i < Voices; i++) { var v = go.AddComponent<AudioSource>(); v.playOnAwake = false; v.spatialBlend = 0f; self.voices.Add(v); }
            foreach (var s in data.Get(Cue.Topic()))
            {
                foreach (var f in s.Files)
                {
                    var clip = Resources.Load<AudioClip>("Sounds/" + f);
                    if (clip) self.clips[f] = clip; else Debug.LogError("Sound: Resources/Sounds/" + f + " is missing");
                }
                if (s.Loop == "" || !self.clips.TryGetValue(s.Files[0], out var loop)) continue;
                if (s.Loop == Cue.Tones) self.Tones.Add(new SoundTones(go, s, loop)); else self.loops.Add(new SoundLoop(go, s, loop, SoundTuning.Of(data).Seam));
            }
            foreach (var l in self.loops) if (l.Sound.With != "") l.With = self.loops.Find(o => o.Sound.Id == l.Sound.With);
            return self;
        }

        void Update()
        {
            if (Unlocked) return;
            var tap = Pointer.current?.press;
            var key = Keyboard.current?.anyKey;
            Unlocked = (tap != null && (tap.isPressed || tap.wasPressedThisFrame)) || (key != null && (key.isPressed || key.wasPressedThisFrame));   // a quick tap is over before the frame looks
        }

        /// <summary>Plays it once; the number names this play for <see cref="End"/> (0: nothing plays).</summary>
        public int Play(string file, float volume, float pitch, float side)
        {
            if (volume <= 0f || !clips.TryGetValue(file, out var clip)) return 0;
            var v = voices[next];
            whose[next] = ++serial; fades[next] = 0f;
            next = (next + 1) % voices.Count;
            v.Stop();
            v.clip = clip; v.volume = volume; v.pitch = pitch; v.panStereo = side;
            v.Play();
            if (Played.Count >= 64) Played.RemoveAt(0);
            Played.Add(file);
            return serial;
        }

        /// <summary>What a play stood for is over: it fades out within that many seconds.</summary>
        public void End(int play, float seconds)
        {
            for (var i = 0; i < Voices; i++) if (play != 0 && whose[i] == play && fades[i] == 0f) fades[i] = voices[i].volume / seconds;
        }

        /// <summary>One frame of the fades.</summary>
        public void Fade(float dt)
        {
            for (var i = 0; i < Voices; i++)
            {
                if (fades[i] <= 0f) continue;
                voices[i].volume = Mathf.Max(0f, voices[i].volume - fades[i] * dt);
                if (voices[i].volume <= 0f) { voices[i].Stop(); fades[i] = 0f; whose[i] = 0; }
            }
        }

        /// <summary>How loud a play is now (0: over).</summary>
        public float Loudness(int play) { for (var i = 0; i < Voices; i++) if (play != 0 && whose[i] == play) return voices[i].volume; return 0f; }

        /// <summary>The seconds a file lasts.</summary>
        public float Length(string file) => clips.TryGetValue(file, out var clip) ? clip.length : 0f;

        /// <summary>Another window or tab is in front: silence. The browser draws no frames then, so a loop could not go on by itself.</summary>
        void OnApplicationFocus(bool focus) { if (!Application.isEditor) AudioListener.pause = !focus; }
    }
}
