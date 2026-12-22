using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The explosions that are not the player's own ship (CombatView.Loss.cs): what another feature blew up (Core.View's <see cref="Blasts"/>: a mine), and every other ship that is destroyed, which comes apart in the same show as a lost ship
    /// (<see cref="ShipBreakup"/>, <see cref="CombatTuning.ExplosionSeconds"/>) while the game goes on, its wreck showing as its parts go. Timed by the Sim's ticks.</summary>
    public sealed partial class CombatView
    {
        /// <summary>The share of a ship's explosion after which its wreck is seen.</summary>
        const float WreckShows = 0.6f;

        const int MostFelled = 6;   // as many as Explosions draws
        sealed class Fall { public ShipBreakup Ship; public Simulation Sim; public float Start; public int Wreck, Pops; }
        readonly List<Fall> felled = new List<Fall>();

        /// <summary>The last destroyed ship that is still coming apart, or null (the tests read it).</summary>
        public ShipBreakup Felled => felled.Count > 0 ? felled[felled.Count - 1].Ship : null;

        void StartBlasts()
        {
            view.Blasts.Happened += Blast;
            view.Driver.Ticked += Kills;
        }

        void StopBlasts()
        {
            view.Blasts.Happened -= Blast;
            if (view.Driver) view.Driver.Ticked -= Kills;
            foreach (var f in felled) f.Ship.Destroy();
            felled.Clear();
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

        /// <summary>A ship was destroyed in this tick: its model is still there (the Views let it go after the tick), so a copy comes apart where it was.</summary>
        void Kills(Simulation sim)
        {
            var events = sim.Events.Items;
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Type != Sim.Combat.Destroyed || explosionSeconds <= 0f || events[i].Entity == view.Player) continue;   // the player's own: CombatView.Loss.cs
                var model = view.Bodies.Of(events[i].Entity);
                if (!model) continue;
                if (felled.Count >= MostFelled) { felled[0].Ship.Destroy(); felled.RemoveAt(0); }
                var ship = ShipBreakup.Of(model, transform);
                felled.Add(new Fall { Ship = ship, Sim = sim, Start = sim.Tick, Wreck = events[i].Other });
                effects.Explode(ship.Middle, ship.Radius, sim.Tick / (float)Simulation.TickRate);
            }
        }

        void PlayFelled(Simulation sim, float now)
        {
            for (int i = felled.Count - 1; i >= 0; i--)
            {
                var f = felled[i];
                var age = (now - f.Start) / Simulation.TickRate;
                var u = sim == f.Sim && age >= 0f ? age / explosionSeconds : 1f;
                if (u >= 1f) { f.Ship.Destroy(); felled.RemoveAt(i); continue; }
                f.Ship.Pose(u);
                for (; f.Pops < Pops.Length && u >= Pops[f.Pops]; f.Pops++)
                    effects.Pop(f.Ship.PopAt(f.Pops), f.Ship.Radius, f.Start / Simulation.TickRate + Pops[f.Pops] * explosionSeconds);
            }
            foreach (var pair in wrecks)   // every wreck, every frame: none stays hidden when its ship's show was cut short
                if (pair.Value.Alive && pair.Value.Root.gameObject.activeSelf == Hidden(sim, pair.Key, now)) pair.Value.Root.gameObject.SetActive(!pair.Value.Root.gameObject.activeSelf);
        }

        /// <summary>A wreck is not seen yet while its ship still bursts (looted already: seen, its pieces fly).</summary>
        bool Hidden(Simulation sim, int wreck, float now)
        {
            foreach (var f in felled)
                if (f.Wreck == wreck && f.Sim == sim) return (now - f.Start) / Simulation.TickRate < explosionSeconds * WreckShows && !(sim.World.Pickups.Has(wreck) && sim.World.Pickups.Get(wreck).Taken > 0);
            return false;
        }

        /// <summary>Whether the wreck is drawn now (the tests read it).</summary>
        public bool WreckSeen(int wreck) => wrecks.TryGetValue(wreck, out var w) && w.Alive && w.Root.gameObject.activeSelf;
    }
}
