using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    /// <summary>Jumps to a neighbour system (task bot-travel): the bot goes there for the ore a main mission asks, from the mission's recommended level, and for a Mark 2 module a station there sells, when it
    /// costs at most <see cref="KitBudget"/> of the next ship the plan wants (a detour, never a delay of the plan). It buys its fuel cells at a station first (two from home, the way back included), flies
    /// into the arc, presses Jump, and comes home when there is nothing more to do there.</summary>
    public sealed partial class AiPlayer
    {
        readonly IBotGalaxy galaxy;

        bool Home => galaxy == null || galaxy.Here == data.Home;

        int Have(string resource) { v.Cargo.TryGetValue(resource, out var n); return n; }

        /// <summary>The main mission of another system that is next and that the pilot is high enough for, or null (no jumps, no drive: null).</summary>
        AwayMission AwayNow()
        {
            if (galaxy == null || !v.JumpOwned || v.MainDone >= data.Missions.Count) return null;
            return data.Away.TryGetValue(data.Missions[v.MainDone], out var m) && v.Level >= m.Level ? m : null;
        }

        /// <summary>How many pieces that mission still lacks, the hold counted.</summary>
        int Missing(AwayMission m) => m.N - v.MainProgress - Have(m.Resource);

        bool Reachable(string system) => system == galaxy.Here || Home && system != data.Home && galaxy.Course(sim, v.Id, system) != null;

        /// <summary>The next Mark 2 module the current ship wants from a station in reach and can pay as a detour, or null: a thruster for each engine slot without one, then one Cargo in two inner cells.</summary>
        (string Module, string System)? Shopping()
        {
            if (galaxy == null || !v.JumpOwned || v.Level < data.Mark2Level || kit.Count > 0 || !data.Ships.TryGetValue(v.Ship, out var ship)) return null;
            var next = NextShipPrice();
            foreach (var id in Wanted(ship))
            {
                var price = data.Modules[id].Price * data.Mark2Price;
                if (price > v.Lode || next > 0 && price > KitBudget * next) continue;
                foreach (var s in data.Shops)
                    if (data.Sells(s.Station, id, 2) && data.StationSystem.TryGetValue(s.Station, out var system) && Reachable(system)) return (id, system);
            }
            return null;
        }

        IEnumerable<string> Wanted(ShipInfo ship)
        {
            if (data.Modules.ContainsKey("thruster") && ship.Engines > Own("thruster:2")) yield return "thruster";
            if (data.Modules.TryGetValue("cargo", out var cargo) && cargo.Grows && Own("cargo:2") == 0 && PairFor(ship, "cargo") >= 0) yield return "cargo";
        }

        /// <summary>The system the bot should be in now (null: it cannot travel).</summary>
        string Destination()
        {
            if (galaxy == null || !v.JumpOwned) return null;
            var mission = AwayNow();
            var shop = Shopping();
            if (!Home)
            {
                var stay = mission != null && mission.System == galaxy.Here && Missing(mission) > 0 || shop != null && shop.Value.System == galaxy.Here;
                return stay ? galaxy.Here : data.Home;
            }
            if (kit.Count > 0 || v.CellsMax < 2 || v.Lode < Math.Max(0, 2 - v.CellsCount) * data.CellPrice) return data.Home;
            if (mission != null && Missing(mission) > 0 && Reachable(mission.System)) return mission.System;
            return shop != null ? shop.Value.System : data.Home;
        }

        /// <summary>Fuel cells for a jump there and, from home, back.</summary>
        int CellsWanted(string to) => to == null || to == galaxy.Here ? 0 : Home ? 2 : 1;

        /// <summary>One fuel cell over a station's dock when the trip ahead lacks one.</summary>
        bool CellStep()
        {
            if (galaxy == null || v.CellsCount >= CellsWanted(Destination()) || v.Lode < data.CellPrice) return false;
            return Try("cell:" + v.CellsCount + ":" + v.Lode) && Do("trade.cell");
        }

        /// <summary>The Mark 2 module the bot came for, when this station sells it.</summary>
        bool Mark2Step()
        {
            var shop = Shopping();
            if (shop == null || !data.Sells(v.Dock, shop.Value.Module, 2) || !Try("buy2:" + shop.Value.Module + ":" + v.Lode)) return false;
            pendingModule = shop.Value.Module + ":2";
            return Do("trade.buy:" + shop.Value.Module + ":2");
        }

        /// <summary>On the way to another system: to a station for fuel, into the arc, Jump. In another system it also goes to the station for the module it came for. False when the bot goes on where it is.</summary>
        bool TravelStep()
        {
            var to = Destination();
            if (to == null) return false;
            if (to == galaxy.Here)
            {
                var shop = Home ? null : Shopping();
                if (shop == null || shop.Value.System != galaxy.Here || v.Docked) return false;
                GoDock();
                return true;
            }
            if (v.CellsCount < CellsWanted(to))
            {
                var short1 = CellsWanted(to) - v.CellsCount;
                if (v.Lode < short1 * data.CellPrice) return false;   // no lode for fuel yet: mine for it
                if (!v.Docked) { GoDock(); return true; }
                visitDone = false; readyAt = Now + UiTicks;   // over the dock again: CellStep buys
                return true;
            }
            var course = galaxy.Course(sim, v.Id, to);
            if (course == null) return false;
            if (galaxy.InArc(sim, v.Id, to) && !v.Moving) { Send("jump.charge", v.Id); Begin(Mode.Jumping); }
            else { Send(Commands.MoveTo, v.Id, course.Value); Begin(Mode.ToDock); }
            Ui(1);
            return true;
        }

        /// <summary>Home with all the ore an away mission asks: to the station to hand it in.</summary>
        bool HandInStep()
        {
            var m = AwayNow();
            if (m == null || !Home || v.Docked || Have(m.Resource) <= 0 || Missing(m) > 0) return false;
            GoDock();
            return true;
        }

        /// <summary>The next system: the clock goes on, what the bot had tried and seen there is forgotten.</summary>
        void Arrive(Simulation next)
        {
            earlier = Now;
            sim = next;
            mode = Mode.Idle;
            visitDone = false;
            tried.Clear(); kills.Clear();
            readyAt = Now + Simulation.TickRate;   // the new system's first ticks lay it out
            if (jumped) Ms.Add("jump:" + galaxy.Here, Now, "the first jump there");
            jumped = false;
        }
    }
}
