using System;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The player's ship as it was the moment it was lost (<see cref="ShipLoss.Happened"/>): its class, where, and its model.</summary>
    public readonly struct LostShip
    {
        /// <summary>The ship class that was lost (the Sim has put the free ship in its place).</summary>
        public readonly string Class;
        /// <summary>Where it was lost, on the play plane.</summary>
        public readonly Vec2 At;
        /// <summary>The model that was drawn for it (its class, paint, guns, heading). Valid only inside <see cref="ShipLoss.Happened"/>: the new ship's model replaces it in the same frame, so a View that wants it copies it there. Null when none was drawn.</summary>
        public readonly Transform Model;
        /// <summary>The Sim tick of the loss.</summary>
        public readonly int Tick;

        public LostShip(string shipClass, Vec2 at, Transform model, int tick) { Class = shipClass; At = at; Model = model; Tick = tick; }
    }

    /// <summary>What the View does when the player's ship is lost (docs/design/04-combat-death.md → Ship loss): the Sim has already put the free ship at the station in that tick, so the loss is a show of the View's, played by the features that
    /// have one and told one by one through this object, which no feature owns and none names another. It watches Core's <see cref="ShipEvents.Lost"/> on every tick (<see cref="TickDriver.Ticked"/>) and, for a Sim stepped by hand with no ticks seen,
    /// once a frame (<see cref="TickDriver.Framed"/>: the last tick's events). A feature with a show (Combat's explosion) listens to <see cref="Happened"/> and calls <see cref="Hold"/> until it is done (<see cref="Release"/>); when nobody holds,
    /// <see cref="Settled"/> comes: the features that go on from there (Garage opens its screen) listen to that. A menu screen that is open is closed first, or it would hide the show. A Sim that is replaced or goes back in time (a reload)
    /// ends the show without <see cref="Settled"/> (<see cref="Cancelled"/>). A second loss during a show is told again by <see cref="Happened"/>; <see cref="Settled"/> comes once, for the last.</summary>
    public sealed class ShipLoss
    {
        readonly BodyViews bodies;
        readonly int player;
        Simulation watched;
        int scanned = -1, holds;
        string flown;
        bool open;
        LostShip current;

        /// <summary>The ship was just lost; a feature with a show starts it and <see cref="Hold"/>s.</summary>
        public event Action<LostShip> Happened;
        /// <summary>Every show is over (or none was held): the loss is told, the player is at the station.</summary>
        public event Action<LostShip> Settled;
        /// <summary>The Sim was replaced or went back in time while a show ran: end it where it stands.</summary>
        public event Action Cancelled;

        /// <summary>Why it was lost, in three short lines: what destroyed it, how, and what helps against that. Whoever knows the fight (Combat) writes it on <see cref="Happened"/>; null: nobody knows.</summary>
        public (string who, string how, string tip)? Why { get; set; }

        /// <summary>True from <see cref="Happened"/> until <see cref="Settled"/>.</summary>
        public bool Open => open;

        public ShipLoss(TickDriver driver, BodyViews bodies, int player)
        {
            this.bodies = bodies; this.player = player;
            if (!driver) return;
            driver.Ticked += Scan;
            driver.Framed += Scan;
        }

        /// <summary>A show begins: <see cref="Settled"/> waits until it calls <see cref="Release"/>.</summary>
        public void Hold() => holds++;

        public void Release()
        {
            if (holds > 0) holds--;
            if (holds == 0 && open) Finish();
        }

        /// <summary>The loss is called off (the Sim it happened in is gone): the shows end where they stand, nothing settles.</summary>
        public void Cancel()
        {
            if (!open && holds == 0) return;
            holds = 0; open = false;
            Cancelled?.Invoke();
        }

        void Finish()
        {
            open = false;
            Settled?.Invoke(current);
        }

        void Scan(Simulation sim)
        {
            if (sim == null) return;
            if (sim != watched || sim.Tick < scanned)
            {
                Cancel();
                watched = sim; scanned = -1; flown = null;
            }
            if (sim.Tick == scanned) return;   // this tick's events were seen already (the frame follows the ticks it ran)
            scanned = sim.Tick;
            var world = sim.World;
            if (!world.Ships.Has(player)) return;
            var events = sim.Events.Items;
            for (int i = 0; i < events.Length; i++)
                if (events[i].Type == ShipEvents.Lost && events[i].Entity == player) Lose(sim, events[i]);
            flown = world.Ships.Get(player).Class;
        }

        void Lose(Simulation sim, in GD.Core.Sim.Event e)
        {
            var model = bodies ? bodies.Of(player) : null;
            current = new LostShip(flown ?? (model ? model.name : ""), e.Point, model, sim.Tick);
            ScreenRemote.Open?.Invoke("", -1f, null);   // an open screen dims the whole view
            open = true;
            Why = null;
            Happened?.Invoke(current);
            if (holds == 0) Finish();
        }
    }
}
