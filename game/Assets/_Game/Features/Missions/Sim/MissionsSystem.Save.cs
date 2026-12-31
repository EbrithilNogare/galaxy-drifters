using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The missions in the save (docs/design/12-save.md).</summary>
    public sealed partial class MissionsSystem
    {
        /// <summary>The save's missions: the main missions done, the pieces handed in for the current one, the contracts taken, how many were finished and what the HUD tracks. Offers are not saved: a loaded game gets new ones.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!orders.Has(player)) return;
            var o = orders.Get(player);
            var m = new MissionsSave { Done = new List<string>(o.MainDone), Progress = o.Progress, ContractsDone = o.ContractsDone, Track = o.Track ?? "", Step = o.Step };
            foreach (var j in o.Active) m.Contracts.Add(j.Hunts ? SavedJob.Hunt(j.Foe, j.N, j.Done, j.Pay, j.Line, j.FoeSystem) : new SavedJob(j.Resource, j.N, j.Done, j.Pay, j.Line, j.To, j.Aboard));
            if (into.Missions is { } before) GameSave.KeepUnknown(m.Done, before.Done, Ids().Contains, MissionsSave.MaxMissions);
            into.Missions = m;
        }

        /// <summary>Loads them made to fit today's data: an unknown resource is dropped (and a Hunt contract whose enemy the exchange does not pay for in that system), an unknown finished mission only stays in the save, progress and amounts stay inside what the order wants, at most <see cref="ContractTuning.Slots"/> contracts.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var o = Fresh();
            var m = from.Missions ?? new MissionsSave();
            var known = Ids();
            foreach (var id in m.Done) if (known.Contains(id) && !o.MainDone.Contains(id)) o.MainDone.Add(id);
            var current = MissionsFeature.Current(missions, o);
            o.Progress = current == null ? 0 : current.Kind == MainMission.Escape ? 0 : Math.Max(0, Math.Min(m.Progress, current.Loads ? 1 : current.N - 1));   // a delivery: 0 not loaded, 1 aboard
            o.Step = current == null ? 0 : Math.Max(0, Math.Min(m.Step, current.Steps.Length));   // past the chain's end (an old save's "done") = finished
            foreach (var j in m.Contracts)
            {
                if (o.Active.Count >= tuning.Slots || j.N < 1) continue;
                if (j.Foe != null)   // a Hunt contract: the exchange must still pay for that enemy there; all of them down, it waits for the hand-in
                {
                    if (tuning.Hunt?.In(j.To)?.Of(j.Foe) == null) continue;
                    o.Active.Add(new Job { Foe = j.Foe, FoeSystem = j.To, N = j.N, Done = Math.Max(0, Math.Min(j.Done, j.N)), Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line) });
                    continue;
                }
                if (!Known(j.Resource)) continue;
                if (j.To != null)   // a Deliver contract: its destination must still be one the exchange sends to; nothing is handed in a part at a time
                {
                    if (tuning.Deliver?.Route(j.To) == null) continue;
                    o.Active.Add(new Job { Resource = j.Resource, N = j.N, Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line), To = j.To, Aboard = j.Aboard });
                    continue;
                }
                o.Active.Add(new Job { Resource = j.Resource, N = j.N, Done = Math.Max(0, Math.Min(j.Done, j.N - 1)), Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line) });
            }
            o.ContractsDone = Math.Max(0, m.ContractsDone);
            o.Track = m.Track == "" ? null : m.Track;
            if (o.Track == MissionsFeature.Main ? current == null : o.Track != null && !(o.Track.Length > 1 && o.Track[0] == 'c' && Index(o.Track.Substring(1), o.Active.Count, out _)))
                o.Track = current != null ? MissionsFeature.Main : null;
            orders.Set(player, o);
            loaded.Add(player);
        }

        HashSet<string> Ids()
        {
            var ids = new HashSet<string>();
            foreach (var mission in data.Get(MainMission.Topic())) ids.Add(mission.Id);
            return ids;
        }

        bool Known(string resource)
        {
            foreach (var r in data.Get(Resource.Topic())) if (r.Id == resource) return true;
            return false;
        }
    }
}
