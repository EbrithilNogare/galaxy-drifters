namespace GD.Core.Saving
{
    /// <summary>Why the game wants to write the device save now.</summary>
    public enum SaveReason { Timer, Leaving, Quit }

    /// <summary>When the game writes the save on the device (docs/architecture.md → Rules → Save): every <see cref="EverySeconds"/> while playing, at once when the page or app is left (focus lost, paused),
    /// and when the app quits; never twice within <see cref="MinGapMs"/> except at quit. Whether the text changed is the writer's check. Times are milliseconds on one steady clock.</summary>
    public static class AutoSavePlan
    {
        public const int EverySeconds = 15;
        public const long MinGapMs = 1000;

        public static bool Due(long nowMs, long lastWriteMs, SaveReason reason) => reason switch
        {
            SaveReason.Quit => true,
            SaveReason.Leaving => nowMs - lastWriteMs >= MinGapMs,
            _ => nowMs - lastWriteMs >= EverySeconds * 1000L,
        };
    }
}
