using System;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        const int FightGiveUp = 4 * 60 * Simulation.TickRate;
        int fights, fightTarget;

        bool Killed() { foreach (var i in Ms.Items) if (i.Key.StartsWith("kill:", StringComparison.Ordinal)) return true; return false; }

        /// <summary>Once the Night shift is done, shoots the nearest crew ship if the fight looks won: the time to kill it (its HP and shield over the ship's damage while the beam burns) times its damage must cost
        /// less than 60 % of what the ship can take. At most twice.</summary>
        bool TryFight()
        {
            if (Killed() || fights >= 2 || v.MainDone < data.Missions.Count || !TutorialDone || v.Foes.Count == 0) return false;
            if (!data.Ships.TryGetValue(v.Ship, out var ship) || v.Hp < ship.Hull * 0.95f || v.Shield < v.ShieldMax * 0.95f) return false;
            Thing foe = null;
            foreach (var f in v.Foes)
                if (!Safe(f.Pos) && (foe == null || (f.Pos - v.Pos).Length < (foe.Pos - v.Pos).Length)) foe = f;   // nobody fires in a station's safe zone: a crew there cannot be fought
            if (foe == null || !data.Foes.TryGetValue(foe.Kind, out var stats) || v.Dps <= 0f) return false;
            var seconds = (foe.Hp + foe.Shield) / (v.Dps * data.Duty);
            var taken = seconds * stats[1];
            if (taken > 0.6f * (v.Hp + v.Shield)) return false;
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
