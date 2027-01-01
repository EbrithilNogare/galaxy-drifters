using System;
using GD.Core.Sim;

namespace GD.Features.Lab.Sim
{
    public sealed partial class LabRoom
    {
        /// <summary>The lab as a save keeps it (docs/design/12-save.md): whole units of gas, ids for what is queued and what runs; <paramref name="unixNow"/> is when it is saved.</summary>
        public LabSave Export(long unixNow)
        {
            var s = new LabSave { Cells = Cells, Parts = Parts, Zone = Plan.PlaceId[Place], Saved = unixNow };
            for (int g = 0; g < Plan.Gases; g++) { s.Collectors.Add(Level[g]); s.Gas.Add(Units(g)); }
            for (int m = 0; m < LabPlan.Machines; m++) s.Machines.Add(Machine(m));
            for (int i = 0; i < QueueCount; i++) s.Queue.Add(Plan.RecipeId[Queue[i]]);
            s.CraftLeft = QueueCount > 0 ? CraftLeft : 0;
            if (UpPart >= 0) { s.Upgrade = Plan.PartId(UpPart); s.UpgradeTo = UpTo; s.UpgradeLeft = UpLeft; }
            if (ResTopic >= 0) { s.Research = Plan.TopicId[ResTopic]; s.ResearchLeft = ResLeft; }
            for (int t = 0; t < Plan.Topics; t++)
            {
                if (Finished[t]) s.Done.Add(Plan.TopicId[t]);
                if (Owned[t]) (Plan.TopicFrom[t] == LabPlan.FromBook ? s.Books : s.Drops).Add(Plan.TopicId[t]);
            }
            return s;
        }

        /// <summary>Makes this lab what a save says, made to fit the data as it is today: a level over the highest is the highest, gas over the tank is the tank, a queue longer than the slots is cut, an id the data does not know
        /// is dropped, a time left is kept between one tick and the whole job. An empty save is a new lab, with its start gas. Does not run any time away: <see cref="Catch"/> does that.</summary>
        public void Load(LabSave s)
        {
            Start();
            for (int g = 0; g < Plan.Gases && g < s.Collectors.Count; g++) Level[g] = Math.Min(s.Collectors[g], Plan.CollectorLevels);
            for (int m = 0; m < LabPlan.Machines && m < s.Machines.Count; m++) Level[Plan.MachinePart(m)] = Math.Max(1, Math.Min(s.Machines[m], Plan.MachineLevels));
            // The save leaves the empty tanks at the end out: every tank of a saved lab holds what is listed, else nothing. Only a new lab (no levels, no gas) keeps the start gas.
            var saved = Math.Max(s.Collectors.Count, s.Gas.Count);
            for (int g = 0; g < Plan.Gases && g < saved; g++) Gas[g] = g < s.Gas.Count ? Math.Min(s.Gas[g] * LabPlan.Unit, Capacity(g)) : 0;
            Cells = Math.Min(s.Cells, CellCapacity);
            Parts = Math.Min(s.Parts, Plan.PartsMax);
            foreach (var id in s.Done) { var t = Plan.TopicOf(id); if (t >= 0) Finished[t] = true; }
            foreach (var id in s.Books) Own(id, LabPlan.FromBook);
            foreach (var id in s.Drops) Own(id, LabPlan.FromDrop);
            foreach (var id in s.Queue)
            {
                var r = Plan.RecipeOf(id);
                if (r >= 0 && QueueCount < Slots) Queue[QueueCount++] = r;
            }
            if (QueueCount > 0) CraftLeft = s.CraftLeft < 1 ? CraftTicks(Queue[0]) : Math.Min(s.CraftLeft, CraftTicks(Queue[0]));
            var part = Plan.PartOf(s.Upgrade);
            if (part >= 0 && Level[part] > 0 && s.UpgradeTo == Level[part] + 1 && s.UpgradeTo <= Plan.Top(part))
            {
                UpPart = part; UpTo = s.UpgradeTo;
                UpLeft = Math.Max(1, Math.Min(s.UpgradeLeft, UpgradeTicks(UpTo)));
            }
            var topic = Plan.TopicOf(s.Research);
            if (topic >= 0 && !Finished[topic])
            {
                ResTopic = topic;
                ResLeft = Math.Max(1, Math.Min(s.ResearchLeft, StudyTicks(topic)));
            }
            Place = Plan.PlaceOf(s.Zone);
        }

        void Own(string id, int from)
        {
            var t = Plan.TopicOf(id);
            if (t >= 0 && Plan.TopicFrom[t] == from && !Finished[t]) Owned[t] = true;
        }
    }
}
