using System;

namespace GD.Features.Lab.Sim
{
    public sealed partial class LabRoom
    {
        /// <summary>Moves the lab forward by <paramref name="ticks"/> ticks: the live game calls it with 1 every tick, the catch-up for the time the game was closed calls it with thousands. It goes in segments up to the next
        /// thing that changes how the lab works (a craft, an upgrade or a research finishing: the rates, the levels and the job that runs change there), so a long catch-up costs a few steps, and the result is exactly what that
        /// many single ticks give. A tank that fills needs no segment of its own: the gas clamps at the tank's size, and clamping once after n ticks equals clamping n times when the rate does not change in between.
        /// Several things finishing in the same tick are handled in a fixed order: craft, upgrade, research. Allocates nothing unless something finishes (a note text).</summary>
        public void Advance(long ticks)
        {
            while (ticks > 0)
            {
                var step = ticks;
                if (QueueCount > 0 && CraftLeft < step) step = CraftLeft;
                if (UpPart >= 0 && UpLeft < step) step = UpLeft;
                if (ResTopic >= 0 && ResLeft < step) step = ResLeft;
                for (int g = 0; g < Plan.Gases; g++)
                {
                    if (Level[g] == 0) continue;
                    var cap = Capacity(g);
                    if (Gas[g] >= cap) { Gas[g] = cap; continue; }
                    var next = Gas[g] + Gain(g) * step;
                    Gas[g] = next < cap ? next : cap;
                }
                ticks -= step;
                if (QueueCount > 0 && (CraftLeft -= (int)step) <= 0) FinishCraft();
                if (UpPart >= 0 && (UpLeft -= (int)step) <= 0) FinishUpgrade();
                if (ResTopic >= 0 && (ResLeft -= (int)step) <= 0) FinishResearch();
            }
        }

        /// <summary>The player reached a level: a collector that opens at it (or lower) appears at level 1, free.</summary>
        public void Open(int playerLevel)
        {
            for (int g = 0; g < Plan.Gases; g++)
            {
                if (Level[g] != 0 || Plan.Opens[g] > playerLevel) continue;
                Level[g] = 1;
                Finish(Plan.GasName[g] + " collector is open.");
            }
        }

        void FinishCraft()
        {
            var recipe = Queue[0];
            QueueCount--;
            Array.Copy(Queue, 1, Queue, 0, QueueCount);
            if (Plan.Makes[recipe] == LabPlan.MakesCell) { if (Cells < CellCapacity) Cells++; }
            else if (Parts < Plan.PartsMax) Parts++;
            CraftLeft = QueueCount > 0 ? CraftTicks(Queue[0]) : 0;
            Finish(Plan.RecipeName[recipe] + " crafted.");
        }

        void FinishUpgrade()
        {
            Level[UpPart] = UpTo;
            var text = Plan.PartName(UpPart) + " is now level " + UpTo + ".";
            UpPart = -1; UpTo = 0; UpLeft = 0;
            Finish(text);
        }

        void FinishResearch()
        {
            Finished[ResTopic] = true;
            GatherPercent += Plan.TopicGather[ResTopic];
            var text = Plan.TopicName[ResTopic] + " is done.";
            ResTopic = -1; ResLeft = 0;
            Finish(text);
        }

        void Finish(string text)
        {
            Done = text;
            DoneCount++;
            Version++;
        }
    }
}
