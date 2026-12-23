namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        enum Spend { Done, Issued, Money, Blocked }

        /// <summary>Raises the lowest open collector that is under the wanted level: its lode, gas and the player's level must be there (the lab works anywhere, but the bot sits down to it at the station).
        /// A collector that is not open yet (Neon opens at level 8) is left alone.</summary>
        Spend LabWant(Want w)
        {
            if (w.Kind != "collectors") return Spend.Done;
            string pick = null;
            int low = int.MaxValue;
            foreach (var g in data.Gases)
            {
                v.Collectors.TryGetValue(g, out var level);
                if (level > 0 && level < w.Level && level < low) { low = level; pick = g; }
            }
            if (pick == null) return Spend.Done;
            var step = low - 1;
            v.Gas.TryGetValue(pick, out var gas);
            if (v.Upgrading || step >= data.UpLevel.Length || v.Level < data.UpLevel[step] || gas < data.UpGas[step]) return Spend.Blocked;
            if (v.Lode < data.UpLode[step]) return Spend.Money;
            if (!Try("up:" + pick + ":" + low)) return Spend.Blocked;
            Do("lab.upgrade:" + pick, 2);
            return Spend.Issued;
        }

        bool CollectorsPending()
        {
            foreach (var w in plan.Wants)
            {
                if (w.Kind != "collectors") continue;
                foreach (var g in data.Gases)
                {
                    v.Collectors.TryGetValue(g, out var level);
                    if (level > 0 && level < w.Level) return true;
                }
            }
            return false;
        }

        /// <summary>Studies the first topic that waits for it (a whole book, an alien drop); the lab refuses one the pilot is too low for.</summary>
        bool StudyStep()
        {
            if (v.Studying || v.Topics.Count == 0 || !Try("study:" + v.Topics[0] + ":" + v.Level)) return false;
            return Do("lab.study:" + v.Topics[0]);
        }

        /// <summary>The first fuel cell as soon as the tanks hold what it takes (the tutorial's lab job); later ones only while no collector upgrade waits for the gas.</summary>
        bool LabStep()
        {
            if (v.LabQueue > 0 || v.CellsCount + v.CellsQueued >= v.CellsMax) return false;
            v.Gas.TryGetValue("hydrogen", out var hydrogen);
            v.Gas.TryGetValue("helium", out var helium);
            if (hydrogen < data.CellHydrogen || helium < data.CellHelium) return false;
            if (Ms.Has("lab:job") && CollectorsPending()) return false;
            if (!Try("craft:" + v.CellsCount + ":" + hydrogen)) return false;
            craftSent = Now;
            return Do("lab.craft:cell");
        }
    }
}
