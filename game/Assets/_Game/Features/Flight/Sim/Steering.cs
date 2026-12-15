using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Flight.Sim
{
    /// <summary>Flies every ship (an entity with a Core <see cref="Ship"/> and <see cref="Body"/>) toward its destination; runs before
    /// Core's Motion, which moves the bodies. Arcade-Newtonian (docs/design/05-energy-flight.md): the velocity eases toward the wanted one,
    /// the wanted speed is the ship's top speed until it gets close, then shrinks with the distance; with nowhere to go, light drag.
    /// Top speed = the ship's <see cref="ShipStats.Speed"/> (the class's speed plus thrust ÷ mass, when the fitting feature is on) or else the class's base speed. A destination outside the circle of the ship's system (Core's <see cref="Place"/>) is moved to its rim: there is no edge to jump through before M6.</summary>
    public sealed class Steering : ISystem, IHasStores
    {
        readonly Dictionary<string, float> topSpeed = new Dictionary<string, float>();   // cells per second, by ship class
        readonly float steer, approach, drag, arrive, turn, turnFrom;
        Store<Flying> flying;

        public Steering(DataSet data)
        {
            foreach (var s in data.Get(Ships.Topic())) topSpeed[s.Id] = s.Speed / Ships.PixelsPerCell;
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

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && world.Bodies.Has(id) && !flying.Has(id))
                    flying.Set(id, new Flying { Heading = Flight.North, PrevHeading = Flight.North });

            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Placed && flying.Has(e.Entity)) flying.Get(e.Entity).Going = false;   // put somewhere by hand: it forgets where it was flying

            var places = world.Find<Place>();   // the circle of the system: a point outside goes to its rim (no jump edges before M6)
            foreach (var c in sim.Commands)
            {
                if (c.Type != Commands.MoveTo || !flying.Has(c.Entity)) continue;
                ref var f = ref flying.Get(c.Entity);
                f.Dest = places != null && places.Has(c.Entity) ? places.Get(c.Entity).Inside(c.Point) : c.Point;
                f.Going = true;
            }

            for (int id = 1; id < world.NextId; id++)
            {
                if (!flying.Has(id) || !world.Bodies.Has(id) || !world.Ships.Has(id)) continue;
                Fly(sim, id, ref flying.Get(id), ref world.Bodies.Get(id), world.Stats.Has(id) ? world.Stats.Get(id).Speed / Ships.PixelsPerCell : TopSpeed(world.Ships.Get(id).Class));
            }
        }

        void Fly(Simulation sim, int id, ref Flying f, ref Body b, float top)
        {
            var accel = b.Vel * -drag;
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

            f.PrevHeading = f.Heading;
            if (b.Vel.Length > turnFrom)
            {
                var off = Wrap(MathF.Atan2(b.Vel.Y, b.Vel.X) - f.Heading);
                f.Heading = Wrap(f.Heading + off * Math.Min(1f, Simulation.Dt * turn));
            }
        }

        /// <summary>The speed a ship wants: its top speed, less as the point gets near (distance × approach). The Flight View sizes the engine fire by it.</summary>
        public static float WantedSpeed(float top, float distance, float approach) => Math.Min(top, distance * approach);

        float TopSpeed(string shipClass) => shipClass != null && topSpeed.TryGetValue(shipClass, out var v) ? v
            : throw new InvalidOperationException($"flight: no ship class \"{shipClass}\" in data/ships.json");

        /// <summary>An angle in -π to π.</summary>
        public static float Wrap(float a)
        {
            const float Tau = 2f * MathF.PI;
            a %= Tau;
            if (a > MathF.PI) a -= Tau;
            else if (a <= -MathF.PI) a += Tau;
            return a;
        }
    }
}
