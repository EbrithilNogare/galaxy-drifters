using System;
using System.Collections.Generic;
using GD.Data;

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

        /// <summary>The letter of every module kind.</summary>
        public ModuleLetters Letters { get; }

        /// <param name="startSystem">The id of the system a new game starts in (the start kit's), written for a <see cref="SaveData.System"/> that was never set; none: such a save cannot be written.</param>
        /// <param name="startShip">The class of the start kit's ship, flown when the data no longer has the ship a save flies and no other is owned; none: such a save is refused.</param>
        public SaveRules(Func<string, ShipShape?> ships, ModuleLetters letters, Func<string> startSystem = null, Func<string> startShip = null) { this.ships = ships; Letters = letters; this.startSystem = startSystem; this.startShip = startShip; }

        /// <summary>The system a save without one is in: the start kit's, or "" when the rules know none.</summary>
        public string StartSystem => startSystem?.Invoke() ?? "";

        /// <summary>The start kit's ship class, or "" when the rules know none.</summary>
        public string StartShip => startShip?.Invoke() ?? "";

        public ShipShape? Ship(string id) => ships(id);
    }

    /// <summary>The letter each module kind has in a save (docs/design/12-save.md), from data/modules.json: A to Z, so at most 26 kinds, because lower case means turned. A letter is never changed and never given to another kind, also
    /// not after its kind is gone: old saves keep their meaning.</summary>
    public sealed class ModuleLetters
    {
        readonly Dictionary<char, (string Id, SlotKind Slot)> kinds = new Dictionary<char, (string, SlotKind)>();
        readonly Dictionary<string, char> letters = new Dictionary<string, char>();

        public ModuleLetters(IEnumerable<ModuleKind> modules)
        {
            foreach (var m in modules)
            {
                if (kinds.TryGetValue(m.Letter, out var other)) throw new DataException(new[] { $"modules.json: {m.Id} and {other.Id} have the same letter '{m.Letter}'" });
                kinds.Add(m.Letter, (m.Id, m.Kind));
                letters.Add(m.Id, m.Letter);
            }
        }

        public int Count => kinds.Count;

        /// <summary>The kind of an upper case letter.</summary>
        public bool Find(char letter, out string id, out SlotKind slot)
        {
            var known = kinds.TryGetValue(letter, out var kind);
            (id, slot) = kind;
            return known;
        }

        /// <summary>The upper case letter of a module id, or '\0' when there is no such kind.</summary>
        public char Of(string id) => id != null && letters.TryGetValue(id, out var c) ? c : '\0';
    }
}
