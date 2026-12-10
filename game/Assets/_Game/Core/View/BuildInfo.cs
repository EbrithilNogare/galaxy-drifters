using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The version and commit of this build, the same two fields the server logs (server/src/log.ts).
    /// Build.cs writes Resources/BuildInfo.txt ("version commit") for one build and deletes it afterwards, so no tracked file changes;
    /// in the editor there is none and both are "dev".</summary>
    public static class BuildInfo
    {
        public const string ResourceName = "BuildInfo";
        static (string version, string commit)? current;

        public static string Version => Current.version;
        public static string Commit => Current.commit;
        public static string Line => Version == "dev" ? "dev" : $"v{Version} · {Commit}";

        static (string version, string commit) Current => current ??= Parse(Resources.Load<TextAsset>(ResourceName)?.text);

        /// <summary>"0.1.97 a7ecf83" → both parts; anything else → "dev".</summary>
        public static (string version, string commit) Parse(string text)
        {
            var p = (text ?? "").Trim().Split(' ');
            return p.Length == 2 && p[0].Length > 0 && p[1].Length > 0 ? (p[0], p[1]) : ("dev", "dev");
        }
    }
}
