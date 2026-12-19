using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>The one place a plugin may change which data the game loads (docs/architecture.md → Data → Remote balance config): <see cref="Overlay"/> gets the baked files (topic name → JSON text)
    /// and returns the files to load, the same map when it changes nothing. GameData calls it before the data is checked and the Sim is made; the answer goes through the same checks as the bake.
    /// <see cref="Line"/> says where the numbers came from, for the Debug menu. Nothing here knows the plugin: without one the game loads what the build has.</summary>
    public static class DataOverlay
    {
        /// <summary>The baked data's resource name (Resources/gd-data.json, written by Editor/DataBake).</summary>
        public const string Resource = "gd-data";

        public static Func<IReadOnlyDictionary<string, string>, IReadOnlyDictionary<string, string>> Overlay { get; set; }

        /// <summary>"data: bundled", or what the plugin that changed it says ("data: server 0.1.210 ab12cd34").</summary>
        public static string Line { get; set; } = "data: bundled";
    }
}
