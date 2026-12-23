using System.Collections.Generic;

namespace GD.Features.Map.Sim
{
    /// <summary>What a system's card says of its enemies. Pure words from data (the foes the game says live there, data/starmap.json rule).</summary>
    public static class SystemFacts
    {
        /// <summary>The enemies of a system in a few words: the three strongest kinds with how many (<see cref="MapTuning.FoeNames"/> is strongest first) and "+n more" for the rest, as "1 Wakeful hunter, 3 kiters, 5 raiders".
        /// A foe the table does not name is not counted, nor one whose ships stand for other players (<see cref="MapTuning.OtherPlayers"/>). "" when there is none.</summary>
        public static string Danger(IReadOnlyList<string> foeIds, MapTuning tune, int kinds = 3)
        {
            var text = "";
            var shown = 0;
            var counted = 0;
            string first = null;
            foreach (var w in tune.FoeNames)
            {
                if (tune.IsOtherPlayer(w.Id)) continue;
                var n = 0;
                foreach (var id in foeIds) if (id == w.Id) n++;
                if (n == 0) continue;
                counted += n;
                if (shown >= kinds) continue;
                var name = w.Text;
                var space = name.IndexOf(' ');
                if (first == null) first = space > 0 ? name.Substring(0, space + 1) : "";
                else if (first.Length > 0 && name.StartsWith(first, System.StringComparison.Ordinal)) name = name.Substring(first.Length);   // "Wakeful" once
                text += (shown > 0 ? ", " : "") + n + " " + name + (n == 1 ? "" : "s");
                shown++;
                counted -= n;
            }
            return counted > 0 && text.Length > 0 ? text + " +" + counted + " more" : text;
        }

        /// <summary>The enemies in two words, as "4 Wakeful": how many and the name they share, "4 enemies" when they share none; "" when there is none.</summary>
        public static string Who(IReadOnlyList<string> foeIds, MapTuning tune)
        {
            var n = Count(foeIds, tune);
            if (n == 0) return "";
            string shared = null;
            foreach (var w in tune.FoeNames)
            {
                if (tune.IsOtherPlayer(w.Id)) continue;
                var here = false;
                foreach (var id in foeIds) here |= id == w.Id;
                if (!here) continue;
                var space = w.Text.IndexOf(' ');
                var first = space > 0 ? w.Text.Substring(0, space) : w.Text;
                if (shared == null) shared = first; else if (shared != first) shared = "";
            }
            return n + " " + (shared.Length > 0 && shared != "The" ? shared : n == 1 ? "enemy" : "enemies");
        }

        /// <summary>How many ships of the foes <see cref="Danger"/> counts live there.</summary>
        public static int Count(IReadOnlyList<string> foeIds, MapTuning tune)
        {
            var n = 0;
            foreach (var id in foeIds) foreach (var w in tune.FoeNames) if (w.Id == id && !tune.IsOtherPlayer(id)) { n++; break; }
            return n;
        }
    }
}
