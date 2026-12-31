using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>How one thing an order asks stands: <see cref="Ok"/> met, <see cref="Fix"/> the player can mend it now (a level to earn, room to make in the hold, a cell from the Lab, a laser to fit), <see cref="Cannot"/> this ship class never can.</summary>
    public enum ReadyState { Ok, Fix, Cannot }

    /// <summary>One line of the Fit Check: <see cref="What"/> is asked, how much (<see cref="Asks"/>), what the ship has (<see cref="Have"/>), the state and, when it is not met, the words for the way out (<see cref="FixText"/>).</summary>
    public readonly struct ReadyRow
    {
        public readonly string What, Asks, Have, FixText;
        public readonly ReadyState State;

        public ReadyRow(string what, string asks, string have, ReadyState state, string fixText)
        {
            What = what; Asks = asks; Have = have; State = state; FixText = fixText;
        }
    }

    /// <summary>The Fit Check (docs/design/08-progress.md → Contracts): what an order asks against the ship, as rows and as the one chip words of the lists (<see cref="Chip"/>). It only warns: no command reads it.
    /// It reads Core only (<see cref="Loadout"/>: the level, the hold, the cells, the ship stats and class), so Missions knows no other feature.</summary>
    public static class Readiness
    {
        public const string Ready = "READY", CannotChip = "SHIP CANNOT";

        /// <summary>What a mission, main or side, asks now: its data plus the room for the pieces still to bring (a collect of ore; salvage takes no room) and a laser for a hunt.</summary>
        public static Needs Of(MainMission m, in Orders o) => m.Needs.With(m.Kind == MainMission.Collect && !m.Salvaged ? System.Math.Max(0, m.N - MissionsFeature.ProgressOf(o, m)) : 0, m.Hunts);

        /// <summary>What a contract asks: the data's for every contract plus room for the pieces still to bring. A Deliver contract asks room for its pieces until they are aboard (then they take none) and one cell for every jump
        /// there until then; the way back is the player's choice. A Hunt contract asks a laser, and one cell for every jump there while the ship is still at the exchange's system (<paramref name="home"/>): on the way they are being used up.</summary>
        public static Needs Of(ContractTuning t, in Job j, bool home = true)
        {
            if (j.Hunts) return t.Needs.With(0, true, j.Done > 0 || !home ? 0 : t.Hunt?.In(j.FoeSystem)?.Jumps ?? 0);
            if (!j.Delivers) return t.Needs.With(j.Left, false);
            var route = t.Deliver?.Route(j.To);
            return j.Aboard ? t.Needs : t.Needs.With(j.N, false, route == null ? 0 : route.Jumps);
        }

        /// <summary>What a named bounty asks: its level, a laser and one cell for each of the <paramref name="jumps"/> still to fly there.</summary>
        public static Needs Of(Bounty b, int jumps = 0) => new Needs(b.Level, null, 0, System.Math.Max(0, jumps), true);

        /// <summary>The rows of one order, in a fixed order: Level, Done first, Hold room, Fuel cells, Laser; only what is asked. <paramref name="held"/> is how many pieces of the order's resource the hold has (they already fill room the order may use).</summary>
        public static List<ReadyRow> Rows(DataSet data, Needs n, in Loadout ship, int held, IEnumerable<string> mainDone)
        {
            var rows = new List<ReadyRow>();
            if (n.Level > 0)
                rows.Add(ship.Level >= n.Level ? Row("Level", n.Level, ship.Level, ReadyState.Ok, null) : Row("Level", n.Level, ship.Level, ReadyState.Fix, "Earn XP: play on to level " + Num(n.Level)));
            if (n.Mission != null)
            {
                var done = false;
                if (mainDone != null) foreach (var id in mainDone) done |= id == n.Mission;
                var name = n.Mission;
                foreach (var m in data.Get(MainMission.Topic())) if (m.Id == n.Mission) name = m.Name;
                rows.Add(new ReadyRow("Done first", name, done ? "done" : "not done", done ? ReadyState.Ok : ReadyState.Fix, done ? null : "Finish " + name + " first"));
            }
            if (n.Cargo > 0)
            {
                var room = System.Math.Max(0, ship.Capacity - ship.Used + held);
                if (room >= n.Cargo) rows.Add(Row("Hold room", n.Cargo, room, ReadyState.Ok, null));
                else if (ship.Capacity >= n.Cargo) rows.Add(Row("Hold room", n.Cargo, room, ReadyState.Fix, "Sell or hand in something: " + Num(n.Cargo - room) + " more room"));
                else if (n.Cargo > ship.CargoCeiling) rows.Add(Row("Hold room", n.Cargo, room, ReadyState.Cannot, "No grid of this class could hold it: fly a " + Biggest(data)));
                else rows.Add(Row("Hold room", n.Cargo, room, ReadyState.Fix, "Fit Cargo modules in the grid"));
            }
            if (n.Fuel > 0 && !ship.FreeJumps)
            {
                if (ship.Fuel >= n.Fuel) rows.Add(Row("Fuel cells", n.Fuel, ship.Fuel, ReadyState.Ok, null));
                else rows.Add(Row("Fuel cells", n.Fuel, ship.Fuel, ReadyState.Fix, ship.FuelMax < n.Fuel ? "Upgrade the Cell store in the Lab" : n.Fuel - ship.Fuel == 1 ? "Buy one at a station or craft one in the Lab" : "Buy " + Num(n.Fuel - ship.Fuel) + " at a station or craft them in the Lab"));
            }
            if (n.Weapons)
            {
                if (ship.Armed) rows.Add(new ReadyRow("Laser", "one", "one", ReadyState.Ok, null));
                else if (ship.Outer <= 0) rows.Add(new ReadyRow("Laser", "one", "no slot", ReadyState.Cannot, "This class has no laser slot"));
                else rows.Add(new ReadyRow("Laser", "one", "none", ReadyState.Fix, "Fit a laser outside the grid"));
            }
            return rows;
        }

        /// <summary>The chip of a list row: "READY", "1 FIX" (the number of rows to mend) or "SHIP CANNOT" (one row no refit of this class can mend).</summary>
        public static string Chip(List<ReadyRow> rows, out ReadyState worst)
        {
            int fix = 0;
            worst = ReadyState.Ok;
            foreach (var r in rows)
            {
                if (r.State == ReadyState.Cannot) { worst = ReadyState.Cannot; return CannotChip; }
                if (r.State == ReadyState.Fix) { fix++; worst = ReadyState.Fix; }
            }
            return fix == 0 ? Ready : Num(fix) + " FIX";
        }

        /// <summary>The role of the class with the biggest grid (data/ships.json: "Transporter"), for the way out of a hold that is too small.</summary>
        static string Biggest(DataSet data)
        {
            ShipClass best = null;
            foreach (var c in data.Get(Ships.Topic())) if (best == null || c.Shape.Inner > best.Shape.Inner) best = c;
            return best == null ? "bigger ship" : best.Role;
        }

        static ReadyRow Row(string what, int asks, int have, ReadyState state, string fix) => new ReadyRow(what, Num(asks), Num(have), state, fix);

        static string Num(int n) => MissionsFeature.Num(n);
    }
}
