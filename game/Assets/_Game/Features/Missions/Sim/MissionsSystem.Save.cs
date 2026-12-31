using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The missions in the save (docs/design/12-save.md).</summary>
    public sealed partial class MissionsSystem
    {
        /// <summary>The save's missions: the missions done, the pieces handed in for the current main one and for side collects, the contracts taken, how many were finished and what the HUD tracks. Offers are not saved: a loaded game gets new ones.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!orders.Has(player)) return;
            var o = orders.Get(player);
            var m = new MissionsSave { Done = new List<string>(o.MainDone), Progress = o.Progress, ContractsDone = o.ContractsDone, Track = o.Track ?? "", Step = o.Step };
            m.Done.AddRange(o.SideDone);   // one list in the save: which of them are side missions is the data's to say
            m.Parts.AddRange(o.Parts);
            foreach (var j in o.Active) m.Contracts.Add(j.Hunts ? SavedJob.Hunt(j.Foe, j.N, j.Done, j.Pay, j.Line, j.FoeSystem) : new SavedJob(j.Resource, j.N, j.Done, j.Pay, j.Line, j.To, j.Aboard));
            if (into.Missions is { } before)
            {
                var known = Ids();
                GameSave.KeepUnknown(m.Done, before.Done, known.Contains, MissionsSave.MaxMissions);
                foreach (var p in before.Parts)
                    if (m.Parts.Count < MissionsSave.MaxMissions && !known.Contains(p.Id)) m.Parts.Add(p);
            }
            into.Missions = m;
            if (logs.Has(player)) into.Bounties = new BountiesSave { Taken = new List<string>(logs.Get(player).Taken), Won = new List<string>(logs.Get(player).Won) };
        }

        /// <summary>Loads them made to fit today's data: an unknown resource is dropped (and a Hunt contract whose enemy the exchange does not pay for in that system), an unknown finished mission only stays in the save, progress and amounts stay inside what the order wants, at most <see cref="ContractTuning.Slots"/> contracts.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var o = Fresh();
            var m = from.Missions ?? new MissionsSave();
            var known = Ids();
            foreach (var id in m.Done)
                if (known.Contains(id) && !MissionsFeature.Done(o, id)) (IsSide(id) ? o.SideDone : o.MainDone).Add(id);
            foreach (var p in m.Parts) LoadPart(p, ref o);
            var current = MissionsFeature.Current(missions, o);
            o.Progress = current == null ? 0 : current.Kind == MainMission.Escape ? 0 : Math.Max(0, Math.Min(m.Progress, current.Loads ? 1 : current.N - 1));   // a delivery: 0 not loaded, 1 aboard
            o.Step = current == null ? 0 : Math.Max(0, Math.Min(m.Step, current.Steps.Length));   // past the chain's end (an old save's "done") = finished
            string track = m.Track;   // "c1" is the second contract of the save: one before it that is left out moves it down, and left out itself it is tracked no more
            for (int k = 0; k < m.Contracts.Count; k++)
            {
                var tracked = m.Track == MissionsFeature.Contract(k);
                if (tracked) track = null;
                if (o.Active.Count >= tuning.Slots || !Fits(m.Contracts[k], out var job)) continue;
                if (tracked) track = MissionsFeature.Contract(o.Active.Count);
                o.Active.Add(job);
            }
            o.ContractsDone = Math.Max(0, m.ContractsDone);
            o.Track = track == null ? "" : track == "" ? null : track;   // "" is no order at all: the main mission takes its place below
            LoadBounties(player, from);
            LoadFallen(sim, player, from);
            if (MissionsFeature.BountyId(o.Track) is { } bounty ? !Has(player, bounty) || Posted(sim, bounty) == null
                : MissionsFeature.SideId(o.Track) is { } side ? MissionsFeature.Side(missions, o, side) == null
                : o.Track == MissionsFeature.Main ? current == null : o.Track != null && !(o.Track.Length > 1 && o.Track[0] == 'c' && Index(o.Track.Substring(1), o.Active.Count, out _)))
                o.Track = current != null ? MissionsFeature.Main : null;
            orders.Set(player, o);
            loaded.Add(player);
        }

        /// <summary>A contract of the save as today's data knows it; false when it names something that is gone.</summary>
        bool Fits(in SavedJob j, out Job job)
        {
            job = new Job { N = j.N, Pay = Math.Max(0, j.Pay), Line = Math.Max(0, j.Line) };
            if (j.N < 1) return false;
            if (j.Foe != null)   // a Hunt contract: the exchange must still pay for that enemy there; all of them down, it waits for the hand-in
            {
                job.Foe = j.Foe; job.FoeSystem = j.To; job.Done = Math.Max(0, Math.Min(j.Done, j.N));
                return tuning.Hunt?.In(j.To)?.Of(j.Foe) != null;
            }
            job.Resource = j.Resource;
            if (j.To != null)   // a Deliver contract: its destination must still be one the exchange sends to; nothing is handed in a part at a time
            {
                job.To = j.To; job.Aboard = j.Aboard;
                return Known(j.Resource) && tuning.Deliver?.Route(j.To) != null;
            }
            job.Done = Math.Max(0, Math.Min(j.Done, j.N - 1));
            return Known(j.Resource);
        }

        /// <summary>The pieces of a side collect that is not done, inside what it still wants; of any other mission there are none (an unknown one stays in the save only).</summary>
        void LoadPart(SavedFind part, ref Orders o)
        {
            foreach (var m in missions)
            {
                if (m.Id != part.Id || !m.Side || m.Kind != MainMission.Collect || MissionsFeature.Done(o, m.Id)) continue;
                var have = (int)Math.Min(part.N, m.N - 1);
                if (have > 0) o.Parts.Add(new SavedFind(m.Id, have));
            }
        }

        bool IsSide(string mission)
        {
            foreach (var m in missions) if (m.Id == mission) return m.Side;
            return false;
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
