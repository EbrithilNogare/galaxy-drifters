namespace GD.Core.Logs
{
    /// <summary>One log line. It can only hold the fields below, with the types below (docs/operations.md → Logs): there is no free text
    /// besides the capped message, so no key, token, save or password can enter it through an extra field. The constructor keeps only
    /// what has the right shape; anything else is dropped, never written.</summary>
    public sealed class LogLine
    {
        public LogLevel Level { get; }
        public string Message { get; }
        public long Timestamp { get; }
        public string Screen { get; }
        public int? Fps { get; }
        public string Device { get; }
        public int? Count { get; }
        public int? Bytes { get; }
        public string Reason { get; }
        public string Stack { get; }

        /// <param name="timestamp">Milliseconds since 1970.</param>
        /// <param name="screen">A short code (lowercase letters, digits, "_").</param>
        /// <param name="device">A short code, like "desktop".</param>
        /// <param name="reason">A short code, like the server's.</param>
        /// <param name="stack">Error lines only: the frames are kept, every other line is dropped (LogText.Frames).</param>
        public LogLine(LogLevel level, string message, long timestamp, string screen = null, int? fps = null, string device = null,
            int? count = null, int? bytes = null, string reason = null, string stack = null)
        {
            Level = level;
            Message = LogText.Cap(message, LogText.MessageMax);
            Timestamp = timestamp;
            Screen = LogText.IsCode(screen) ? screen : null;
            Fps = fps >= 0 ? fps : null;
            Device = LogText.IsCode(device) ? device : null;
            Count = count >= 0 ? count : null;
            Bytes = bytes >= 0 ? bytes : null;
            Reason = LogText.IsCode(reason) ? reason : null;
            Stack = level == LogLevel.Error ? LogText.Frames(stack) : null;
        }
    }
}
