using GD.Features.Sound.Sim;
using UnityEngine;

namespace GD.Features.Sound.View
{
    /// <summary>The single tones of the music: now and then one swells and goes, each time another one of a few notes that fit every layer (docs/design/14-sound.md). Because when and which is left to chance, the music never repeats.</summary>
    public sealed class SoundTones
    {
        const float Wide = .5f;   // how far to one ear a tone may be
        readonly AudioSource[] voices = new AudioSource[4];   // the longest tone outlasts three others
        readonly float[] shares = new float[4];
        float wait = 2f, level;
        int next;

        public Cue Sound { get; }
        /// <summary>How many were begun, and which note the last one was (the tests read them).</summary>
        public int Begun { get; private set; }
        public int Note { get; private set; }
        public float Level => level;

        public SoundTones(GameObject host, Cue sound, AudioClip clip)
        {
            Sound = sound; Note = sound.Key;
            for (var i = 0; i < voices.Length; i++) { var v = voices[i] = host.AddComponent<AudioSource>(); v.clip = clip; v.playOnAwake = false; v.spatialBlend = 0f; v.volume = 0f; }
        }

        /// <summary>One frame: <paramref name="wanted"/> is how loud the mood lets the tones be (0: none begins, those that sound fade).</summary>
        public void Move(float wanted, float volume, float dt)
        {
            if (voices[0].clip.loadState != AudioDataLoadState.Loaded) return;
            level = volume <= 0f ? 0f : Mathf.MoveTowards(level, wanted, dt / (wanted > level ? Sound.Rise : Sound.Fall));
            var loud = level * level * (3f - 2f * level) * Sound.Volume * volume;
            for (var i = 0; i < voices.Length; i++) { voices[i].volume = loud * shares[i]; if (loud <= 0f && voices[i].isPlaying) voices[i].Stop(); }
            if (wanted <= 0f || volume <= 0f) return;
            wait -= dt;
            if (wait > 0f) return;
            wait = Random.Range(Sound.Every[0], Sound.Every[1]);
            if (voices[next].isPlaying) return;   // all are busy: this one is left out
            Note = Sound.NextNote(Note, Random.value);
            var up = (Note - Sound.Key) / 12f;   // octaves above the recording
            shares[next] = Mathf.Min(1f, Mathf.Pow(2f, -up / 2f));   // an ear finds the higher ones louder
            var v = voices[next];
            v.pitch = Mathf.Pow(2f, up); v.panStereo = Random.Range(-Wide, Wide); v.volume = loud * shares[next]; v.time = 0f;
            v.Play();
            next = (next + 1) % voices.Length;
            Begun++;
        }
    }
}
