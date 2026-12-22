using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The explosions that are not the player's own ship (CombatView.Loss.cs): what another feature blew up (Core.View's <see cref="Blasts"/>: a mine), and a boss the player destroyed, which comes apart in the same show as a lost ship
    /// (<see cref="ShipBreakup"/>, <see cref="CombatTuning.ExplosionSeconds"/>) while the game goes on, its wreck showing as its parts go. Timed by the Sim's ticks.</summary>
    public sealed partial class CombatView
    {
        /// <summary>The share of a boss's explosion after which its wreck is seen.</summary>
        const float WreckShows = 0.6f;

        ShipBreakup felled;
        Simulation felledSim;
        Vec2 felledAt;
        float felledStart;
        int felledPops;

        /// <summary>The explosion of a boss that is on, or null (the tests read it).</summary>
        public ShipBreakup Felled => felled;

        void StartBlasts()
        {
            view.Blasts.Happened += Blast;
            view.Driver.Ticked += Kills;
        }

        void StopBlasts()
        {
            view.Blasts.Happened -= Blast;
            if (view.Driver) view.Driver.Ticked -= Kills;
            felled?.Destroy();
            felled = null;
        }

        void Blast(Vector3 at, float radius, int tick, bool hurts)
        {
            if (!hurts) { effects.Pop(at, radius, tick / (float)Simulation.TickRate); return; }
            effects.Blast(at, radius, tick / (float)Simulation.TickRate);
            var world = view.Driver.Sim.World;
            var fighters = world.Find<Fighter>();
            var ours = view.Bodies.Of(view.Player);
            if (!ours || fighters == null || !fighters.Has(view.Player) || fighters.Get(view.Player).Shield <= 0f || !ships.TryGetValue(view.Player, out var ship)) return;
            var to = Vector3.ProjectOnPlane(at - ours.position, Vector3.up);
            if (to.magnitude <= radius + ship.Radius) effects.ShieldHit(view.Player, to.sqrMagnitude > 1e-4f ? to.normalized : Vector3.forward, ship.Radius, tick);
        }

        /// <summary>A boss died in this tick: its model is still there (the Views let it go after the tick), so a copy comes apart where it was.</summary>
        void Kills(Simulation sim)
        {
            var events = sim.Events.Items;
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Type != Sim.Combat.BossKilled || explosionSeconds <= 0f) continue;
                var model = view.Bodies.Of(events[i].Other);
                if (!model) continue;
                felled?.Destroy();
                felled = ShipBreakup.Of(model, transform);
                felledSim = sim; felledStart = sim.Tick; felledPops = 0; felledAt = SimSpace.ToSim(model.position);
                effects.Explode(felled.Middle, felled.Radius, sim.Tick / (float)Simulation.TickRate);
            }
        }

        void PlayFelled(Simulation sim, float now)
        {
            if (felled == null) return;
            var age = (now - felledStart) / Simulation.TickRate;
            var u = sim == felledSim && age >= 0f ? age / explosionSeconds : 1f;
            foreach (var pair in wrecks)
            {
                if (!pair.Value.Alive || (SimSpace.ToSim(pair.Value.Root.position) - felledAt).Length > felled.Radius) continue;
                var shows = u >= WreckShows;
                if (pair.Value.Root.gameObject.activeSelf != shows) pair.Value.Root.gameObject.SetActive(shows);
            }
            if (u >= 1f) { felled.Destroy(); felled = null; return; }
            felled.Pose(u);
            while (felledPops < Pops.Length && u >= Pops[felledPops])
            {
                effects.Pop(felled.PopAt(felledPops), felled.Radius, felledStart / Simulation.TickRate + Pops[felledPops] * explosionSeconds);
                felledPops++;
            }
        }
    }
}
