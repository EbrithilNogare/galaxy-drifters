using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        const int FightGiveUp = 4 * 60 * Simulation.TickRate;
        int fights, fightTarget;
        /// <summary>On the way to a wreck.</summary>
        bool looting;
        readonly Dictionary<string, int> tries = new Dictionary<string, int>();   // fights begun, by kind of foe

        /// <summary>The bot has beaten this kind of foe, or tried twice: it leaves the kind alone.</summary>
        bool Over(string kind) => Ms.TickOf("kill:" + kind) > 0 || tries.TryGetValue(kind, out var n) && n >= 2;

        /// <summary>The enemy ship the bot would shoot, or null: the weakest of the kinds it has not beaten (<see cref="Over"/>), the nearest of them, outside the safe zones; nobody fires in a station's safe zone, so a crew there cannot be fought.
        /// The lone Wakeful (<see cref="Early"/>) is the tutorial's fight: after the first sale, with the Night shift still going. The others wait until the Night shift is done.</summary>
        Thing FightFoe()
        {
            var late = v.MainDone >= data.SolMissions && TutorialDone;
            if (!Home || v.Foes.Count == 0 || !late && !Ms.Has("sold:iron")) return null;   // the bot fights at home only
            Thing foe = null;
            foreach (var f in v.Foes)
            {
                if (Safe(f.Pos) || !data.Foes.ContainsKey(f.Kind) || Over(f.Kind) || !late && !Early(f.Kind)) continue;
                var easier = foe == null ? -1 : Threat(f.Kind).CompareTo(Threat(foe.Kind));
                if (easier < 0 || easier == 0 && (f.Pos - v.Pos).Length < (foe.Pos - v.Pos).Length) foe = f;
            }
            return foe;
        }

        /// <summary>How hard a kind of foe is: what a fight to the end costs (its hull and shield times its damage).</summary>
        float Threat(string kind) => ((data.Ships.TryGetValue(data.FoeClass[kind], out var s) ? s.Hull : 0) + data.Foes[kind][0]) * data.Foes[kind][1];

        string earlyKind;

        /// <summary>The weakest kind of foe (the lone Wakeful): the first fight, which the tutorial's Shield is for (decisions 2026-12-19).</summary>
        bool Early(string kind)
        {
            if (earlyKind == null)
            {
                float least = float.MaxValue;
                foreach (var k in data.Foes.Keys)
                    if (data.FoeClass[k] == k && data.Ships.ContainsKey(k) && Threat(k) < least) { least = Threat(k); earlyKind = k; }   // plain foes only: the one named like its class, not a variant of it (the kiter)
                earlyKind = earlyKind ?? "";
            }
            return kind == earlyKind;
        }

        /// <summary>Whether a ship with this damage, HP, shield points and shield recharge wins against the foe. The Wakeful must be beaten with less than all of what the ship can take on average (the shield's recharge counted while it holds,
        /// the beam's damage as its average); the crews keep <see cref="Wins"/>' 80 % margin.</summary>
        bool Beats(Thing foe, float dps, float hp, float shield, float regen, out float seconds, out float taken)
        {
            if (!Early(foe.Kind)) return Wins(foe, dps, hp + shield, out seconds, out taken);
            var hits = data.Foes[foe.Kind][1];
            seconds = dps > 0f ? (foe.Hp + foe.Shield) / dps : float.MaxValue;
            var holds = hits > regen ? shield / (hits - regen) : float.MaxValue;   // how long the shield stands
            taken = seconds * hits - regen * Math.Min(seconds, holds);
            return dps > 0f && taken < hp + shield;
        }

        /// <summary>The time to kill the foe (its HP and shield over the damage per second while the beam burns) times its damage must cost less than 80 % of what the ship can take (<paramref name="hpShield"/>), the margin of tools/balance.js.</summary>
        bool Wins(Thing foe, float dps, float hpShield, out float seconds, out float taken)
        {
            seconds = dps > 0f ? (foe.Hp + foe.Shield) / (dps * data.Duty) : float.MaxValue;
            taken = seconds * data.Foes[foe.Kind][1];
            return dps > 0f && taken <= 0.8f * hpShield;
        }

        /// <summary>Shoots the nearest enemy ship if the fight looks won (<see cref="Beats"/>), full of HP and shield. At most twice a kind. <see cref="KitStep"/> fits the ship for it at the dock first.</summary>
        bool TryFight()
        {
            var foe = FightFoe();
            if (foe == null || !data.Ships.TryGetValue(v.Ship, out var ship) || v.Hp < ship.Hull * 0.95f || v.Shield < v.ShieldMax * 0.95f) return false;
            if (!Beats(foe, v.Dps, v.Hp, v.Shield, v.Regen, out var seconds, out var taken)) return false;
            fights++; fightTarget = foe.Id;
            tries.TryGetValue(foe.Kind, out var n);
            tries[foe.Kind] = n + 1;
            Send("combat.fire", foe.Id);
            Begin(Mode.Fighting);
            Ui(2);
            Ms.Add("fight:" + foe.Kind, Now, $"{seconds:0} s to kill, about {taken:0} damage back");
            return true;
        }

        /// <summary>Inside the station's safe zone (its circle and data/combat.json safeMargin beyond it).</summary>
        bool Safe(Vec2 pos) => v.Dock != null && (pos - v.StationPos).Length <= v.StationRadius + data.SafeMargin;

        /// <summary>Flies up to the foe and keeps the guns on it; leaves when the ship is nearly dead (a tenth left in the Wakeful's fight, which is won narrowly, a quarter in the others) or the fight drags on; loots the wreck.</summary>
        void FightThink()
        {
            Thing foe = null;
            foreach (var f in v.Foes) if (f.Id == fightTarget) foe = f;
            var hull = data.Ships.TryGetValue(v.Ship, out var ship) ? ship.Hull : 100;
            if (foe == null)   // dead: take what it left, if near
            {
                Thing best = null;
                foreach (var w in v.Wrecks) if ((w.Pos - v.Pos).Length < 60f && (best == null || (w.Pos - v.Pos).Length < (best.Pos - v.Pos).Length)) best = w;
                if (best != null) { Send(Pickups.Take, best.Id); looting = true; Begin(Mode.Mining); Ui(1); }
                else Begin(Mode.Idle);
                return;
            }
            if (v.Hp + v.Shield < (Early(foe.Kind) ? 0.1f : 0.25f) * (hull + v.ShieldMax) || Now - actionStart > FightGiveUp)
            {
                if (v.Firing) Send("combat.fire", fightTarget);   // the same click again stops the guns
                GoDock();
                return;
            }
            if (Safe(foe.Pos)) { Begin(Mode.Idle); return; }   // it went into the safe zone: no fight there, leave it
            if ((foe.Pos - v.Pos).Length > 0.7f * data.Reach) Send(Commands.MoveTo, v.Id, foe.Pos);
            if (!(v.Firing && v.Target == fightTarget)) Send("combat.fire", fightTarget);
            readyAt = Now + 10;
        }
    }
}
