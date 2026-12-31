using System;
using System.Globalization;
using GD.Core.Sim;

namespace GD.Features.Lab.Sim
{
    /// <summary>The player's orders to the lab (LabFeature names them): each is checked as a whole, then done as a whole; a refusal changes nothing, says why in <see cref="Message"/> in the game's plain voice and counts in <see cref="Refused"/>.</summary>
    public sealed partial class LabRoom
    {
        /// <summary>The refusal while the ship is in a fight.</summary>
        public const string InFight = "Not during a fight.", QueueFull = "The queue is full.";

        /// <summary>Why an upgrade is refused when the player has too little Antimatter.</summary>
        public const string NoAntimatter = "Not enough Antimatter.";

        /// <summary><see cref="Run(string, int, ref Wallet, ref Antimatter, bool)"/> for a player who has no Antimatter.</summary>
        public void Run(string type, int rank, ref Wallet wallet, bool fighting = false)
        {
            Antimatter none = default;
            Run(type, rank, ref wallet, ref none, fighting);
        }

        /// <summary>Runs one command of the lab (<paramref name="type"/> is <c>lab.verb:argument</c>). <paramref name="rank"/> is the player's level, <paramref name="wallet"/> the lode and <paramref name="premium"/> the Antimatter an upgrade is paid from.
        /// The lab works anywhere except in a fight (decisions 2026-12-13): while <paramref name="fighting"/>, the player's orders (upgrade, craft, unqueue, study) are refused; what already runs goes on.</summary>
        public void Run(string type, int rank, ref Wallet wallet, ref Antimatter premium, bool fighting = false)
        {
            string no;
            if (Is(type, LabFeature.Upgrade, out _) || Is(type, LabFeature.Craft, out _) || Is(type, LabFeature.Unqueue, out _) || Is(type, LabFeature.Study, out _)) ForgetAway();   // the player is back at work: the news of the time away is over
            if (fighting && (Is(type, LabFeature.Upgrade, out _) || Is(type, LabFeature.Craft, out _) || Is(type, LabFeature.Unqueue, out _) || Is(type, LabFeature.Study, out _))) no = InFight;
            else if (Is(type, LabFeature.Upgrade, out var arg)) no = Upgrade(arg, rank, ref wallet, ref premium);
            else if (Is(type, LabFeature.Craft, out arg)) no = Craft(arg, rank);
            else if (Is(type, LabFeature.Unqueue, out arg)) no = Unqueue(arg);
            else if (Is(type, LabFeature.Study, out arg)) no = Study(arg, rank);
            else if (Is(type, LabFeature.Book, out arg)) no = Give(arg, LabPlan.FromBook, "That is not a book of ours.");
            else if (Is(type, LabFeature.Drop, out arg)) no = Give(arg, LabPlan.FromDrop, "That is not a drop we study.");
            else if (Is(type, LabFeature.Away, out arg)) no = Away(arg);
            else if (Is(type, LabFeature.Fill, out arg)) { for (int g = 0; g < Plan.Gases; g++) Gas[g] = Math.Max(Gas[g], Capacity(g)); no = null; }
            else return;   // not a command of the lab (a name that only starts like one)
            if (no == null) { Message = null; Version++; }
            else { Message = no; Refused++; }
        }

        static bool Is(string type, string name, out string arg)
        {
            arg = null;
            if (type.Length <= name.Length + 1 || type[name.Length] != ':' || string.CompareOrdinal(type, 0, name, 0, name.Length) != 0) return false;
            arg = type.Substring(name.Length + 1);
            return true;
        }

        string Needs(int level) => "Needs level " + level.ToString(CultureInfo.InvariantCulture) + ".";

        string NotEnough(int gas) => "Not enough " + Plan.GasName[gas].ToLowerInvariant() + ".";

        /// <summary>Why this part cannot be upgraded now, or null when it can: the one rule for the order and for the screen's key.</summary>
        public string NoUpgrade(int part, int rank, in Wallet wallet, in Antimatter premium)
        {
            if (part < 0) return "The lab has nothing called that.";
            if (UpPart >= 0) return "Another upgrade is running.";
            if (Level[part] == 0) return Plan.PartName(part) + " is not open yet.";
            var to = Level[part] + 1;
            if (to > Plan.Top(part)) return "It is at its top level.";
            var step = to - 2;
            if (rank < Plan.UpLevel[step]) return Needs(Plan.UpLevel[step]);
            var gas = Plan.UpgradeGas(part);
            if (Gas[gas] < Plan.UpGas[step] * LabPlan.Unit) return NotEnough(gas);
            if (premium.Amount < Plan.UpAntimatter[step]) return NoAntimatter;
            return wallet.Free < Plan.UpLode[step] ? "Not enough Lode." : null;
        }

