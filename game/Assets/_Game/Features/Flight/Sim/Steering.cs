using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Flight.Sim
{
    /// <summary>Flies every ship (an entity with a Core <see cref="Ship"/> and <see cref="Body"/>) toward its destination; runs before
    /// Core's Motion, which moves the bodies. Arcade-Newtonian (docs/design/05-energy-flight.md): the velocity eases toward the wanted one,
    /// the wanted speed is the ship's top speed until it gets close, then shrinks with the distance; with nowhere to go, light drag.
    /// Top speed = the ship's <see cref="ShipStats.Speed"/> (the fitted engines' thrust ÷ mass, when the fitting feature is on: 0 with no engine) or else the class's speed with a standard engine in every slot (<see cref="ShipSpeeds"/>). A ship with no speed cannot fly: a move order is refused (<see cref="Flying.Refused"/>) and a course it had ends. A destination is flown to wherever it is: the rim of a system is a soft border (Features/Rim), no wall.</summary>
    public sealed class Steering : ISystem, IHasStores, ISaves
    {
        readonly ShipSpeeds speeds;
        readonly float steer, approach, drag, arrive, turn, turnFrom;
        Store<Flying> flying;

        public Steering(DataSet data)
        {
            speeds = new ShipSpeeds(data);
            FlightTuning t = null;
            foreach (var e in data.Get(FlightTuning.Topic())) if (e.Id == FlightTuning.Default) t = e;
            if (t == null) throw new DataException(new[] { $"flight.json: no entry \"{FlightTuning.Default}\"" });
            steer = t.Steer; approach = t.Approach; drag = t.Drag; turn = t.Turn;
            arrive = t.Arrive / Ships.PixelsPerCell;
            turnFrom = t.TurnFrom / Ships.PixelsPerCell;
        }

        /// <summary>Once: a Steering flies one Simulation (it keeps that world's store).</summary>
        public void AddStores(World world)
        {
            if (flying != null) throw new InvalidOperationException("this Steering already belongs to a Simulation: make one per Simulation (Flight.Systems)");
            flying = world.AddStore<Flying>(Flying.Hash, Flying.State);
        }

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (flying != null && flying.Has(player)) into.Head = flying.Get(player).Heading;
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow) => flying?.Set(player, new Flying { Heading = from.Head, PrevHeading = from.Head });

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && world.Bodies.Has(id) && !flying.Has(id))
                    flying.Set(id, new Flying { Heading = Heading.North, PrevHeading = Heading.North });

            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Placed && flying.Has(e.Entity)) flying.Get(e.Entity).Going = false;   // put somewhere by hand: it forgets where it was flying

            foreach (var c in sim.Commands)
            {
                if ((c.Type != Commands.MoveTo && c.Type != Commands.Stop) || !flying.Has(c.Entity) || world.Helms.Has(c.Entity)) continue;   // a taken helm hears no order, and remembers none
                ref var f = ref flying.Get(c.Entity);
                if (c.Type == Commands.Stop) { f.Going = false; continue; }   // the drag brings it to rest, its nose stays the way it goes
                if (world.Ships.Has(c.Entity) && Top(world, c.Entity) <= 0f) { f.Going = false; f.Refused++; continue; }   // no engine: the ship cannot fly (the View says so)
                f.Dest = c.Point;   // anywhere: the rim of a system is a soft border (Features/Rim), not a wall
                f.Going = true;
            }

            for (int id = 1; id < world.NextId; id++)
            {
                if (!flying.Has(id) || !world.Bodies.Has(id) || !world.Ships.Has(id)) continue;
                Fly(sim, id, ref flying.Get(id), ref world.Bodies.Get(id), Top(world, id));
            }
        }

        void Fly(Simulation sim, int id, ref Flying f, ref Body b, float top)
        {
            if (sim.World.Helms.Has(id)) { Held(sim, id, ref f, ref b); return; }
            var accel = b.Vel * -drag;
            if (top <= 0f) f.Going = false;   // the engines went (or were never there) while it flew: the course ends, the ship drifts to a stop
            if (f.Going)
            {
                var to = f.Dest - b.Pos;
                var distance = to.Length;
                if (distance < arrive)
                {
                    f.Going = false;
                    sim.Emit(new Event(Flight.Arrived, id, point: f.Dest));
                }
                else
                {
                    var want = to * (WantedSpeed(top, distance, approach) / distance);
                    accel = (want - b.Vel) * steer;
                }
            }
            b.Vel += accel * Simulation.Dt;

            Heading.Follow(ref f.PrevHeading, ref f.Heading, b.Vel, turn * Perks.Of(sim.World, id, Perk.Turning), turnFrom);
        }

        /// <summary>A ship whose helm is taken: its course is forgotten, it brakes to rest where the helm says (the speed is the way left times the brake) and turns its nose.</summary>
        void Held(Simulation sim, int id, ref Flying f, ref Body b)
        {
            var helm = sim.World.Helms.Get(id);
            f.Going = false;
            b.Vel = (helm.Rest - b.Pos) * helm.Brake;
            var rate = turn * Perks.Of(sim.World, id, Perk.Turning);
            if (helm.Turns) Heading.Toward(ref f.PrevHeading, ref f.Heading, helm.Heading, rate);
            else Heading.Follow(ref f.PrevHeading, ref f.Heading, b.Vel, rate, turnFrom);
        }

        /// <summary>The speed a ship wants: its top speed, less as the point gets near (distance × approach). The Flight View sizes the engine fire by it.</summary>
        public static float WantedSpeed(float top, float distance, float approach) => Math.Min(top, distance * approach);

        /// <summary>What the place the ship is in allows of its top speed (Core's <see cref="Conditions.Speed"/>; a hot system: engines run slower), 1 in a normal place.</summary>
        public static float SpeedFactor(World world, int id) => Conditions.SpeedOf(world, id);

        /// <summary>The ship's top speed in cells a second: what the fitting says, or else the class's with a standard engine; times <see cref="SpeedFactor"/>.</summary>
        float Top(World world, int id)
        {
            var factor = SpeedFactor(world, id);
            if (world.Stats.Has(id)) return Math.Max(0f, Ships.Cells(world.Stats.Get(id).Speed)) * factor;
            var cls = world.Ships.Get(id).Class;
            return speeds.Knows(cls) ? speeds.Cells(cls) * factor : throw new InvalidOperationException($"flight: no ship class \"{cls}\" in data/ships.json");
        }
    }
}
