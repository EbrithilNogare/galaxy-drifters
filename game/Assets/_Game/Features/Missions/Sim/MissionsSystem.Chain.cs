using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The parts of <see cref="MissionsSystem"/> that watch what happens in the tick: the teaching chain's checks and the kills of a hunt.</summary>
    public sealed partial class MissionsSystem
    {
        /// <summary>Finishes the open step of the chain when its check is met, at most one step a tick; a check that is already true when its step opens finishes it in the next tick.
        /// The events are the ones other features emit earlier in the same tick, named by the step's data (Trade's sale, Fit's change); without those features such a step never finishes (skip still works).</summary>
        void Teach(Simulation sim, int id, ref Orders o)
        {
            var step = MissionsFeature.OpenStep(missions, o);
            if (step == null) return;
            bool met;
            switch (step.Check)
            {
                case MissionStep.Took: met = o.Track == MissionsFeature.Main; break;
                case MissionStep.Hold:
                    met = Hold.Count(sim.World, id, step.Resource) >= step.N;
                    break;
                case MissionStep.Given: met = gave.Contains(id); break;
                case MissionStep.Event: met = Emitted(sim, id, step.EventType) && (step.Command == null || Sent(sim, id, step.Command)); break;
                default: met = false; break;   // no check: the mission's own hand-in finishes it
            }
            if (!met) return;
            o.Step++;
            o.Version++;
        }

        static bool Emitted(Simulation sim, int ship, string type)
        {
            for (int i = 0; i < sim.Events.Count; i++) if (sim.Events.Items[i].Type == type && sim.Events.Items[i].Entity == ship) return true;
            return false;
        }

        static bool Sent(Simulation sim, int ship, string prefix)
        {
            foreach (var c in sim.Commands) if (c.Entity == ship && c.Type.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>A hunt counts every ship lost (or, of those nobody can kill, every one that falls apart: <see cref="MainMission.Drives"/>) in this tick in its system (<see cref="MissionsFeature.ShipDestroyed"/> with a wreck: a kill, never the player's own end; the system holds only its foe, so none is checked; a hunt for one lair's boss counts only that, <see cref="MainMission.Lair"/>)
        /// and finishes by itself at its number: no hand-in. Missions runs after Combat, so the tick's events are here.</summary>
        void Hunt(Simulation sim, ref Orders o, int ship)
        {
            var main = MissionsFeature.Current(missions, o);
            if (main == null || !main.Hunts || main.PlaceSystem != system) return;
            int kills = 0;
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (main.Lair != null ? e.Entity == ship && e.Type.StartsWith(MissionsFeature.BossBeaten, StringComparison.Ordinal) && string.CompareOrdinal(e.Type, MissionsFeature.BossBeaten.Length, main.Lair, 0, int.MaxValue) == 0
                    : main.Drives ? e.Type == ShipEvents.FellApart
                    : e.Type == MissionsFeature.ShipDestroyed && e.Other > 0) kills++;
            }
            if (kills == 0) return;
            o.Progress = Math.Min(o.Progress + kills, main.N);
            o.Message = null; o.Version++;
            if (o.Progress >= main.N) Finish(sim, ship, main, ref o);
        }

        Store<Techs> techs;
        readonly Dictionary<int, int> told = new Dictionary<int, int>();   // by ship: how many missions were done when its technologies were written

        /// <summary>Writes the pilot's technologies for the shops (Core's <see cref="Techs"/>), when a mission, main or side, was done since.</summary>
        void Know(int ship, in Orders o)
        {
            var done = o.MainDone.Count + o.SideDone.Count;
            if (techs.Has(ship) && told.TryGetValue(ship, out var n) && n == done) return;
            var owned = new List<string>();
            foreach (var m in missions) if (m.Gives != null && MissionsFeature.Done(o, m.Id)) owned.Add(m.Gives);
            techs.Set(ship, new Techs { Owned = owned.ToArray() });
            told[ship] = done;
        }

        /// <summary>The other two kinds that count by themselves. A sale: every piece of its ore sold, at whatever station. An escape: 1 once a pack has called the next one in its system while the pilot fights; done when the fight is
        /// over (Core's CombatUntil) and the ship still flies; a ship lost starts it over, and so does a game loaded in the middle.</summary>
        void Counted(Simulation sim, ref Orders o, int ship)
        {
            var main = MissionsFeature.Current(missions, o);
            if (main == null || !main.Counts || main.Hunts || !sim.World.Ships.Has(ship)) return;
            var was = o.Progress;
            foreach (var e in sim.Events.Items)
                if (main.Kind == MainMission.Sell) { if (e.Entity == ship && e.Type == MissionsFeature.OreSold + ":" + main.Resource) o.Progress = (int)Math.Min((long)o.Progress + (long)e.Value, main.N); }
                else if (e.Type == ShipEvents.Lost && e.Entity == ship) o.Progress = 0;
                else if (e.Type == MissionsFeature.PackCalled && main.PlaceSystem == system && o.Progress == 0 && sim.World.Ships.Get(ship).CombatUntil > sim.Tick) o.Progress = 1;
            if (main.Kind == MainMission.Escape && o.Progress == 1 && was == 1 && sim.Tick >= sim.World.Ships.Get(ship).CombatUntil) o.Progress = main.N;
            if (o.Progress == was) return;
            o.Message = null; o.Version++;
            if (o.Progress >= main.N) Finish(sim, ship, main, ref o);
        }
    }
}
