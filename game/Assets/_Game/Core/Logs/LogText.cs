namespace GD.Core.Logs
{
    public enum LogLevel { Debug, Info, Warn, Error }

    /// <summary>prod = a release build on the real page, dev = the editor, localhost, or a dev build.</summary>
    public enum LogEnvironment { Prod, Dev }

    public enum LogPlatform { Web, App }

    /// <summary>The rules for the text of a log line, the same as the server's (server/src/log.ts): short codes, capped messages,
    /// stacks that hold frame lines only. Nothing here reads a clock or the engine.</summary>
    public static class LogText
    {
        public const int MessageMax = 200;
        public const int StackMax = 2000;
        const int TokenMax = 64;
        const int CodeMax = 40;
        const int ExceptionNameMax = 80;

        public static string Name(LogLevel level) => level switch
        {
            LogLevel.Debug => "debug",
            LogLevel.Info => "info",
            LogLevel.Warn => "warn",
            _ => "error",
        };

        public static string Name(LogEnvironment environment) => environment == LogEnvironment.Dev ? "dev" : "prod";

        public static string Name(LogPlatform platform) => platform == LogPlatform.Web ? "web" : "app";

        /// <summary>A short code: lowercase letters, digits and "_", 1 to 40 characters (the server's `reason` rule).</summary>
        public static bool IsCode(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > CodeMax) return false;
            foreach (var c in text)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_')) return false;
            return true;
        }

        /// <summary>A version, commit or session id: letters, digits, ".", "_" and "-", at most 64 characters; anything else is "unknown".</summary>
        public static string Token(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > TokenMax) return "unknown";
            foreach (var c in text)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '.' || c == '_' || c == '-')) return "unknown";
            return text;
        }

        /// <summary>At most max characters; never ends in half of a surrogate pair.</summary>
        public static string Cap(string text, int max)
        {
            if (text == null) return "";
            if (text.Length <= max) return text;
            var length = char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;
            return text.Substring(0, length);
        }

        /// <summary>The stack frames of a stack text, never the other lines: a line is a frame when it starts with "at " (.NET, V8)
        /// or ends with "(at file:line)" (Unity). The first lines of an error text, which hold its name and message and could carry a value,
        /// are dropped that way. At most 2000 characters; null when no frame is left.</summary>
        public static string Frames(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return null;
            var kept = new System.Text.StringBuilder();
            foreach (var raw in stack.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (!IsFrame(line)) continue;
                if (kept.Length > 0) kept.Append('\n');
                kept.Append(line);
            }
            return kept.Length == 0 ? null : Cap(kept.ToString(), StackMax);
        }

        static bool IsFrame(string line)
        {
            var text = line.Trim();
            return text.StartsWith("at ", System.StringComparison.Ordinal)
                || text.EndsWith(")", System.StringComparison.Ordinal) && text.Contains(" (at ");
        }

        /// <summary>Unity hands an exception over as "Type: message"; only the type goes into the line, never the message (it could hold a value).</summary>
        public static string ExceptionName(string condition)
        {
            var first = (condition ?? "").Split('\n')[0];
            var colon = first.IndexOf(':');
            var name = (colon < 0 ? "" : first.Substring(0, colon)).Trim();
            if (name.Length == 0 || name.Length > ExceptionNameMax) return "exception";
            foreach (var c in name)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '.' || c == '_' || c == '+' || c == '`' || c == '<' || c == '>')) return "exception";
            return name;
        }
    }
}
