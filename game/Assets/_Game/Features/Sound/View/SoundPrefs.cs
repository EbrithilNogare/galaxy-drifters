using GD.Features.Sound.Sim;
using UnityEngine;

namespace GD.Features.Sound.View
{
    /// <summary>The player's two volumes, the sounds and the music (steps of data/soundtuning.json, the first one is off). Kept on the device like the graphics; the Editor reads and writes none.</summary>
    public static class SoundPrefs
    {
        public const string SoundsKey = "gd.sounds", MusicKey = "gd.music";

        static SoundTuning tuning;

        public static int Sounds { get; private set; }
        public static int Music { get; private set; }
        public static float SoundsVolume => tuning == null ? 0f : tuning.Levels[Sounds];
        public static float MusicVolume => tuning == null ? 0f : tuning.Levels[Music];

        static bool Persist => !Application.isEditor;

        public static void Start(SoundTuning data) { tuning = data; Sounds = Read(SoundsKey); Music = Read(MusicKey); }

        static int Read(string key)
        {
            var i = Persist && PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : tuning.Start;
            return i >= 0 && i < tuning.Levels.Length ? i : tuning.Start;
        }

        public static void SetSounds(int level) { Sounds = level; Save(SoundsKey, level); }
        public static void SetMusic(int level) { Music = level; Save(MusicKey, level); }

        static void Save(string key, int level)
        {
            if (!Persist) return;
            PlayerPrefs.SetInt(key, level);
            PlayerPrefs.Save();
        }
    }
}
