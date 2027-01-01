using System.Collections.Generic;

namespace GD.Core.Sim
{
    /// <summary>One module placed in a ship: its kind (a module id), mark 1 to 4, the cell of its anchor (see <see cref="ShipShape"/>) and whether
    /// it is turned. A module bigger than one cell (a Shield, Generator or Cargo from M2 up) takes more cells; the save keeps only the anchor,
    /// the fitting feature checks the footprint.</summary>
    public readonly struct Placed
    {
        public readonly string Module;
        public readonly int Mark, Cell;
        public readonly bool Turned;

        public Placed(string module, int mark, int cell, bool turned = false)
        {
            Module = module; Mark = mark; Cell = cell; Turned = turned;
        }
    }

    /// <summary>Owned copies of one module kind and mark (placed or not: one copy may sit in the setups of many ships).</summary>
    public readonly struct Stocked
    {
        public readonly string Module;
        public readonly int Mark, Count;

        public Stocked(string module, int mark, int count)
        {
            Module = module; Mark = mark; Count = count;
        }
    }

    /// <summary>A ship the player owns: its class, paint and HP now.</summary>
    public sealed class OwnedShip
    {
        public string Id = "nano", Paint = "steel";
        public int Hp;
        /// <summary>The unix second a lost ship (HP 0, not flown) is whole again (version 20, key <c>back</c>, no key when there is none); 0: none.</summary>
        public long Back;
    }

    /// <summary>What a ship class carries (docs/design/01-ship.md → Garage): one per class, kept while the class is not owned.</summary>
    public sealed class ShipSetup
    {
        public string Ship = "nano";
        public List<Placed> Fitting = new List<Placed>();
    }

    /// <summary>The fitting of a ship class this version does not know: the save's own short string (docs/design/12-save.md), unread.</summary>
    public readonly struct KeptSetup
    {
        public readonly string Ship, Fit;

        public KeptSetup(string ship, string fit) { Ship = ship; Fit = fit; }
    }

    /// <summary>Everything a player owns and has done, and nothing else: the world is made fresh from its seed when a system loads
    /// (docs/design/12-save.md). Features fill it in when they save and read from it when they load; <see cref="Save"/> turns it into text.
    /// Lists that follow a data list (cargo by resource) keep that list's order; only the first entries need to be there.
    /// Settings are not in it (docs/design/12-save.md).</summary>
    public sealed class SaveData
    {
        /// <summary>The star system the pilot is in, an id of data/systems.json; empty: not said, the start kit's (<see cref="StartKit.SystemId"/>). A running game always writes it.</summary>
        public string System = "";
        public float X, Y;
        /// <summary>Which way the ship flown points (<see cref="Heading"/>). Optional in the file (key at.head); none: north.</summary>
        public float Head = Heading.North;
        /// <summary>The star system whose station the pilot docked at last: a lost ship wakes there (docs/design/04-combat-death.md). Optional in the file (key at.home); empty: never docked, the start system's station.</summary>
        public string Home = "";
        /// <summary>Where the jump to Earth of the skill Earth and back began: the star system and the place in it. Optional in the file (key at.back); empty: no way back.</summary>
        public string Back = "";
        public float BackX, BackY;
        /// <summary>The class of the ship flown: one of <see cref="Ships"/>.</summary>
        public string Flying = "nano";

        public int Lode, Xp, Level = 1;
        /// <summary>Version 6: Antimatter, the premium currency (Core's <see cref="Antimatter"/>).</summary>
        public int Antimatter;
        /// <summary>Version 10: the pilot owns the jump drive (docs/design/05-energy-flight.md → Jumps; the pilot's, not a module: it works in every ship). The jump feature keeps it.</summary>
        public bool JumpDrive;
        /// <summary>Shield points of the ship flown (its HP is in <see cref="Ships"/>).</summary>
        public int Shield;

        /// <summary>The ships owned, at most one per class.</summary>
        public List<OwnedShip> Ships = new List<OwnedShip> { new OwnedShip() };
        /// <summary>Version 8: the ids of the paints owned (they work on every ship; <see cref="OwnedShip.Paint"/> is the one a ship wears). A new save owns steel, the free one. Which ids exist is the paints feature's to check when it loads (what it does not know it leaves out of the game and writes back).</summary>
        public List<string> Paints = new List<string> { "steel" };
        /// <summary>The setups, at most one per class; a class that is not owned may have one too.</summary>
        public List<ShipSetup> Setups = new List<ShipSetup>();
        public List<Stocked> Stock = new List<Stocked>();
        public List<int> Cargo = new List<int>();
        /// <summary>The lab (docs/design/10-lab.md): levels, gas, queue, what runs, research and when it was saved. A new game has a new lab.</summary>
        public LabSave Lab = new LabSave();
        /// <summary>Version 4: the missions and contracts (<see cref="MissionsSave"/>).</summary>
        public MissionsSave Missions = new MissionsSave();
        /// <summary>Version 5: the achievements earned and the numbers counted for them (<see cref="AchievementsSave"/>).</summary>
        public AchievementsSave Achievements = new AchievementsSave();
        /// <summary>Version 9: the daily reward's days and streak (<see cref="DailySave"/>).</summary>
        public DailySave Daily = new DailySave();
        /// <summary>Version 12: the bosses that are away, each with the time it died (<see cref="LairDeath"/>). Optional in the file (key lairs); empty: all are at home.</summary>
        public List<LairDeath> Lairs = new List<LairDeath>();
        /// <summary>Version 13: the skills learned and what gave a point once (<see cref="SkillsSave"/>). Optional in the file (key skills); empty: none.</summary>
        public SkillsSave Skills = new SkillsSave();
        /// <summary>Version 17: the bounties taken and won (<see cref="BountiesSave"/>). Optional in the file (key bounties); empty: none.</summary>
        public BountiesSave Bounties = new BountiesSave();
        /// <summary>Version 23: the fight keys' charges, order and chosen shot (<see cref="KeysSave"/>). Optional in the file (key keys); empty: none.</summary>
        public KeysSave Keys = new KeysSave();
        /// <summary>Version 14 (numbers since 16): the volumes 0 to 100 of master, effects, engines and background, a space between. Optional in the file (key snd); empty: never changed.</summary>
        public string Sound = "";
        /// <summary>Version 15: the pieces of alien books found, by race, and the places they lay in that are empty (<see cref="SavedFind"/>). Optional in the file (keys pieces and finds); empty: none.</summary>
        public List<SavedFind> Pieces = new List<SavedFind>(), Finds = new List<SavedFind>();
        /// <summary>The ships owned of a class this version does not know (gone from the data, or added by a newer version) and their fittings, as they were read. The game never sees them
        /// (not owned, not flown, not counted); <see cref="Save.Write"/> puts them back, so the version that knows the class has them again.</summary>
        public List<OwnedShip> KeptShips = new List<OwnedShip>();
        public List<KeptSetup> KeptSetups = new List<KeptSetup>();
        /// <summary>What <see cref="Save.Read"/> had to do so the save loads (a ship class this version does not know), one line each, for the log. Never written.</summary>
        public List<string> Notes = new List<string>();
    }
}
