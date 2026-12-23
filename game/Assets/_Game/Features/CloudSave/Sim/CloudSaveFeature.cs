using GD.Data;

namespace GD.Features.CloudSave.Sim
{
    /// <summary>The cloud-save feature (task guest-save-game; docs/architecture.md → Save, Server → Guest save): the game saves on the device first, and this feature copies that save to the server's guest save
    /// and, at start, takes the server's copy when it is the newer one. This Sim half holds only the rules, as pure functions with no clock and no network: <see cref="SyncDecision"/> (what to do at start),
    /// <see cref="UploadPlan"/> (when to upload and how to back off), <see cref="SaveWire"/> (the bytes and the answers). It has no system and no component: it adds nothing to the world.
    /// Its line in App/Sim/FeatureList.cs is <see cref="Topics"/>; its View is CloudSaveView.</summary>
    public static class CloudSaveFeature
    {
        public static Topic[] Topics() => new Topic[] { CloudTuning.Topic() };
    }

    /// <summary>data/cloud.json (one entry, "default"): where the server is and how often the game talks to it.</summary>
    public sealed class CloudTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The server's address with no slash at the end: https, or http for this computer.</summary>
        public string Url { get; }
        /// <summary>At least this long between two uploads (unless the page is being hidden).</summary>
        public int UploadEverySeconds { get; }
        /// <summary>After the save changed, wait this long (the save may change again at once).</summary>
        public int AfterChangeSeconds { get; }
        /// <summary>A request that has not answered by then is given up.</summary>
        public int TimeoutSeconds { get; }

        public CloudTuning(Fields f)
        {
            Id = f.String("id"); Url = f.String("url");
            UploadEverySeconds = f.Int("uploadEverySeconds"); AfterChangeSeconds = f.Int("afterChangeSeconds"); TimeoutSeconds = f.Int("timeoutSeconds");
            if (!ValidUrl(Url)) throw f.Bad("url", $"is \"{Url}\", must be https://host (or http://localhost or http://127.0.0.1), no path, no slash at the end");
            if (UploadEverySeconds < 10 || UploadEverySeconds > 86400) throw f.Bad("uploadEverySeconds", $"is {UploadEverySeconds}, must be 10 to 86400");
            if (AfterChangeSeconds < 0 || AfterChangeSeconds > 3600) throw f.Bad("afterChangeSeconds", $"is {AfterChangeSeconds}, must be 0 to 3600");
            if (TimeoutSeconds < 1 || TimeoutSeconds > 120) throw f.Bad("timeoutSeconds", $"is {TimeoutSeconds}, must be 1 to 120");
        }

        /// <summary>Made by hand (tests): the values are not checked.</summary>
        public CloudTuning(string url, int uploadEverySeconds, int afterChangeSeconds, int timeoutSeconds)
        {
            Id = Default; Url = url; UploadEverySeconds = uploadEverySeconds; AfterChangeSeconds = afterChangeSeconds; TimeoutSeconds = timeoutSeconds;
        }

        public static Topic<CloudTuning> Topic() => new Topic<CloudTuning>("cloud", f => new CloudTuning(f));

        public static CloudTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "cloud.json: no entry \"default\"" });
        }

        internal static bool ValidUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || url.Length > 200 || url.EndsWith("/", System.StringComparison.Ordinal)) return false;
            foreach (var c in url) if (c <= ' ' || c > '~') return false;
            string rest;
            if (url.StartsWith("https://", System.StringComparison.Ordinal)) rest = url.Substring(8);
            else if (url.StartsWith("http://localhost", System.StringComparison.Ordinal) || url.StartsWith("http://127.0.0.1", System.StringComparison.Ordinal)) rest = url.Substring(7);
            else return false;
            return rest.Length > 0 && rest.IndexOf('/') < 0 && rest.IndexOf('@') < 0 && rest.IndexOf('?') < 0 && rest.IndexOf('#') < 0;
        }
    }
}