        string Upgrade(string id, int rank, ref Wallet wallet, ref Antimatter premium)
        {
            var part = Plan.PartOf(id);
            var no = NoUpgrade(part, rank, wallet, premium);
            if (no != null) return no;
            int to = Level[part] + 1, step = to - 2, gas = Plan.UpgradeGas(part);
            wallet.TryPay(Plan.UpLode[step]);
            premium.Amount -= Plan.UpAntimatter[step];
            Gas[gas] -= Plan.UpGas[step] * LabPlan.Unit;
            UpPart = part; UpTo = to; UpLeft = UpgradeTicks(to);
            return null;
        }

        /// <summary>Why this recipe cannot be queued now, or null when it can: the one rule for the order and for the screen's key.</summary>
        public string NoCraft(int r, int rank)
        {
            if (r < 0) return "The crafter cannot make that.";
            if (rank < Plan.RecipeLevel[r]) return Needs(Plan.RecipeLevel[r]);
            if (QueueCount >= Slots) return QueueFull;
            if (Plan.Makes[r] == LabPlan.MakesCell && Cells + Queued(LabPlan.MakesCell) >= CellCapacity) return "The cell store is full.";
            if (Plan.Makes[r] == LabPlan.MakesParts && Parts + Queued(LabPlan.MakesParts) >= Plan.PartsMax) return "The racks are full.";
            for (int g = 0; g < Plan.Gases; g++)
                if (Gas[g] < Plan.Cost[r][g] * LabPlan.Unit) return NotEnough(g);
            return null;
        }

        string Craft(string id, int rank)
        {
            var r = Plan.RecipeOf(id);
            var no = NoCraft(r, rank);
            if (no != null) return no;
            for (int g = 0; g < Plan.Gases; g++) Gas[g] -= Plan.Cost[r][g] * LabPlan.Unit;
            Queue[QueueCount++] = r;
            if (QueueCount == 1) CraftLeft = CraftTicks(r);
            return null;
        }

        /// <summary>Takes a job out (0 is the one crafting: its progress is lost) and gives its gas back, as much as the tank holds.</summary>
        string Unqueue(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index >= QueueCount) return "There is no such job.";
            var recipe = Queue[index];
            for (int g = 0; g < Plan.Gases; g++)
            {
                var back = Gas[g] + Plan.Cost[recipe][g] * LabPlan.Unit;
                Gas[g] = Math.Min(back, Math.Max(Gas[g], Capacity(g)));
            }
            QueueCount--;
            Array.Copy(Queue, index + 1, Queue, index, QueueCount - index);
            if (index == 0) CraftLeft = QueueCount > 0 ? CraftTicks(Queue[0]) : 0;
            return null;
        }

        string Study(string id, int rank)
        {
            var t = Plan.TopicOf(id);
            if (t < 0) return "The lab knows no such topic.";
            if (ResTopic >= 0) return "Another topic is being studied.";
            if (Finished[t]) return "You know that already.";
            if (rank < Plan.TopicLevel[t]) return Needs(Plan.TopicLevel[t]);
            if (Short(t)) return "Needs the " + LowerFirst(Plan.PartName(Plan.TopicNeeds[t])) + " at level " + Plan.TopicNeedsLevel[t].ToString(CultureInfo.InvariantCulture) + ".";
            if (Plan.TopicFrom[t] == LabPlan.FromBook && !Owned[t]) return "Find all the pieces of its book first.";
            if (Plan.TopicFrom[t] == LabPlan.FromDrop && !Owned[t]) return "You need one of its drops first.";
            Owned[t] = false;   // the book or the drop is used up (a topic of the lab itself owns nothing)
            ResTopic = t; ResLeft = StudyTicks(t);
            return null;
        }

        /// <summary>The part this topic needs has not reached its level yet.</summary>
        public bool Short(int topic) => Plan.TopicNeeds[topic] >= 0 && Level[Plan.TopicNeeds[topic]] < Plan.TopicNeedsLevel[topic];

        static string LowerFirst(string s) => char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>A book or a drop arrives (the alien stations will send it, M8; nothing in the game does yet).</summary>
        string Give(string id, int from, string notThat)
        {
            var t = Plan.TopicOf(id);
            if (t < 0 || Plan.TopicFrom[t] != from) return notThat;
            if (Finished[t]) return "You know that already.";
            Owned[t] = true;
            return null;
        }

        /// <summary>The game was closed for this many seconds: the lab worked for them, but not past <see cref="OfflineHours"/> hours.</summary>
        string Away(string text)
        {
            if (text.Length > 10 || !long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)) return "That is not a time.";
            Catch(Math.Min(seconds, OfflineHours * 3600L));
            return null;
        }
    }
}
