using GD.Features.Sound.Sim;
using UnityEngine;

namespace GD.Features.Sound.View
{
    /// <summary>One sound that goes on and on without a seam: two sources play the same clip, and before one ends the other starts and takes over (the loops are noise, so the two blend at an even loudness).
    /// A loop set on one source would click: the web's packed audio has a sliver of silence at both ends. The playing source is still set to loop, as a net: when a frame comes too late for the hand-over it starts again by itself and the music never stops.</summary>
    public sealed class SoundLoop
    {
        readonly AudioSource[] sources = new AudioSource[2];
        readonly float seam;
        bool on;   // it plays, or should: a source found stopped then ran out unseen
        int now;
        bool blending;
        float level, seen, at;   // at: where the playing source was a frame ago
        /// <summary>A loop that ran out less than this many seconds ago goes on as if nothing had happened; after a longer silence it swells again.</summary>
        const float Blink = .5f;

        /// <summary>How often the other source took over.</summary>
        public int Turns { get; private set; }

        public Cue Sound { get; }
        /// <summary>How loud it is now, before the setting's volume (0: silent, nothing plays).</summary>
        public float Level => level;
        public AudioSource Playing => sources[now];

        public SoundLoop(GameObject host, Cue sound, AudioClip clip, float seam)
        {
            Sound = sound;
            this.seam = seam;
            for (var i = 0; i < 2; i++)
            {
                sources[i] = host.AddComponent<AudioSource>();
                sources[i].clip = clip; sources[i].playOnAwake = false; sources[i].spatialBlend = 0f; sources[i].volume = 0f;
            }
        }

        /// <summary>One frame: goes toward <paramref name="wanted"/> (0 to 1) as fast as the sound may swell or fade.</summary>
        public void Move(float wanted, float pitch, float volume, float dt)
        {
            var a = sources[now];
            if (a.clip.loadState != AudioDataLoadState.Loaded) return;   // the web unpacks it in its own time
            var seam = Mathf.Min(this.seam, a.clip.length * .4f);
            var wrapped = on && a.isPlaying && a.time < at - a.clip.length * .5f;   // it passed its end between two frames (a slow frame, or a sound clock that jumps) and began again by itself
            var ranOut = on && !a.isPlaying;
            var blink = wrapped || (ranOut && Time.realtimeSinceStartup - seen < Blink);
            seen = Time.realtimeSinceStartup;
            if (volume <= 0f || (ranOut && !blink)) { level = 0f; on = false; }   // it swells again from nothing, never starts hard
            wanted = volume > 0f ? Mathf.Clamp01(wanted) : 0f;
            level = Mathf.MoveTowards(level, wanted, dt / (wanted > level ? Sound.Rise : Sound.Fall));
            if (level <= 0f) { on = false; foreach (var s in sources) if (s.isPlaying) s.Stop(); return; }
            if (!on) { a.time = 0f; a.loop = true; a.Play(); blending = false; on = true; }
            else if (blink) { a.Stop(); Turn(); blending = false; }   // nothing is left to blend with
            else if (a.time > a.clip.length - seam && !sources[1 - now].isPlaying) { Turn(); blending = true; }
            var into = blending ? Mathf.Clamp01(sources[now].time / seam) : 1f;   // measured on the sound itself: the game's clock may run differently (a slow frame, a busy sound card)
            if (into >= 1f) blending = false;
            var x = into * Mathf.PI / 2f;
            var loud = level * level * (3f - 2f * level) * Sound.Volume * volume;   // soft at both ends
            sources[now].volume = loud * Mathf.Sin(x);
            sources[1 - now].volume = loud * Mathf.Cos(x);
            sources[0].pitch = sources[1].pitch = pitch;
            at = sources[now].time;
        }

        /// <summary>The other source takes over from its start; the one before runs out to its end and stops there.</summary>
        void Turn()
        {
            sources[now].loop = false;
            now = 1 - now;
            sources[now].time = 0f; sources[now].loop = true; sources[now].Play();
            Turns++;
        }
    }
}
