using System;
using System.Collections.Generic;
using System.Text;

namespace GD.Core.Sim
{
    /// <summary>A save that names a ship class this version does not know (docs/design/12-save.md → Loading): the ship and its fitting are kept aside as they were read and written back,
    /// everything else loads, and <see cref="SaveData.Notes"/> says so. When that ship was the one flown, another one is flown, so the game starts with a ship that can move.</summary>
    static class SaveShips
    {
        /// <summary>The most ships and the most fittings kept aside (the game has 11 classes), and the longest fitting kept: every cell a save can name, 4 characters each.</summary>
        public const int Most = 16, LongestFit = 4 * 36 * 36;

        public static void Keep(SaveData d, OwnedShip ship, string where)
        {
            if (d.KeptShips.Count >= Most) throw new FormatException($"save: {where}: more than {Most} ships of unknown classes");
            d.KeptShips.Add(ship);
            Note(d, ship.Id);
        }

        /// <summary>The fitting stays unread (its grid is unknown, its module letters may be too); only its form and length are checked.</summary>
        public static void Keep(SaveData d, string ship, string fit, string where)
        {
            if (d.KeptSetups.Count >= Most) throw new FormatException($"save: {where}: more than {Most} fittings of unknown ship classes");
            if (fit.Length > LongestFit || fit.Length % 4 != 0) throw new FormatException($"save: {where}: a fitting has 4 characters per module and at most {LongestFit}, this one has {fit.Length}");
            var cells = new HashSet<string>();
            for (int i = 0; i < fit.Length; i += 4)
                if (!Letter(fit[i]) || fit[i + 1] < '1' || fit[i + 1] > '0' + SaveText.MaxMark || !Digit(fit[i + 2]) || !Digit(fit[i + 3]) || !cells.Add(fit.Substring(i + 2, 2)))
                    throw new FormatException($"save: {where}: the module at character {i + 1} is not a letter, a mark and a cell of its own");
            d.KeptSetups.Add(new KeptSetup(ship, fit));
            Note(d, ship);
        }

        static bool Letter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        static bool Digit(char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z');

        static void Note(SaveData d, string id)
        {
            var note = $"ship class \"{id}\" is unknown to this version: its ship and fitting are kept aside";
            if (!d.Notes.Contains(note)) d.Notes.Add(note);
        }

        /// <summary>A kept fitting as it is written: without the modules whose copies are no longer owned (sold while the ship was kept aside), because the version that knows the ship
        /// refuses a save that uses more copies than it owns. A module letter this version does not know stays.</summary>
        public static string StillOwned(string fit, List<Stocked> stock, ModuleLetters letters)
        {
            var text = new StringBuilder(fit.Length);
            var used = new Dictionary<string, int>();
            for (int i = 0; i + 4 <= fit.Length; i += 4)
            {
                if (letters.Find(char.ToUpperInvariant(fit[i]), out var module, out _))
                {
                    var mark = fit[i + 1] - '0';
                    used.TryGetValue(module + mark, out var n);
                    used[module + mark] = ++n;
                    if (!stock.Exists(s => s.Module == module && s.Mark == mark && s.Count >= n)) continue;
                }
                text.Append(fit, i, 4);
            }
            return text.ToString();
        }

        /// <summary>Of the ships owned with a hull the last one with an engine fitted, else the last one, else the start kit's (a new one has no HP yet: the ship flown with 0 gets full HP).</summary>
        public static void FlyAnother(SaveData d, SaveRules rules)
        {
            var gone = d.Flying;
            var ship = d.Ships.FindLast(s => s.Hp > 0 && HasEngine(d, s.Id, rules.Letters)) ?? d.Ships.FindLast(s => s.Hp > 0) ?? d.Ships.Find(s => s.Id == rules.StartShip);
            if (ship == null) d.Ships.Add(ship = new OwnedShip { Id = rules.StartShip });
            d.Flying = ship.Id;
            FitEngine(d, ship.Id, rules.Ship(ship.Id).Value, rules.Letters);
            d.Notes.Add($"the ship flown, \"{gone}\", is unknown: flying \"{ship.Id}\"");
        }

        static bool IsEngine(string module, ModuleLetters letters) => letters.Find(letters.Of(module), out _, out var slot) && slot == SlotKind.Engine;

        static bool HasEngine(SaveData d, string ship, ModuleLetters letters) => d.Setups.Find(s => s.Ship == ship)?.Fitting.Exists(p => IsEngine(p.Module, letters)) == true;

        /// <summary>A ship with no engine cannot move: only then the lowest mark owned goes into its first engine slot (none owned: the fitting feature gives one, the player fits it).</summary>
        static void FitEngine(SaveData d, string ship, in ShipShape shape, ModuleLetters letters)
        {
            if (shape.Engines == 0 || HasEngine(d, ship, letters)) return;
            var best = default(Stocked);
            foreach (var s in d.Stock)
                if (IsEngine(s.Module, letters) && (best.Module == null || s.Mark < best.Mark)) best = s;
            if (best.Module == null) return;
            var setup = d.Setups.Find(s => s.Ship == ship);
            if (setup == null) d.Setups.Add(setup = new ShipSetup { Ship = ship });
            setup.Fitting.Add(new Placed(best.Module, best.Mark, shape.Inner));
        }

        /// <summary>The second a lost ship is whole again, checked on the way in and out: a unix second, on a ship with HP 0.</summary>
        internal static long Back(long second, int hp) =>
            second > 0 && second <= 99_999_999_999 && hp == 0 ? second : throw new FormatException("save: ships.back must be a unix second, on a ship with hp 0");

        internal static long Back(string text, int hp) =>
            long.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var second) && text == second.ToString(System.Globalization.CultureInfo.InvariantCulture)
                ? Back(second, hp) : throw new FormatException("save: ships.back must be a unix second, on a ship with hp 0");
    }
}
