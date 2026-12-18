using System;
using GD.Core.Sim;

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

        /// <summary>Runs the time the game was closed (<paramref name="seconds"/>, already capped) and remembers what it brought for the Lab screen's line of news: <see cref="AwaySeconds"/>, the whole units each tank gained
        /// (<see cref="AwayGas"/>), the cells and parts made. Only for the screen: not saved, not in the hash, nothing of the rules reads it.</summary>
        public void Catch(long seconds)
        {
            if (seconds <= 0) return;
            AwayGas ??= new int[Plan.Gases];
            for (int g = 0; g < Plan.Gases; g++) AwayGas[g] = -Units(g);
            int cells = Cells, parts = Parts;
            Advance(seconds * Simulation.TickRate);
            for (int g = 0; g < Plan.Gases; g++) AwayGas[g] += Units(g);
            AwaySeconds = seconds; AwayCells = Math.Max(0, Cells - cells); AwayParts = Math.Max(0, Parts - parts);
        }

        /// <summary>The news of the time away is over: a new or loaded lab, or the player's first order since (the screen then shows the last thing finished or the refusal).</summary>
        public void ForgetAway()
        {
            AwaySeconds = 0; AwayCells = AwayParts = 0;
            if (AwayGas != null) Array.Clear(AwayGas, 0, AwayGas.Length);
        }

        /// <summary>True when the last time away brought at least one whole unit of gas, a cell or a part (the screen's line of news says it only then).</summary>
        public bool AwayNews
        {
            get
            {
                if (AwaySeconds <= 0) return false;
                if (AwayCells > 0 || AwayParts > 0) return true;
                if (AwayGas != null) foreach (var g in AwayGas) if (g > 0) return true;
                return false;
            }
        }

        /// <summary>What the last time away brought (<see cref="Catch"/>): its seconds (0: none yet), the units gained per gas, the cells and parts made. The screen's, never the rules'.</summary>
        public long AwaySeconds;
        public int[] AwayGas;
        public int AwayCells, AwayParts;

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
