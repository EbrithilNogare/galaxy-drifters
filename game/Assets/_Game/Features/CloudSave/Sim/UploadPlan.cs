namespace GD.Features.CloudSave.Sim
{
    /// <summary>How an upload ended.</summary>
    public enum UploadResult { Stored, Slow, Full, TooBig, Refused, Unreachable }

    /// <summary>When the game uploads and how it backs off. Times are milliseconds on one steady clock (the game's own, not the wall clock). No clock here: the caller passes the time.</summary>
    public static class UploadPlan
    {
        /// <summary>Whether to start an upload now. Nothing goes while one is in flight, while there is nothing new, or while a back-off lasts (a 429's Retry-After is kept even when the page is being hidden).
        /// A page being hidden (<paramref name="hidden"/>) uploads at once: it may not run again. Otherwise the save must be <see cref="CloudTuning.AfterChangeSeconds"/> old
        /// and the last upload <see cref="CloudTuning.UploadEverySeconds"/> ago.</summary>
        public static bool ShouldUpload(long nowMs, long lastUploadMs, bool changedSinceUpload, long lastChangeMs, bool inFlight, long blockedUntilMs, bool hidden, CloudTuning t)
        {
            if (inFlight || !changedSinceUpload || nowMs < blockedUntilMs) return false;
            if (hidden) return true;
            return nowMs - lastChangeMs >= t.AfterChangeSeconds * 1000L && (lastUploadMs < 0 || nowMs - lastUploadMs >= t.UploadEverySeconds * 1000L);
        }

        /// <summary>The value of "last upload" before the session has uploaded anything: the spacing applies between uploads, so the first one waits only for <see cref="CloudTuning.AfterChangeSeconds"/>.</summary>
        public const long NoUpload = -1;

        /// <summary>Most tries of the start GET in a session (the first one included).</summary>
        public const int MaxStartTries = 4;

        /// <summary>Whether to ask the server for the start state again: only while it is unknown because the GET failed (offline, 429, 5xx, timeout), nothing is in flight, the back-off is over and tries are left.</summary>
        public static bool ShouldRetryStart(long nowMs, bool startDecided, int tries, bool inFlight, long blockedUntilMs) =>
            !startDecided && !inFlight && tries < MaxStartTries && nowMs >= blockedUntilMs;

        /// <summary>When a request started at <paramref name="startMs"/> is given up whatever the web layer says: its timeout plus two seconds. The game then aborts it and counts it as no answer.</summary>
        public static long DeadlineMs(long startMs, CloudTuning t) => startMs + (t.TimeoutSeconds + 2) * 1000L;

        /// <summary>The result of an answer: <paramref name="status"/> is the HTTP status, 0 or less when none came (offline, timeout, refused by the browser).</summary>
        public static UploadResult Classify(long status)
        {
            if (status == 200 || status == 201) return UploadResult.Stored;
            if (status == 429) return UploadResult.Slow;
            if (status == 503) return UploadResult.Full;
            if (status == 413) return UploadResult.TooBig;
            if (status <= 0 || status >= 500) return UploadResult.Unreachable;
            return UploadResult.Refused;
        }

        /// <summary>No upload before this time: after a 429 the server's Retry-After, after anything else that failed the next regular slot (the attempt plus the regular spacing). 0 after a success.</summary>
        public static long BlockedUntil(UploadResult result, long nowMs, int retryAfterSeconds, CloudTuning t)
        {
            if (result == UploadResult.Stored) return 0;
            if (result == UploadResult.Slow) return nowMs + RetryAfter(retryAfterSeconds) * 1000L;
            return nowMs + t.UploadEverySeconds * 1000L;
        }

        /// <summary>The Retry-After header as seconds: a whole number kept to 1..3600, 60 when it is missing or not a number.</summary>
        public static int ParseRetryAfter(string header)
        {
            if (string.IsNullOrEmpty(header) || !int.TryParse(header.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)) return 60;
            return RetryAfter(n);
        }

        static int RetryAfter(int seconds) => seconds < 1 ? 1 : seconds > 3600 ? 3600 : seconds;

        /// <summary>The warning for a failed upload: it names the reason and the status, never the key or the save. One per <see cref="UploadResult"/> a session.</summary>
        public static string Warning(UploadResult result, long status) => result switch
        {
            UploadResult.Slow => $"cloud save refused: {status} (too many saves, waiting)",
            UploadResult.Full => $"cloud save refused: {status} (the server is full, the game stays saved on this device)",
            UploadResult.TooBig => $"cloud save refused: {status} (the save is over the size limit)",
            UploadResult.Unreachable => status > 0 ? $"cloud save failed: {status}" : "cloud save failed: no answer",
            _ => $"cloud save refused: {status}",
        };
    }
}
