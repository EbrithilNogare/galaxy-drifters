using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        readonly Dictionary<string, int> tried = new Dictionary<string, int>();

        /// <summary>The Night shift tutorial's first steps are done (Iron sold, a module bought; or the mission itself, in a game that was begun before): from then on the mission and the contracts are worked.</summary>
        bool TutorialDone => v.MainDone > 0 || Ms.Has("sold:iron") && Ms.Has("module:any");

        /// <summary>One try of an action per state of the world: a refused command is not sent again and again (the key says what the world looked like).</summary>
        bool Try(string key)
        {
            tried.TryGetValue(key, out var n);
            if (n >= 1) return false;
            tried[key] = n + 1;
            return true;
        }

        /// <summary>One more thing to do over the station's dock, one command at a time (the state is read again after each); false when there is none.</summary>
        bool DockStep()
        {
            if (Home && TutorialDone && MissionStep()) return true;
            if (SellStep() || BoardStep() || FitStep() || CellStep() || Mark2Step() || SpendStep() || KitStep() || BuyStep() || StudyStep() || LabStep()) return true;
            return false;
        }

        bool Do(string type, int clicks = 1, Vec2 point = default)
        {
            Send(type, v.Id, point);
            Ui(clicks);
            return true;
        }

        bool MissionStep()
        {
            if (v.MainDone < data.Missions.Count && data.Deliveries.ContainsKey(data.Missions[v.MainDone]))
                return v.MainProgress == 0 && Try("load:" + v.MainDone) && Do("missions.give:m");   // a delivery: load the parts at the dock, the flight is Deliver
            if (v.MainDone < data.SolMissions)
                return v.CargoUsed > 0 && Try("gm:" + v.MainDone + ":" + v.CargoUsed) && Do("missions.give:m");
            var away = AwayNow();
            if (away != null && Have(away.Resource) > 0 && Try("gm:" + v.MainDone + ":" + Have(away.Resource))) return Do("missions.give:m");
            if (v.Offers > 0 && v.Contracts.Count < data.ContractSlots && Try("acc:" + v.Contracts.Count + ":" + v.ContractsDone + ":" + v.Offers)) return Do("missions.accept:" + (v.Offers - 1));   // the offers are sorted by pay: the last pays most
            for (int i = v.Contracts.Count - 1; i >= 0; i--)
            {
                v.Cargo.TryGetValue(v.Contracts[i].Key, out var have);
                if (have > 0 && Try("gc:" + i + ":" + have + ":" + v.Contracts[i].Value)) return Do("missions.give:c" + i);
            }
            return false;
        }

        /// <summary>The parts are aboard: fly to the mission's place (it finishes by itself on arrival).</summary>
        bool Deliver()
        {
            if (v.MainDone >= data.Missions.Count || v.MainProgress < 1 || !data.Deliveries.TryGetValue(data.Missions[v.MainDone], out var to)) return false;
            Send(Commands.MoveTo, v.Id, to);
            Begin(Mode.ToDock);   // waits for the flight like the one to the dock
            Ui(1);
            return true;
        }

        bool SellStep()
        {
            var keep = AwayNow()?.Resource;   // the ore of the mission waits for the hand-in
            foreach (var c in v.Cargo)
            {
                if (c.Value <= 0 || c.Key == keep || !Try("sell:" + c.Key + ":" + c.Value)) continue;
                pendingSell = c.Key;
                return Do("trade.sell:" + c.Key);
            }
            return false;
        }

        /// <summary>Flies the newest ship it owns (the last of the plan's ships it has).</summary>
        bool BoardStep()
        {
            string best = null;
            foreach (var w in plan.Wants) if (w.Kind == "ship" && v.Owned.Contains(w.Ship)) best = w.Ship;
            return best != null && best != v.Ship && Try("board:" + best) && Do("garage.board:" + best);
        }

        /// <summary>The first cell of a slot kind with nothing in it, or -1. The bot fits Mark 1 (one cell) and Mark 2 (one cell, or two on top of each other when the module grows).</summary>
        int FreeCell(int slot)
        {
            if (!data.Ships.TryGetValue(v.Ship, out var s)) return -1;
            Cells(s, slot, out var from, out var to);
            for (int c = from; c < to; c++) if (Held(s, c) == null) return c;
            return -1;
        }

        /// <summary>Whether a fitted module takes the cell below its own too: a grown Mark 2 (data/marks.json M2 is one wide and two tall).</summary>
        bool Tall(string key) => key.EndsWith(":2", StringComparison.Ordinal) && data.Modules.TryGetValue(key.Substring(0, key.Length - 2), out var m) && m.Grows;

        /// <summary>What covers a cell: the module fitted there, or the tall one of the cell above (null: nothing).</summary>
        string Held(ShipInfo s, int cell)
        {
            if (v.Fitted.TryGetValue(cell, out var key)) return key;
            return cell < s.Inner && cell % (s.W * s.H) >= s.W && v.Fitted.TryGetValue(cell - s.W, out var above) && Tall(above) ? above : null;
        }

        /// <summary>The upper of two inner cells on top of each other that hold nothing but that module at Mark 1, the pair with most of them first, or -1.</summary>
        int PairFor(ShipInfo s, string id)
        {
            int best = -1, most = -1;
            for (int c = 0; c < s.Inner; c++)
            {
                if (c % (s.W * s.H) >= s.W * (s.H - 1)) continue;   // the floor's last row
                string top = Held(s, c), below = Held(s, c + s.W);
                if (top != null && top != id + ":1" || below != null && below != id + ":1") continue;
                var n = (top != null ? 1 : 0) + (below != null ? 1 : 0);
                if (n > most) { most = n; best = c; }
            }
            return best;
        }

        /// <summary>Fits an owned Mark 2 module over its Mark 1: a tall one in two cells (the lower one is emptied first), another in the first cell of its slot with the Mark 1 or nothing.</summary>
        bool Upgrade(string key, ModuleInfo m)
        {
            if (kit.Count > 0 || !data.Ships.TryGetValue(v.Ship, out var s)) return false;
            var cell = -1;
            if (m.Grows)
            {
                cell = PairFor(s, m.Id);
                if (cell >= 0 && v.Fitted.ContainsKey(cell + s.W)) return Try("take:" + (cell + s.W) + ":" + key) && Do("fit.take", 2, new Vec2(cell + s.W, 0));
            }
            else
            {
                Cells(s, m.Slot, out var from, out var to);
                for (int c = from; c < to && cell < 0; c++) if (Held(s, c) is var held && (held == null || held == m.Id + ":1")) cell = c;
            }
            return cell >= 0 && Try("fit:" + key + ":" + cell) && Do("fit.place:" + key, 2, new Vec2(cell, 0));
        }

        /// <summary>The cells of a slot kind: from (inclusive) to (exclusive).</summary>
        static void Cells(ShipInfo s, int slot, out int from, out int to)
        {
            from = slot == 0 ? 0 : slot == 1 ? s.Inner : s.Inner + s.Engines;
            to = slot == 0 ? s.Inner : slot == 1 ? s.Inner + s.Engines : s.Inner + s.Engines + s.Outer;
        }

        /// <summary>Puts a module that is owned and not on the ship into a free cell; the very first Cargo module has no free cell on the Nano and goes over the Shield (nothing shoots at the belt); the fight kit's Cargo module, put aside for the Wakeful's Shield, stays free.</summary>
        bool FitStep()
        {
            foreach (var kv in v.Free)   // Mark 2 first: else a Mark 1 goes back into a cell that was emptied for it
                if (kv.Value > 0 && kv.Key.EndsWith(":2", StringComparison.Ordinal) && data.Modules.TryGetValue(kv.Key.Substring(0, kv.Key.Length - 2), out var two) && Upgrade(kv.Key, two)) return true;
            foreach (var kv in v.Free)
            {
                var id = kv.Key.Substring(0, kv.Key.IndexOf(':'));
                if (kv.Value <= 0 || kv.Key.EndsWith(":2", StringComparison.Ordinal) || !data.Modules.TryGetValue(id, out var m)) continue;
                var cell = FreeCell(m.Slot);
                if (cell < 0 && id == "cargo" && v.Owned.Count == 1 && kit.Count == 0)
                    foreach (var f in v.Fitted) if (f.Value.StartsWith("shield:", StringComparison.Ordinal)) cell = f.Key;
                if (cell >= 0 && Try("fit:" + kv.Key + ":" + cell)) return Do("fit.place:" + kv.Key, 2, new Vec2(cell, 0));
            }
            return false;
        }

        /// <summary>Buys what the ship has room for: a laser for a free laser slot, a thruster for an engine slot, in the inner grid the module it has least of next to what it is worth (Cargo most).
        /// With no room at all, the very first purchase is a Cargo module anyway (the tutorial wants one).</summary>
        bool BuyStep()
        {
            for (int slot = 2; slot >= 0; slot--)
            {
                if (FreeCell(slot) < 0) continue;
                var id = Choose(slot);
                if (id == null || v.Lode < data.Modules[id].Price) continue;
                return Buy(id);
            }
            if (!Ms.Has("module:any") && FreeCell(0) < 0 && v.Free.Count == 0 && data.Sells(v.Dock, "cargo", 1) && v.Lode >= data.Modules["cargo"].Price) return Buy("cargo");
            return false;
        }

        bool Buy(string id)
        {
            if (!Try("buy:" + id + ":" + v.Fitted.Count + ":" + v.Free.Count + ":" + v.Lode)) return false;
            pendingModule = id + ":1";
            return Do("trade.buy:" + id + ":1");
        }

        string Choose(int slot)
        {
            if (slot == 2) return data.Sells(v.Dock, "laser", 1) ? "laser" : null;
            if (slot == 1) return data.Sells(v.Dock, "thruster", 1) ? "thruster" : null;
            string best = null;
            var bestScore = float.MaxValue;
            foreach (var pair in new[] { new KeyValuePair<string, float>("cargo", 3f), new KeyValuePair<string, float>("shield", 1.5f), new KeyValuePair<string, float>("repair", 0.5f) })
            {
                if (!data.Sells(v.Dock, pair.Key, 1)) continue;
                int count = 0;
                foreach (var f in v.Fitted) if (f.Value.StartsWith(pair.Key + ":", StringComparison.Ordinal)) count++;
                if (count / pair.Value < bestScore) { bestScore = count / pair.Value; best = pair.Key; }
            }
            return best;
        }

        /// <summary>Saves up for what the plan wants next, in its order: a ship (once its level is reached) or the lab's collectors. A want that lacks money stops the list (the bot saves); one that lacks a level or gas is skipped.</summary>
        bool SpendStep()
        {
            foreach (var w in plan.Wants)
            {
                if (w.Kind == "ship")
                {
                    if (v.Owned.Contains(w.Ship) || !data.Ships.TryGetValue(w.Ship, out var s) || v.Level < s.Level) continue;
                    if (v.Lode < s.Price) return false;
                    if (!Try("buyship:" + w.Ship)) continue;
                    pendingShip = w.Ship;
                    return Do("garage.buy:" + w.Ship, 2);
                }
                var r = LabWant(w);
                if (r == Spend.Issued) return true;
                if (r == Spend.Money) return false;
            }
            return false;
        }
    }
}
