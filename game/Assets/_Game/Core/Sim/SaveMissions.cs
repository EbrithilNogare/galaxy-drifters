using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>One contract as the save keeps it: bring <see cref="N"/> of a resource, <see cref="Done"/> handed in, <see cref="Pay"/> lode when finished, <see cref="Line"/> the words Earth sent.
    /// A Deliver contract also has <see cref="To"/> (the star system whose station takes the goods; null for a collect one) and <see cref="Aboard"/> (loaded at the exchange).
    /// A Hunt contract (<see cref="Hunt"/>) has <see cref="Foe"/> (the enemy to destroy) instead of a resource, and <see cref="To"/> is the star system the enemies are in.</summary>
    public readonly struct SavedJob
    {
        public readonly string Resource, To, Foe;
        public readonly int N, Done, Pay, Line;
        public readonly bool Aboard;

        public SavedJob(string resource, int n, int done, int pay, int line, string to = null, bool aboard = false) { Resource = resource; N = n; Done = done; Pay = pay; Line = line; To = to; Aboard = aboard; Foe = null; }

        SavedJob(string foe, int n, int done, int pay, int line, string system) { Resource = null; N = n; Done = done; Pay = pay; Line = line; To = system; Aboard = false; Foe = foe; }

        public static SavedJob Hunt(string foe, int n, int done, int pay, int line, string system) => new SavedJob(foe, n, done, pay, line, system);
    }

    /// <summary>The missions as the save keeps them (docs/design/12-save.md → Missions, version 4): main missions done (ids, story order), the pieces handed in for the current one, the contracts taken,
    /// how many contracts were finished, what the HUD tracks ("m", "c0".., a bounty as "b:id", a side mission as "s:id" since version 18, "" none), the step of the teaching chain (version 7) and the pieces handed in for side collects (version 19). Which ids exist is the missions feature's to check when it loads (an unknown one it leaves out of the game and writes back).</summary>
    public sealed class MissionsSave
    {
        public const int MaxContracts = 8, MaxMissions = 128;
        /// <summary>The most a step number may be, and what a version 6 save gets: past the end of any chain, so the player is never taught again (the missions feature clamps it to the chain's length).</summary>
        public const int MaxStep = 1000;
        public List<string> Done = new List<string>();
        public int Progress, ContractsDone;
        /// <summary>The open step of the current main mission's teaching chain (version 7).</summary>
        public int Step;
        public List<SavedJob> Contracts = new List<SavedJob>();
        public string Track = "";
        /// <summary>The pieces handed in for side collects, by mission id (version 19, key <c>parts</c> "id n,id n", no key when there is none). <see cref="Progress"/> is the current main mission's.</summary>
        public List<SavedFind> Parts = new List<SavedFind>();
    }

    /// <summary>The missions part of a save: short strings, a strict reader that throws <see cref="FormatException"/> and nothing else. Contracts are "resource n done pay line" (a Deliver one "… system aboard", a Hunt one "foe n done pay line system") joined by commas.</summary>
    static class SaveMissions
    {
        public static Json Write(MissionsSave m)
        {
            if (m.Done.Count > MissionsSave.MaxMissions) throw new FormatException($"save: {m.Done.Count} missions done, at most {MissionsSave.MaxMissions}");
            if (m.Contracts.Count > MissionsSave.MaxContracts) throw new FormatException($"save: {m.Contracts.Count} contracts, at most {MissionsSave.MaxContracts}");
            var done = new StringBuilder();
            foreach (var id in m.Done) done.Append(done.Length > 0 ? " " : "").Append(SaveText.Id(id, "mission id"));
            var jobs = new StringBuilder();
            foreach (var j in m.Contracts)
            {
                jobs.Append(jobs.Length > 0 ? "," : "").Append(j.Foe != null ? SaveText.Id(j.Foe, "foe id") : SaveText.Id(j.Resource, "resource id")).Append(' ').Append(N(j.N)).Append(' ').Append(N(j.Done)).Append(' ').Append(N(j.Pay)).Append(' ').Append(N(j.Line));
                if (j.Foe != null) jobs.Append(' ').Append(SaveText.Id(j.To, "system id"));   // a Hunt contract: one more word
                else if (j.To != null) jobs.Append(' ').Append(SaveText.Id(j.To, "system id")).Append(' ').Append(j.Aboard ? '1' : '0');   // a Deliver contract: two more words
            }
            var miss = Json.Obj().Add("done", Json.Of(done.ToString())).Add("p", Json.Of(Count(m.Progress, "mission progress")))
                .Add("c", Json.Of(jobs.ToString())).Add("cd", Json.Of(Count(m.ContractsDone, "contracts done"))).Add("tr", Json.Of(Track(m.Track))).Add("st", Json.Of(SaveText.Number(m.Step, 0, MissionsSave.MaxStep, "mission step")));
            if (m.Parts.Count > 0) miss.Add("parts", Json.Of(SaveBooks.Write(m.Parts, MissionsSave.MaxMissions, Parts)));   // optional: nothing handed in for a side one
            return miss;
        }

        const string Parts = "mission parts";

        public static MissionsSave Read(Json miss)
        {
            miss.Expect(JsonKind.Object);
            var m = new MissionsSave { Progress = Count(miss.Need("p").AsInt(), "mission progress"), ContractsDone = Count(miss.Need("cd").AsInt(), "contracts done"), Track = Track(miss.Need("tr").AsString()), Step = SaveText.Number(miss.Need("st").AsInt(), 0, MissionsSave.MaxStep, "mission step") };
            if (miss.Has("parts"))
            {
                m.Parts = SaveBooks.Read(miss.Need("parts").AsString(), MissionsSave.MaxMissions, Parts);
                foreach (var p in m.Parts)
                    if (p.N > SaveText.MaxSingle) throw new FormatException($"save: {Parts}: \"{p.Id}\" has {p.N} pieces, at most {SaveText.MaxSingle}");
            }
            var done = miss.Need("done").AsString();
            if (done.Length > 0)
                foreach (var id in done.Split(' '))
                {
                    if (m.Done.Count >= MissionsSave.MaxMissions) throw new FormatException($"save: more than {MissionsSave.MaxMissions} missions done");
                    if (m.Done.Contains(SaveText.Id(id, "mission id"))) throw new FormatException($"save: mission \"{id}\" is done twice");
                    m.Done.Add(id);
                }
            var jobs = miss.Need("c").AsString();
            if (jobs.Length > 0)
                foreach (var text in jobs.Split(','))
                {
                    if (m.Contracts.Count >= MissionsSave.MaxContracts) throw new FormatException($"save: more than {MissionsSave.MaxContracts} contracts");
                    var p = text.Split(' ');
                    if (p.Length < 5 || p.Length > 7) throw new FormatException($"save: contract \"{text}\" is not \"resource n done pay line\", \"foe n done pay line system\" or \"resource n done pay line system aboard\"");
                    if (p.Length == 6)
                    {
                        m.Contracts.Add(SavedJob.Hunt(SaveText.Id(p[0], "foe id"), Parse(p[1]), Parse(p[2]), Parse(p[3]), Parse(p[4]), SaveText.Id(p[5], "system id")));
                        continue;
                    }
                    if (p.Length == 7 && p[6] != "0" && p[6] != "1") throw new FormatException($"save: contract \"{text}\": aboard is \"{p[6]}\", must be 0 or 1");
                    m.Contracts.Add(new SavedJob(SaveText.Id(p[0], "resource id"), Parse(p[1]), Parse(p[2]), Parse(p[3]), Parse(p[4]), p.Length == 7 ? SaveText.Id(p[5], "system id") : null, p.Length == 7 && p[6] == "1"));
                }
            return m;
        }

        static string Track(string t)
        {
            if (t == "" || t == "m" || (t.Length == 2 && t[0] == 'c' && t[1] >= '0' && t[1] <= '7')) return t;
            if (t.Length > 2 && t[0] == 'b' && t[1] == ':') { SaveText.Id(t.Substring(2), "bounty id"); return t; }   // a named bounty
            if (t.Length > 2 && t[0] == 's' && t[1] == ':') { SaveText.Id(t.Substring(2), "side mission id"); return t; }   // a side mission
            throw new FormatException($"save: tracked order \"{t}\" is not m, c0 to c7, b:id, s:id or empty");
        }

        static int Count(int value, string what) => SaveText.Number(value, 0, SaveText.MaxSingle, what);

        static string N(int value) => Count(value, "contract number").ToString(CultureInfo.InvariantCulture);

        static int Parse(string text)
        {
            if (text.Length == 0 || text.Length > 10 || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) throw new FormatException($"save: \"{text}\" is not a whole number");
            return Count(n, "contract number");
        }
    }
}
