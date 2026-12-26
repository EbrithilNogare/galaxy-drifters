using System;

namespace GD.Core.Sim
{
    /// <summary>Where a module sits: in the inner grid, in an engine slot under it, or in a laser slot outside.</summary>
    public enum SlotKind { Inner, Engine, Outer }

    /// <summary>The grid of a ship class (data/ships.json): what the save needs to know whether a cell exists.
    /// Cells are numbered inner first (floor × w × h + row × w + column), then the engine slots, then the laser slots.</summary>
    public readonly struct ShipShape
    {
        public readonly int Floors, W, H, Engines, Outer;

        public ShipShape(int floors, int w, int h, int engines, int outer)
        {
            Floors = floors; W = w; H = h; Engines = engines; Outer = outer;
        }

        public int Inner => Floors * W * H;

        /// <summary>Does a module of this slot kind fit the cell of this ship?</summary>
        public bool Has(SlotKind slot, int cell)
        {
            switch (slot)
            {
                case SlotKind.Inner: return cell >= 0 && cell < Inner;
                case SlotKind.Engine: return cell >= Inner && cell < Inner + Engines;
                default: return cell >= Inner + Engines && cell < Inner + Engines + Outer;
            }
        }
    }

    /// <summary>What the save reader must ask the game's data: the grid of a ship class by id, or null when there is no such class.
    /// The ship data lives in design/gdd-data.js until its topic moves to data/; the feature that owns ships then supplies this.</summary>
    public sealed class SaveRules
    {
        readonly Func<string, ShipShape?> ships;
        readonly Func<string> startSystem, startShip;

        /// <param name="startSystem">The id of the system a new game starts in (the start kit's), written for a <see cref="SaveData.System"/> that was never set; none: such a save cannot be written.</param>
        /// <param name="startShip">The class of the start kit's ship, flown when the data no longer has the ship a save flies and no other is owned; none: such a save is refused.</param>
        public SaveRules(Func<string, ShipShape?> ships, Func<string> startSystem = null, Func<string> startShip = null) { this.ships = ships; this.startSystem = startSystem; this.startShip = startShip; }

        /// <summary>The system a save without one is in: the start kit's, or "" when the rules know none.</summary>
        public string StartSystem => startSystem?.Invoke() ?? "";

        /// <summary>The start kit's ship class, or "" when the rules know none.</summary>
        public string StartShip => startShip?.Invoke() ?? "";

        public ShipShape? Ship(string id) => ships(id);
    }

    /// <summary>The module kinds and the letter each has in a save (docs/design/12-save.md): A, B, C... in the order of design/gdd-data.js →
    /// modules. A letter is never reused: a new kind gets the next one, and a renamed kind keeps its letter, so old saves keep their meaning.
    /// TODO(modules-data): this table is a copy of ids and slots until modules move to data/; then the letter becomes a field there.</summary>
    public static class ModuleKinds
    {
        public const int Count = 18;

        public static bool Find(char letter, out string id, out SlotKind slot)
        {
            slot = SlotKind.Inner;
            switch (letter)
            {
                case 'A': id = "shield"; return true;
                case 'B': id = "generator"; return true;
                case 'C': id = "cargo"; return true;
                case 'D': id = "repair"; return true;
                case 'E': id = "pickup"; return true;
                case 'F': id = "laser"; slot = SlotKind.Outer; return true;
                case 'G': id = "heavy"; slot = SlotKind.Outer; return true;
                case 'H': id = "thruster"; slot = SlotKind.Engine; return true;
                case 'I': id = "cloak"; return true;
                case 'J': id = "robot"; return true;
                case 'K': id = "shard"; slot = SlotKind.Outer; return true;
                case 'L': id = "prism"; return true;
                case 'M': id = "spinner"; return true;
                case 'N': id = "silkcargo"; return true;
                case 'O': id = "lightless"; return true;
                case 'P': id = "budding"; return true;
                case 'Q': id = "vault"; return true;
                case 'R': id = "ledger"; return true;
                default: id = null; return false;
            }
        }

        /// <summary>The upper case letter of a module id, or '\0' when there is no such kind.</summary>
        public static char LetterOf(string id)
        {
            for (char c = 'A'; c < 'A' + Count; c++)
                if (Find(c, out var known, out _) && known == id) return c;
            return '\0';
        }
    }
}
