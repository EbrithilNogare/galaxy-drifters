using System.Collections.Generic;

namespace GD.Core.Logs
{
    /// <summary>The lines waiting to leave the device, and the rules for when they leave (docs/operations.md → Logs). Plain code with no clock:
    /// every call is given the time in milliseconds.
    /// Levels: debug never leaves; a prod (release) build sends warn and error; a dev build also info.
    /// Batching: a batch goes at 20 lines, 10 seconds after the first waiting line, and at once after an error.
    /// Limit: at most 100 lines per minute; later lines are dropped and counted, and the next batch holds one warn line
    /// "log lines dropped" with the count.</summary>
    public sealed class LogOutbox
    {
        public const int FlushLines = 20;
        public const int MaxPerMinute = 100;
        public const long FlushMs = 10_000;
        public const long WindowMs = 60_000;
        public const string DroppedMessage = "log lines dropped";

        readonly LogCommon common;
        readonly List<LogLine> lines = new List<LogLine>();
        long windowStart;
        bool windowOpen;
        int windowCount;
        int dropped;
        long pendingSince;
        bool urgent;

        public LogOutbox(LogCommon common) { this.common = common; }

        public bool HasPending => lines.Count > 0 || dropped > 0;

        /// <summary>Does a line of this level leave the device in this environment?</summary>
        public static bool Sends(LogEnvironment environment, LogLevel level) =>
            level == LogLevel.Error || level == LogLevel.Warn || level == LogLevel.Info && environment == LogEnvironment.Dev;

        /// <summary>Takes the line in, or ignores it (a level that does not leave) or drops it (over the limit).</summary>
        public void Add(LogLine line, long now)
        {
            if (!Sends(common.Environment, line.Level)) return;
            if (!windowOpen || now < windowStart || now - windowStart >= WindowMs) { windowOpen = true; windowStart = now; windowCount = 0; }
            if (!HasPending) pendingSince = now;
            if (windowCount >= MaxPerMinute) { dropped++; return; }
            windowCount++;
            lines.Add(line);
            if (line.Level == LogLevel.Error) urgent = true;
        }

        public bool ShouldFlush(long now) =>
            HasPending && (urgent || lines.Count >= FlushLines || now - pendingSince >= FlushMs);

        /// <summary>The body of everything waiting (and the dropped-lines warning), or null when nothing waits. The outbox is empty afterwards.</summary>
        public string Take(long now)
        {
            if (!HasPending) return null;
            var batch = new List<LogLine>(lines);
            if (dropped > 0) batch.Add(new LogLine(LogLevel.Warn, DroppedMessage, now, count: dropped));
            lines.Clear();
            dropped = 0;
            urgent = false;
            return LogBatch.Build(common, batch);
        }
    }
}
