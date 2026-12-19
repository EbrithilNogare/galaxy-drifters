using System;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        const int FightGiveUp = 4 * 60 * Simulation.TickRate;
        int fights, fightTarget;

        bool Killed() { foreach (var i in Ms.Items) if (i.Key.StartsWith("kill:", StringComparison.Ordinal)) return true; return false; }

        /// <summary>The crew ship the bot would shoot, or null: once the Night shift is done (and not past two fights or a kill), the nearest one outside the safe zones; nobody fires in a station's safe zone, so a crew there cannot be fought.</summary>
        Thing FightFoe()
        {
            if (Killed() || fights >= 2 || v.MainDone < data.Missions.Count || !TutorialDone || v.Foes.Count == 0) return null;
            Thing foe = null;
            foreach (var f in v.Foes)
                if (!Safe(f.Pos) && data.Foes.ContainsKey(f.Kind) && (foe == null || (f.Pos - v.Pos).Length < (foe.Pos - v.Pos).Length)) foe = f;
            return foe;
        }

        /// <summary>The time to kill the foe (its HP and shield over the damage per second while the beam burns) times its damage must cost less than 60 % of what the ship can take (<paramref name="hpShield"/>).</summary>
        bool Wins(Thing foe, float dps, float hpShield, out float seconds, out float taken)
        {
            seconds = dps > 0f ? (foe.Hp + foe.Shield) / (dps * data.Duty) : float.MaxValue;
            taken = seconds * data.Foes[foe.Kind][1];
            return dps > 0f && taken <= 0.6f * hpShield;
        }

        /// <summary>Shoots the nearest crew ship if the fight looks won (<see cref="Wins"/>), full of HP and shield. At most twice. <see cref="KitStep"/> fits the ship for it at the dock first.</summary>
        bool TryFight()
        {
            var foe = FightFoe();
            if (foe == null || !data.Ships.TryGetValue(v.Ship, out var ship) || v.Hp < ship.Hull * 0.95f || v.Shield < v.ShieldMax * 0.95f) return false;
            if (!Wins(foe, v.Dps, v.Hp + v.Shield, out var seconds, out var taken)) return false;
            fights++; fightTarget = foe.Id;
            Send("combat.fire", foe.Id);
            Begin(Mode.Fighting);
            Ui(2);
            Ms.Add("fight:first", sim.Tick, $"{foe.Kind}: {seconds:0} s to kill, about {taken:0} damage back");
            return true;
        }

        /// <summary>Inside the station's safe zone (its circle and data/combat.json safeMargin beyond it).</summary>
        bool Safe(Vec2 pos) => v.Dock != null && (pos - v.StationPos).Length <= v.StationRadius + data.SafeMargin;

        /// <summary>Flies up to the foe and keeps the guns on it; leaves when the ship is nearly dead or the fight drags on; loots the wreck.</summary>
        void FightThink()
        {
            Thing foe = null;
            foreach (var f in v.Foes) if (f.Id == fightTarget) foe = f;
            var hull = data.Ships.TryGetValue(v.Ship, out var ship) ? ship.Hull : 100;
            if (foe == null)   // dead: take what it left, if near
            {
                Thing best = null;
                foreach (var w in v.Wrecks) if ((w.Pos - v.Pos).Length < 60f && (best == null || (w.Pos - v.Pos).Length < (best.Pos - v.Pos).Length)) best = w;
                if (best != null) { Send(Pickups.Take, best.Id); Begin(Mode.Mining); Ui(1); }
                else Begin(Mode.Idle);
                return;
            }
            if (v.Hp + v.Shield < 0.25f * (hull + v.ShieldMax) || sim.Tick - actionStart > FightGiveUp)
            {
                if (v.Firing) Send("combat.fire", fightTarget);   // the same click again stops the guns
                GoDock();
                return;
            }
            if (Safe(foe.Pos)) { Begin(Mode.Idle); return; }   // it went into the safe zone: no fight there, leave it
            if ((foe.Pos - v.Pos).Length > 0.7f * data.Reach) Send(Commands.MoveTo, v.Id, foe.Pos);
            if (!(v.Firing && v.Target == fightTarget)) Send("combat.fire", fightTarget);
            readyAt = sim.Tick + 10;
        }
    }
}
