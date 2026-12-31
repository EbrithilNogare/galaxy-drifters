using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>What the ship and its pilot have now, as the Fit Check needs it, read from Core's components only (<see cref="Rank"/>, <see cref="Hold"/>, <see cref="Cells"/>, <see cref="ShipStats"/>, <see cref="Ship"/> and its class):
    /// the level, the hold (<see cref="Capacity"/>, <see cref="Used"/>), the fuel cells in the store (<see cref="Fuel"/> of <see cref="FuelMax"/>), whether a laser is fitted (<see cref="Armed"/>), the laser slots of the class (<see cref="Outer"/>)
    /// and the most hold the class could have with its whole grid given to Cargo modules (<see cref="CargoCeiling"/>).</summary>
    public struct Loadout
    {
        public int Level, Capacity, Used, Fuel, FuelMax, Outer, CargoCeiling;
        public bool Armed;
        /// <summary>The pilot's jumps cost no fuel cell (a skill): no order asks for any.</summary>
        public bool FreeJumps;

        /// <summary>A component nobody writes (no Lab, no fitting, no hold) reads as nothing, except the guns: a game without fitting fights with the class as it is.</summary>
        public static Loadout Read(DataSet data, World world, int ship)
        {
            var l = Quick(world, ship);
            var cls = world.Ships.Has(ship) ? Ships.Find(data, world.Ships.Get(ship).Class) : null;
            if (cls != null) { l.Outer = cls.Shape.Outer; l.CargoCeiling = Ceiling(data, cls, l.Level); }
            else l.CargoCeiling = int.MaxValue;   // an unknown class: never say it cannot
            return l;
        }

        /// <summary>Everything but the class's laser slots and cargo ceiling (they need the data and do not change while the ship is the same): cheap enough to ask every frame, for <see cref="Key"/>.</summary>
        public static Loadout Quick(World world, int ship)
        {
            var l = new Loadout { Level = Rank.LevelOf(world, ship) };
            if (world.Find<Hold>() is { } holds && holds.Has(ship)) { l.Capacity = holds.Get(ship).Capacity; l.Used = holds.Get(ship).Items.Total; }
            if (world.Find<Cells>() is { } cells && cells.Has(ship)) { l.Fuel = cells.Get(ship).Count; l.FuelMax = cells.Get(ship).Max; }
            l.FreeJumps = Perks.Has(world, ship, BigPerk.FreeJumps);
            var stats = world.Find<ShipStats>();
            l.Armed = stats == null || !stats.Has(ship) || stats.Get(ship).Dps > 0f;
            return l;
        }

        /// <summary>Every inner cell of the class's grid given to Cargo of the mark that gives most per cell among those a pilot of <paramref name="level"/> may buy (the module every station sells, not an alien race's).</summary>
        public static int Ceiling(DataSet data, ShipClass cls, int level)
        {
            float best = 0f;
            foreach (var kind in data.Get(ModuleKind.Topic()))
            {
                if (!kind.Grows || kind.Of("cargo") <= 0f) continue;
                foreach (var mark in data.Get(Mark.Topic()))
                {
                    if (mark.Level > level) continue;
                    var (w, h) = mark.SizeFor(kind);
                    best = System.Math.Max(best, kind.Of("cargo") * mark.FactorFor(kind) / (w * h));
                }
            }
            return (int)System.Math.Min(int.MaxValue / 2.0, best * cls.Shape.Inner);
        }

        /// <summary>A number that changes when the check might: the screen draws itself again then.</summary>
        public readonly long Key => (long)SimHash.Mix(SimHash.Mix(SimHash.Mix((ulong)(uint)Level, (ulong)(uint)Capacity), ((ulong)(uint)Used << 32) | (uint)Fuel), ((ulong)(uint)FuelMax << 2) | (FreeJumps ? 2ul : 0ul) | (Armed ? 1UL : 0UL));
    }
}
