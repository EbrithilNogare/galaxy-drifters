using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.RemoteConfig.Sim
{
    /// <summary>What the game does with the answer of the server and the last good copy (<see cref="RemoteData.Choose"/>).</summary>
    public sealed class RemoteChoice
    {
        /// <summary>The files to load: the bundled data, with the config's topics over it when one is used.</summary>
        public IReadOnlyDictionary<string, string> Files { get; }
        /// <summary>The config in use (its version shows in the Debug menu), or null when the game runs on the bundled data (also when the config changes no number).</summary>
        public ServerConfig Applied { get; }
        /// <summary>The text to keep on the device for the next start (only the topics that differ from the bundled data); null when there is nothing new to keep.</summary>
        public string Keep { get; }
        /// <summary>True when the copy kept on the device is no use (broken, refused, older than the build, or the same as the bundled data): delete it.</summary>
        public bool DropStored { get; }
        /// <summary>Why a config was not used, one line each, for one warning in the log (no data in them).</summary>
        public IReadOnlyList<string> Notes { get; }

        public RemoteChoice(IReadOnlyDictionary<string, string> files, ServerConfig applied, string keep, bool dropStored, IReadOnlyList<string> notes)
        {
            Files = files; Applied = applied; Keep = keep; DropStored = dropStored; Notes = notes;
        }
    }

    public static partial class RemoteData
    {
        /// <summary>Picks from an answer of the server (<paramref name="fetched"/>: its text, or null when none came) and the last good copy from the device (<paramref name="stored"/>, or null).
        /// A config that passes <see cref="Merge"/> and is not older than <paramref name="buildRelease"/> is used (a fetched one is also to be kept); else the stored one, if it passes the same rules
        /// against this build's data; else the bundled data. A config that changes no topic is no config. Never throws for a bad config, whatever is wrong with it.</summary>
        public static RemoteChoice Choose(IReadOnlyDictionary<string, string> bundled, string buildRelease, string fetched, string stored,
            IReadOnlyList<Topic> known, ICollection<string> fixedTopics)
        {
            var notes = new List<string>();
            if (fetched != null)
            {
                var use = Try("the server's config", fetched, bundled, buildRelease, known, fixedTopics, notes);
                if (use != null) return Accepted(bundled, use.Value.merged, use.Value.config, true, notes);
            }
            if (stored == null) return new RemoteChoice(bundled, null, null, false, notes);
            var old = Try("the kept copy of the config", stored, bundled, buildRelease, known, fixedTopics, notes);
            if (old == null) return new RemoteChoice(bundled, null, null, true, notes);
            return Accepted(bundled, old.Value.merged, old.Value.config, false, notes);
        }

        /// <summary>True when numbers made with <paramref name="merged"/> are safe to run: a new game starts with them, and so does the player's save (<paramref name="saveText"/>, null when there is none)
        /// when it starts with the bundled numbers. A save that does not start even with those is not this config's business (the game keeps it as a backup itself); a save that starts only with the bundled
        /// numbers is a reason to refuse the config, never to move the save. <paramref name="starts"/> tries a start: the files and the save text (null: a new game).</summary>
        public static bool Safe(IReadOnlyDictionary<string, string> bundled, IReadOnlyDictionary<string, string> merged, string saveText, Func<IReadOnlyDictionary<string, string>, string, bool> starts) =>
            starts(merged, null) && (saveText == null || !starts(bundled, saveText) || starts(merged, saveText));

        static RemoteChoice Accepted(IReadOnlyDictionary<string, string> bundled, Dictionary<string, string> merged, ServerConfig config, bool fetched, List<string> notes)
        {
            var changed = new Dictionary<string, string>();
            foreach (var pair in merged)
                if (!bundled.TryGetValue(pair.Key, out var was) || was != pair.Value) changed[pair.Key] = pair.Value;
            if (changed.Count == 0) return new RemoteChoice(bundled, null, null, true, notes);   // the numbers are the build's own: nothing to run, nothing to keep
            return new RemoteChoice(merged, config, fetched ? Write(new ServerConfig(config.Version, config.Release, changed)) : null, false, notes);
        }

        static (Dictionary<string, string> merged, ServerConfig config)? Try(string what, string text, IReadOnlyDictionary<string, string> bundled, string buildRelease,
            IReadOnlyList<Topic> known, ICollection<string> fixedTopics, List<string> notes)
        {
            try
            {
                var config = Parse(text);
                if (!NotOlder(config.Release, buildRelease)) { notes.Add($"{what} is release {config.Release}, older than this build ({buildRelease}): ignored"); return null; }
                return (Merge(bundled, config.Files, known, fixedTopics), config);
            }
            catch (DataException e)
            {
                notes.Add($"{what} is refused: {e.Problems[0]}" + (e.Problems.Count > 1 ? $" (and {e.Problems.Count - 1} more)" : ""));
                return null;
            }
            catch (Exception e)   // whatever else a strange config makes the readers throw: it is refused all the same (the error's text could hold the config: only its kind is told)
            {
                notes.Add($"{what} is refused: {e.GetType().Name}");
                return null;
            }
        }
    }
}
