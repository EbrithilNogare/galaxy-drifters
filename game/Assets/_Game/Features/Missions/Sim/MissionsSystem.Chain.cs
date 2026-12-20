using System;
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

        /// <summary>A hunt counts every ship lost in this tick in its system (<see cref="MissionsFeature.ShipDestroyed"/> with a wreck: a kill, never the player's own end; the system holds only its foe, so none is checked)
        /// and finishes by itself at its number: no hand-in. Missions runs after Combat, so the tick's events are here.</summary>
        void Hunt(Simulation sim, ref Orders o, int ship)
        {
            var main = MissionsFeature.Current(missions, o);
            if (main == null || !main.Hunts || main.PlaceSystem != system) return;
            int kills = 0;
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (e.Type == MissionsFeature.ShipDestroyed && e.Other > 0) kills++;
            }
            if (kills == 0) return;
            o.Progress = Math.Min(o.Progress + kills, main.N);
            o.Message = null; o.Version++;
            if (o.Progress >= main.N) Finish(sim, ship, main, ref o);
        }
    }
}
