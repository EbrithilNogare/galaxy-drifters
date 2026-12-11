using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The Research tab: the topics with where each comes from and how long it takes, its state (done, running, needs a book, needs a drop, behind another topic, needs a player level, ready) and Start (<see cref="LabFeature.Study"/>),
    /// then the research desk's upgrade. One topic runs at a time; the Sim says why a press was refused.</summary>
    public sealed partial class LabScreen
    {
        int ResearchTab(LabRoom room, Transform parent)
        {
            var plan = room.Plan;
            var y = 0;
            for (var t = 0; t < plan.Topics; t++) y += TopicCard(room, parent, y, t) + 4;
            y += Header(parent, y, "Upgrade, paid in " + LabPlan.MachineGas);
            y += UpgradeCard(room, parent, y, plan.PartOf("desk")) + 4;
            return y;
        }

        /// <summary>Why a topic cannot start, or null when it can.</summary>
        string Blocked(LabRoom room, int t)
        {
            var plan = room.Plan;
            if (room.Finished[t]) return "Done";
            if (PlayerLevel() < plan.TopicLevel[t]) return "Needs level " + plan.TopicLevel[t];
            var before = plan.TopicAfter[t];
            if (before >= 0 && !room.Finished[before]) return "Finish " + plan.TopicName[before] + " first";
            if (plan.TopicFrom[t] == LabPlan.FromBook && !room.Owned[t]) return "Needs a book";
            if (plan.TopicFrom[t] == LabPlan.FromDrop && !room.Owned[t]) return "Needs a drop";
            return null;
        }

        int TopicCard(LabRoom room, Transform parent, int y, int t)
        {
            var plan = room.Plan;
            int bw = big ? 110 : 64, height = Mathf.Max(3 * Line + 10, btn + 8);
            var card = Card(parent, y, height, false);
            var from = plan.TopicFrom[t] == LabPlan.FromBook ? "A book from an alien station" : plan.TopicFrom[t] == LabPlan.FromDrop ? "An alien drop" : "Studied in the lab";
            Txt(card.transform, plan.TopicName[t], 8, 5, Palette.White);
            Txt(card.transform, from + ", " + LabText.Time(room.StudyTicks(t)), 8, 5 + Line, Palette.Dim);
            var no = Blocked(room, t);
            var state = Txt(card.transform, no ?? "Ready", 8, 5 + 2 * Line, no == null ? Palette.Good : no == "Done" ? Palette.Good : Palette.Bad);
            if (room.ResTopic == t) live.Add(r => { if (r.ResTopic == t) { state.Color = Palette.Chosen; state.Text = "Running, " + LabText.Time(r.ResLeft) + " left"; } });
            if (no == "Done") return height;
            var start = Kit.Button(card.transform, rw - bw - 6, (height - btn) / 2, bw, btn, "Start", () => Send(LabFeature.StudyOf(plan.TopicId[t])), z);
            start.Interactable = no == null && room.ResTopic != t;
            return height;
        }
    }
}
