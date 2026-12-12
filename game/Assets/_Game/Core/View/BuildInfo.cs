using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The version and commit of this build, the same two fields the server logs (server/src/log.ts), and the New Relic browser key
    /// the log service sends with (public by design, docs/security.md; empty = nothing is sent).
    /// Build.cs writes Resources/BuildInfo.txt ("version commit" and, when it has one, " key") for one build and deletes it afterwards,
    /// so no tracked file changes; in the editor there is none: both are "dev" and there is no key.</summary>
    public static class BuildInfo
    {
        public const string ResourceName = "BuildInfo";
        static (string version, string commit, string key)? current;

        public static string Version => Current.version;
        public static string Commit => Current.commit;
        public static string Line => Version == "dev" ? "dev" : $"v{Version} · {Commit}";
        /// <summary>The browser key of this build, "" when it has none.</summary>
        public static string NewRelicKey => Current.key;

        static (string version, string commit, string key) Current
        {
            get
            {
                if (current == null)
                {
                    var text = Resources.Load<TextAsset>(ResourceName)?.text;
                    var (version, commit) = Parse(text);
                    current = (version, commit, Key(text));
                }
                return current.Value;
            }
        }

        /// <summary>"0.1.97 a7ecf83" or "0.1.97 a7ecf83 &lt;browser key&gt;" → version and commit; anything else → "dev".</summary>
        public static (string version, string commit) Parse(string text)
        {
            var p = (text ?? "").Trim().Split(' ');
            return (p.Length == 2 || p.Length == 3) && p[0].Length > 0 && p[1].Length > 0 ? (p[0], p[1]) : ("dev", "dev");
        }

        /// <summary>The third field of the file, or "" (no file, no key, or a file that is not a build's).</summary>
        public static string Key(string text)
        {
            var p = (text ?? "").Trim().Split(' ');
            return p.Length == 3 && p[0].Length > 0 && p[1].Length > 0 ? p[2] : "";
        }
    }
}
