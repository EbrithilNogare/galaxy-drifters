using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GD.Core.Logs
{
    /// <summary>What every line of a batch shares: the "common" attributes (app, platform, version, commit, environment, sessionId).</summary>
    public sealed class LogCommon
    {
        public const string App = "galaxy-drifters";

        public LogPlatform Platform { get; }
        public LogEnvironment Environment { get; }
        public string Version { get; }
        public string Commit { get; }
        public string SessionId { get; }

        public LogCommon(LogPlatform platform, LogEnvironment environment, string version, string commit, string sessionId)
        {
            Platform = platform;
            Environment = environment;
            Version = LogText.Token(version);
            Commit = LogText.Token(commit);
            SessionId = LogText.Token(sessionId);
        }
    }

    /// <summary>The body the game posts to New Relic's browser logs endpoint: the same shape the server sends (server/src/log.ts),
    /// `[{"common":{"attributes":{…}},"logs":[{"timestamp":…,"message":"…","level":"warn","attributes":{"level":"warn",…}}]}]`.</summary>
    public static class LogBatch
    {
        public static string Build(LogCommon common, IReadOnlyList<LogLine> lines)
        {
            var o = new StringBuilder(256 + lines.Count * 160);
            o.Append("[{\"common\":{\"attributes\":{");
            Pair(o, "app", LogCommon.App, false);
            Pair(o, "platform", LogText.Name(common.Platform), true);
            Pair(o, "version", common.Version, true);
            Pair(o, "commit", common.Commit, true);
            Pair(o, "environment", LogText.Name(common.Environment), true);
            Pair(o, "sessionId", common.SessionId, true);
            o.Append("}},\"logs\":[");
            for (var i = 0; i < lines.Count; i++)
            {
                if (i > 0) o.Append(',');
                Line(o, lines[i]);
            }
            return o.Append("]}]").ToString();
        }

        static void Line(StringBuilder o, LogLine line)
        {
            var level = LogText.Name(line.Level);
            o.Append("{\"timestamp\":").Append(line.Timestamp.ToString(CultureInfo.InvariantCulture));
            Pair(o, "message", line.Message, true);
            Pair(o, "level", level, true);
            o.Append(",\"attributes\":{");
            Pair(o, "level", level, false);
            if (line.Screen != null) Pair(o, "screen", line.Screen, true);
            if (line.Fps.HasValue) Number(o, "fps", line.Fps.Value);
            if (line.Device != null) Pair(o, "device", line.Device, true);
            if (line.Count.HasValue) Number(o, "count", line.Count.Value);
            if (line.Bytes.HasValue) Number(o, "bytes", line.Bytes.Value);
            if (line.Reason != null) Pair(o, "reason", line.Reason, true);
            if (line.Stack != null) Pair(o, "stack", line.Stack, true);
            o.Append("}}");
        }

        static void Number(StringBuilder o, string key, int value) =>
            o.Append(",\"").Append(key).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));

        static void Pair(StringBuilder o, string key, string value, bool comma)
        {
            if (comma) o.Append(',');
            o.Append('"').Append(key).Append("\":");
            Text(o, value);
        }

        /// <summary>A JSON string. Control characters are escaped; half of a surrogate pair becomes U+FFFD, so the body is always valid.</summary>
        static void Text(StringBuilder o, string text)
        {
            o.Append('"');
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                switch (c)
                {
                    case '"': o.Append("\\\""); break;
                    case '\\': o.Append("\\\\"); break;
                    case '\n': o.Append("\\n"); break;
                    case '\r': o.Append("\\r"); break;
                    case '\t': o.Append("\\t"); break;
                    default:
                        if (c < ' ') o.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) o.Append(c).Append(text[++i]);
                        else if (char.IsSurrogate(c)) o.Append('�');
                        else o.Append(c);
                        break;
                }
            }
            o.Append('"');
        }
    }
}
