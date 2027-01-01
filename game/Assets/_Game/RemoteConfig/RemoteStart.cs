using System;
using System.Collections.Generic;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.RemoteConfig.Sim;
using UnityEngine;

namespace GD.RemoteConfig
{
    /// <summary>Balance numbers without a new build (task remote-config, docs/architecture.md → Data → Remote balance config). A plugin like the Debug menu: it starts itself before the first scene, nothing refers to it,
    /// and the game never waits for it. A release build starts at once with the last good copy kept in PlayerPrefs (the bundled data when there is none: <see cref="AtStart"/>, through <see cref="DataOverlay"/>) and asks
    /// the Worker's GET /config in the background (at most <see cref="Seconds"/>); an answer that only changes values and is not older than this build is kept for the next start (<see cref="OnAnswer"/>), never used
    /// in the run that fetched it. Nothing here may stop the game: every failure is the bundled data. The editor, tests, scenarios and development builds never fetch.
    /// To remove it: delete this folder, and the line the Debug menu shows (<c>DataOverlay.Line</c> stays harmless).</summary>
    public static class RemoteStart
    {
        public const float Seconds = 2f;
        public const string StoreKey = "gd.config";

        /// <summary>Topics whose bundled text always wins (the server address must never come from the server).</summary>
        static readonly string[] Fixed = { "cloud" };

        static bool resolved;
        static RemoteChoice choice;

        /// <summary>True when this player asks the server: not the editor, not a development build (the TestBridge and the scenarios play those), and a build that has a release version.</summary>
        public static bool Enabled => !Application.isEditor && !Debug.isDebugBuild && RemoteData.ParseRelease(BuildInfo.Version) != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            if (!Enabled) return;
            DataOverlay.Overlay = Resolve;
            var url = ServerUrl();
            if (url != null) ConfigFetch.Begin(url.TrimEnd('/') + "/config", Seconds, Answered);
        }

        /// <summary>The server's address: the cloud save's (data/cloud.json, the one home of it), read from the baked data.</summary>
        static string ServerUrl()
        {
            try { return Json.Parse(Baked()["cloud"]).Items[0].Need("url").AsString(); }
            catch (Exception) { return null; }
        }

        static Dictionary<string, string> Baked()
        {
            var baked = Resources.Load<TextAsset>(DataOverlay.Resource);
            return baked ? Bundle.Read(baked.text) : throw new DataException(new[] { "no baked data" });
        }

        /// <summary>The files this run loads (GameData asks at every load; the answer is made once).</summary>
        static IReadOnlyDictionary<string, string> Resolve(IReadOnlyDictionary<string, string> bundled)
        {
            if (resolved) return choice.Files;
            resolved = true;
            choice = new RemoteChoice(bundled, null, null, false, new string[0]);
            try
            {
                var stored = Stored();
                var made = AtStart(bundled, BuildInfo.Version, stored, DeviceSave.Text);
                Keep(made);
                choice = made;
                if (made.Applied != null)
                {
                    var version = made.Applied.Version.Length > 8 ? made.Applied.Version.Substring(0, 8) : made.Applied.Version;
                    DataOverlay.Line = $"data: server {made.Applied.Release} {version}";
                    Debug.Log($"config_applied release={made.Applied.Release} version={version} topics={made.Applied.Files.Count}");
                }
            }
            catch (Exception e) { Debug.LogWarning("remote config: not used (" + e.GetType().Name + ")"); }   // never the text: it could hold a number of the config
            return choice.Files;
        }

        /// <summary>The server answered (null: it did not): validate and keep it for the next start.</summary>
        static void Answered(string text)
        {
            if (text == null) return;
            try { Keep(OnAnswer(Baked(), BuildInfo.Version, text, Stored())); }
            catch (Exception e) { Debug.LogWarning("remote config: answer not kept (" + e.GetType().Name + ")"); }
        }

        static string Stored() => PlayerPrefs.HasKey(StoreKey) ? PlayerPrefs.GetString(StoreKey, null) : null;

        /// <summary>What to run now: the kept copy when it passes <see cref="RemoteData.Choose"/> against this build's data and <see cref="RemoteData.Safe"/> (a trial start of a new game and, when the player has a save,
        /// of that save: the shape checks cannot judge a value a feature refuses); else the bundled data, and a kept copy that fails is dropped. Nothing is tried when no number differs.
        /// <paramref name="starts"/> (files, save text → did it start) is the trial; tests give another.</summary>
        public static RemoteChoice AtStart(IReadOnlyDictionary<string, string> bundled, string build, string stored, string saveText, Func<IReadOnlyDictionary<string, string>, string, bool> starts = null)
        {
            var c = RemoteData.Choose(bundled, build, null, stored, FeatureList.Topics(), Fixed);
            if (c.Applied != null && !SameLetters(bundled, c.Files))
            {
                Debug.LogWarning("remote config: the kept copy changes a module's save letter: dropped");
                return new RemoteChoice(bundled, null, null, true, c.Notes);
            }
            if (c.Applied == null || RemoteData.Safe(bundled, c.Files, saveText, starts ?? Starts)) return c;
            Debug.LogWarning("remote config: the kept copy does not start the game: dropped");
            return new RemoteChoice(bundled, null, null, true, c.Notes);
        }

        /// <summary>The save letters of the modules are this build's: another letter would read a player's modules as other ones, and keep them so in the next save.</summary>
        static bool SameLetters(IReadOnlyDictionary<string, string> bundled, IReadOnlyDictionary<string, string> files)
        {
            var name = ModuleKind.Topic().Name;
            if (!files.TryGetValue(name, out var now) || !bundled.TryGetValue(name, out var own) || now == own) return true;
            var letters = new Dictionary<string, string>();
            foreach (var m in Json.Parse(own).Items) letters[m.Need("id").AsString()] = m.Need("letter").AsString();
            foreach (var m in Json.Parse(now).Items) if (!letters.TryGetValue(m.Need("id").AsString(), out var letter) || m.Need("letter").AsString() != letter) return false;
            return true;
        }

        /// <summary>What to do with an answer of the server: <c>Keep</c> is the text to put on the device (null: nothing new), <c>DropStored</c> says the old copy is no use. Files are not for use in this run.</summary>
        public static RemoteChoice OnAnswer(IReadOnlyDictionary<string, string> bundled, string build, string answer, string stored) =>
            RemoteData.Choose(bundled, build, answer, stored, FeatureList.Topics(), Fixed);

        /// <summary>Tries a start with the numbers in <paramref name="files"/>: a new game, or the save text read with them (the same steps as GameRoot).</summary>
        static bool Starts(IReadOnlyDictionary<string, string> files, string saveText)
        {
            try
            {
                var data = DataSet.Load(files, FeatureList.Topics());
                var basis = saveText == null ? null : Save.Read(saveText, GameSave.Rules(data));
                NewGame.Create(1UL, data, out _, basis, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                return true;
            }
            catch (Exception) { return false; }   // the text of the error could hold a number of the config: not logged
        }

        static void Keep(RemoteChoice c)
        {
            foreach (var note in c.Notes) Debug.LogWarning("remote config: " + note);
            try
            {
                if (c.DropStored) PlayerPrefs.DeleteKey(StoreKey);
                if (c.Keep != null && c.Keep != PlayerPrefs.GetString(StoreKey, null)) PlayerPrefs.SetString(StoreKey, c.Keep);
                if (c.DropStored || c.Keep != null) PlayerPrefs.Save();
            }
            catch (Exception) { Debug.LogWarning("remote config: the copy could not be kept on this device"); }   // the web store is one small quota shared with the save: the next start asks again
        }
    }
}
