using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A system that owns part of the save (docs/architecture.md → Save): it writes the fields it holds the truth of and leaves every other field as it was, so a field whose feature is
    /// not in the game is carried through unchanged. The time is the caller's (unix seconds): the Sim never reads a clock.</summary>
    public interface ISaves
    {
        /// <summary>Writes this system's fields of the player into <paramref name="into"/>; a player it has not given its components yet (before the first tick) writes nothing.</summary>
        void Save(Simulation sim, int player, SaveData into, long unixNow);

        /// <summary>Gives the player this system's components as <paramref name="from"/> says, made to fit today's data. Runs once the player exists and before the first tick,
        /// so the system's first tick finds them and gives no start kit.</summary>
        void Load(Simulation sim, int player, SaveData from, long unixNow);
    }

    /// <summary>The running game as a save and back: Core writes what is Core's (where the ship is, its class, the module copies owned), then every system that <see cref="ISaves"/> writes its own, in tick order.</summary>
    public static class GameSave
    {
        /// <summary>The save of the game now: a copy of <paramref name="basis"/> (the save the game was started from; none: a new save) with every field the game holds the truth of written over it.</summary>
        public static SaveData Capture(Simulation sim, int player, SaveData basis, long unixNow)
        {
            var into = Copy(basis ?? new SaveData());
            var world = sim.World;
            if (world.Bodies.Has(player)) { var pos = world.Bodies.Get(player).Pos; into.X = pos.X; into.Y = pos.Y; }
            if (world.Ships.Has(player)) into.Flying = world.Ships.Get(player).Class;
            if (into.Ships.Find(s => s.Id == into.Flying) == null) into.Ships.Add(new OwnedShip { Id = into.Flying });   // the ship flown is always owned (the free ship after a loss)
            if (world.Lockers.Has(player))
            {
                var items = world.Lockers.Get(player).Items;
                into.Stock = new List<Stocked>();
                for (int i = 0; i < items.Entries; i++) into.Stock.Add(items.At(i));
            }
            foreach (var system in sim.Systems)
                if (system is ISaves owner) owner.Save(sim, player, into, unixNow);
            FitToLimits(into);
            return into;
        }

        /// <summary>Brings every count down (or up) to the limits of <see cref="Save"/>, so a game loaded from a save at the limit that then earns more still writes a save
        /// (docs/design/12-save.md → Loading): what is over the limit is lost, never the save.</summary>
        public static void FitToLimits(SaveData d)
        {
            d.Lode = Clamp(d.Lode, 0, Save.MaxSingle); d.Antimatter = Clamp(d.Antimatter, 0, Save.MaxSingle); d.Xp = Clamp(d.Xp, 0, Save.MaxSingle); d.Shield = Clamp(d.Shield, 0, Save.MaxSingle);
            d.Level = Clamp(d.Level, 1, Save.MaxLevel);
            foreach (var s in d.Ships) s.Hp = Clamp(s.Hp, 0, Save.MaxSingle);
            for (int i = 0; i < d.Stock.Count; i++) { var s = d.Stock[i]; d.Stock[i] = new Stocked(s.Module, s.Mark, Clamp(s.Count, 1, Save.MaxCount)); }
            for (int i = 0; i < d.Cargo.Count; i++) d.Cargo[i] = Clamp(d.Cargo[i], 0, Save.MaxCount);
            var l = d.Lab;
            for (int i = 0; i < l.Gas.Count; i++) l.Gas[i] = Clamp(l.Gas[i], 0, Save.MaxCount);
            l.Cells = Clamp(l.Cells, 0, Save.MaxSingle); l.Parts = Clamp(l.Parts, 0, Save.MaxSingle); l.CraftLeft = Clamp(l.CraftLeft, 0, Save.MaxSingle);
        }

        /// <summary>Adds to what a system saves the ids of the last save that this version does not know (gone from the data, or from a newer version), so a newer game finds them again.
        /// What the game knows goes first; when the save has no more room, the rest is lost, never the save.</summary>
        public static void KeepUnknown(List<string> now, List<string> before, System.Predicate<string> known, int most)
        {
            foreach (var id in before)
                if (now.Count < most && !known(id) && !now.Contains(id)) now.Add(id);
        }

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

        /// <summary>Makes the player what the save says: Core's part first (position, class, modules owned), then each system's. The player must exist and the Sim must not have stepped.</summary>
        public static void Apply(Simulation sim, int player, SaveData from, long unixNow)
        {
            var world = sim.World;
            world.Bodies.Set(player, Body.At(new Vec2(from.X, from.Y)));
            world.Ships.Get(player).Class = from.Flying;
            var stock = new ModuleStock();
            foreach (var s in from.Stock) stock.Add(s.Module, s.Mark, s.Count);
            world.Lockers.Set(player, new Locker { Items = stock });
            foreach (var system in sim.Systems)
                if (system is ISaves owner) owner.Load(sim, player, from, unixNow);
        }

        /// <summary>What a save may hold for this data: the ship classes and their grids.</summary>
        public static SaveRules Rules(DataSet data) => new SaveRules(id => { var c = Ships.Find(data, id); return c == null ? (ShipShape?)null : c.Shape; }, new ModuleLetters(data.Get(ModuleKind.Topic())), () => StartKit.Of(data).SystemId, () => StartKit.Of(data).Ship);

        /// <summary>Where each id of a stock sits in the save's cargo list (the order of data/resources.json).</summary>
        public static int[] CargoPlaces(DataSet data, string[] ids)
        {
            var all = data.Get(Resource.Topic());
            var at = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                at[i] = -1;
                for (int r = 0; r < all.Count; r++) if (all[r].Id == ids[i]) { at[i] = r; break; }
            }
            return at;
        }

        /// <summary>Writes a stock's amounts into its own places of the save's cargo; the other places stay as they were.</summary>
        public static void PutCargo(Stock stock, int[] places, SaveData into)
        {
            for (int i = 0; i < stock.Count; i++)
            {
                var at = places[i];
                if (at < 0) continue;
                while (into.Cargo.Count <= at) into.Cargo.Add(0);
                into.Cargo[at] = stock.AmountAt(i);
            }
        }

        /// <summary>A stock of <paramref name="ids"/> filled from its places of the save's cargo.</summary>
        public static Stock TakeCargo(string[] ids, int[] places, SaveData from)
        {
            var stock = new Stock(ids);
            for (int i = 0; i < ids.Length; i++)
                if (places[i] >= 0 && places[i] < from.Cargo.Count && from.Cargo[places[i]] > 0) stock.Add(ids[i], from.Cargo[places[i]]);
            return stock;
        }

        /// <summary>A copy that shares nothing that can change with the original.</summary>
        public static SaveData Copy(SaveData d)
        {
            var c = new SaveData { System = d.System, Home = d.Home ?? "", Back = d.Back ?? "", BackX = d.BackX, BackY = d.BackY, X = d.X, Y = d.Y, Head = d.Head, Flying = d.Flying, Lode = d.Lode, Antimatter = d.Antimatter, Xp = d.Xp, Level = d.Level, Shield = d.Shield, JumpDrive = d.JumpDrive, Sound = d.Sound ?? "",
                Ships = new List<OwnedShip>(), Setups = new List<ShipSetup>(), Paints = new List<string>(d.Paints), Stock = new List<Stocked>(d.Stock), Cargo = new List<int>(d.Cargo), Lab = Copy(d.Lab), Missions = Copy(d.Missions ?? new MissionsSave()), Achievements = Copy(d.Achievements ?? new AchievementsSave()), Daily = Copy(d.Daily ?? new DailySave()), Lairs = new List<LairDeath>(d.Lairs), Pieces = new List<SavedFind>(d.Pieces), Finds = new List<SavedFind>(d.Finds), Skills = new SkillsSave { Learned = new List<string>(d.Skills.Learned), Givers = new List<string>(d.Skills.Givers), Resets = d.Skills.Resets }, Bounties = new BountiesSave { Taken = new List<string>(d.Bounties.Taken), Won = new List<string>(d.Bounties.Won) }, Keys = new KeysSave { Shot = d.Keys.Shot, Held = new List<SavedCount>(d.Keys.Held) } };
            foreach (var s in d.Ships) c.Ships.Add(new OwnedShip { Id = s.Id, Paint = s.Paint, Hp = s.Hp });
            foreach (var s in d.Setups) c.Setups.Add(new ShipSetup { Ship = s.Ship, Fitting = new List<Placed>(s.Fitting) });
            foreach (var s in d.KeptShips) c.KeptShips.Add(new OwnedShip { Id = s.Id, Paint = s.Paint, Hp = s.Hp });
            c.KeptSetups.AddRange(d.KeptSetups);
            return c;
        }

        static DailySave Copy(DailySave d) => new DailySave { Born = d.Born, Seen = d.Seen, Taken = d.Taken, Streak = d.Streak, Waiting = d.Waiting, Unlocked = d.Unlocked };

        static AchievementsSave Copy(AchievementsSave a) => new AchievementsSave { Got = new List<string>(a.Got), Counts = new List<SavedCount>(a.Counts) };

        static MissionsSave Copy(MissionsSave m) => new MissionsSave
        {
            Done = new List<string>(m.Done), Progress = m.Progress, ContractsDone = m.ContractsDone, Contracts = new List<SavedJob>(m.Contracts), Track = m.Track, Step = m.Step, Parts = new List<SavedFind>(m.Parts),
        };

        static LabSave Copy(LabSave l) => new LabSave
        {
            Collectors = new List<int>(l.Collectors), Machines = new List<int>(l.Machines), Gas = new List<int>(l.Gas), Cells = l.Cells, Parts = l.Parts,
            Queue = new List<string>(l.Queue), CraftLeft = l.CraftLeft, Upgrade = l.Upgrade, UpgradeTo = l.UpgradeTo, UpgradeLeft = l.UpgradeLeft,
            Research = l.Research, ResearchLeft = l.ResearchLeft, Done = new List<string>(l.Done), Books = new List<string>(l.Books), Drops = new List<string>(l.Drops),
            Zone = l.Zone, Saved = l.Saved,
        };
    }
}
