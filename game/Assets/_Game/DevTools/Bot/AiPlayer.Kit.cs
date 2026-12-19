using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    /// <summary>The fight kit (task bot-fights): over the dock the bot fits its ship for the crew fight like a player would, the strongest laser in every laser slot and shields over the inner modules it can do without
    /// (Repair Bot, Pickup Booster, then all Cargo but one), buying what is missing, and puts its mining fit back after the fight. It does it only when its own win test (<see cref="Beats"/>) passes with the kit,
    /// and when what it must buy costs at most <see cref="KitBudget"/> of the next ship the plan wants: a detour, never a delay of the plan.</summary>
    public sealed partial class AiPlayer
    {
        const float KitBudget = 0.1f;
        const int KitGiveUp = 6 * 60 * Simulation.TickRate, KitPause = 20 * 60 * Simulation.TickRate;
        readonly Dictionary<int, string> kit = new Dictionary<int, string>(), saved = new Dictionary<int, string>();   // cell -> module the fight wants, cell -> module it held before
        int kitFights, kitSince, kitNextTry;

        int Own(string key)
        {
            v.Free.TryGetValue(key, out var n);
            foreach (var f in v.Fitted) if (f.Value == key) n++;
            return n;
        }

        /// <summary>One command of fitting the ship for the fight, or of taking the kit off again; false when there is nothing (more) to do.</summary>
        bool KitStep()
        {
            if (kit.Count > 0) return WearKit();
            if (sim.Tick < kitNextTry || !data.Ships.TryGetValue(v.Ship, out var ship)) return false;
            var foe = FightFoe();
            if (foe == null || !Plan(ship, foe, out var cost, out var buy, out var place) || v.Lode < cost) return false;
            if (buy != null) return Buy(buy);   // one purchase at a time: the state is read again after each
            foreach (var p in place) kit[p.Key] = p.Value;
            kitSince = sim.Tick; kitFights = fights;
            Ms.Add("kit:fit:" + foe.Kind, sim.Tick, $"{kit.Count} module(s) over the mining fit for {foe.Kind}");
            return WearKit();
        }

        /// <summary>Places the kit's modules, then waits for the new shields to charge; takes the kit off when the fight is over or it never came.</summary>
        bool WearKit()
        {
            if (fights > kitFights || sim.Tick - kitSince > KitGiveUp)
            {
                foreach (var s in saved)
                    if (!v.Fitted.TryGetValue(s.Key, out var now) || now != s.Value)
                        if (Try("unfit:" + s.Key + ":" + now)) return Do("fit.place:" + s.Value, 2, new Vec2(s.Key, 0));
                kit.Clear(); saved.Clear(); kitNextTry = sim.Tick + KitPause;
                return false;
            }
            foreach (var k in kit)
            {
                v.Fitted.TryGetValue(k.Key, out var now);
                if (now == k.Value || !Try("kit:" + k.Key + ":" + k.Value)) continue;
                if (!saved.ContainsKey(k.Key)) saved[k.Key] = now;
                return Do("fit.place:" + k.Value, 2, new Vec2(k.Key, 0));
            }
            if (!data.Ships.TryGetValue(v.Ship, out var ship) || v.Shield >= v.ShieldMax * 0.95f && v.Hp >= ship.Hull * 0.95f) return false;
            readyAt = sim.Tick + 60;   // the new shields charge
            return true;
        }

        /// <summary>Finds the cheapest fit that wins against the foe: the lasers dearest last, then more and more shields. Fills <see cref="kit"/> with what must sit in which cell; <paramref name="buy"/> is the next module to buy
        /// (null when everything is owned). False when no fit wins, the shop lacks a module, or the price is over the budget.</summary>
        bool Plan(ShipInfo ship, Thing foe, out int cost, out string buy, out Dictionary<int, string> place)
        {
            cost = 0; buy = null; place = new Dictionary<int, string>();
            var lasers = new List<ModuleInfo>();
            foreach (var m in data.Modules.Values) if (m.Slot == 2 && m.Dps > 0f) lasers.Add(m);
            lasers.Sort((a, b) => a.Price.CompareTo(b.Price));
            if (!data.Modules.TryGetValue("shield", out var shield) || shield.ShieldPoints <= 0f) return false;
            Cells(ship, 0, out _, out var innerEnd);
            var victims = Victims(innerEnd, Early(foe.Kind));
            int have = 0;
            foreach (var f in v.Fitted) if (f.Value == shield.Id + ":1") have++;
            foreach (var l in lasers)
            {
                var needLaser = Math.Max(0, ship.Outer - Own(l.Id + ":1")) ;
                if (needLaser > 0 && !data.Sells(v.Dock, l.Id, 1)) continue;
                for (int k = have; k <= have + victims.Count; k++)
                {
                    if (!Beats(foe, ship.Outer * l.Dps, ship.Hull, k * shield.ShieldPoints, k * shield.Regen, out _, out _)) continue;
                    var needShield = Math.Max(0, k - Own(shield.Id + ":1"));
                    if (needShield > 0 && !data.Sells(v.Dock, shield.Id, 1)) break;
                    cost = needLaser * l.Price + needShield * shield.Price;
                    var next = NextShipPrice();
                    if (cost > 0 && next > 0 && cost > KitBudget * next) return false;
                    Cells(ship, 2, out var from, out var to);
                    for (int c = from; c < to; c++) if (!v.Fitted.TryGetValue(c, out var held) || held != l.Id + ":1") place[c] = l.Id + ":1";
                    for (int i = 0; i < k - have; i++) place[victims[i]] = shield.Id + ":1";
                    if (place.Count == 0) return false;   // the ship as it is already wins
                    if (Own(l.Id + ":1") < ship.Outer || Own(shield.Id + ":1") < k)
                        buy = Own(l.Id + ":1") < ship.Outer ? l.Id : shield.Id;
                    return true;
                }
            }
            return false;
        }

        /// <summary>The inner cells the fight may take: Repair Bot, Pickup Booster, then every Cargo but the last (the Wakeful's fight takes the last one too: the Nano's grid is full), in that order.</summary>
        List<int> Victims(int innerEnd, bool lastCargoToo)
        {
            var list = new List<int>();
            var kinds = new[] { "repair", "pickup", "cargo" };
            foreach (var kind in kinds)
            {
                var cells = new List<int>();
                for (int c = 0; c < innerEnd; c++) if (v.Fitted.TryGetValue(c, out var held) && held.StartsWith(kind + ":", StringComparison.Ordinal)) cells.Add(c);
                if (kind == "cargo" && cells.Count > 0 && !lastCargoToo) cells.RemoveAt(0);
                list.AddRange(cells);
            }
            return list;
        }

        /// <summary>The price of the first ship the plan wants and the bot does not own (0 when it owns them all).</summary>
        int NextShipPrice()
        {
            foreach (var w in plan.Wants)
                if (w.Kind == "ship" && !v.Owned.Contains(w.Ship) && data.Ships.TryGetValue(w.Ship, out var s)) return s.Price;
            return 0;
        }
    }
}
