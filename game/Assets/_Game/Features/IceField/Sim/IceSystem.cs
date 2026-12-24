using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.IceField.Sim
{
    /// <summary>Slows every ship that touches an ice rock of the system's rings (<see cref="IceRing"/>). It runs after whoever steers (Flight, Sol's pilots) and before Core's Motion, and acts on the velocity they left: while a ship
    /// touches ice, whatever it has above <see cref="IceRing.Slow"/> of its top speed shrinks by 1 / (1 + grip × dt) a tick, so it drops to the cap in a moment and, once clear, its own steering speeds it up again. The top speed is
    /// the one Flight and the pilots use: Core's <see cref="ShipStats"/> when the ship has them, else its class's with the standard engine (<see cref="ShipSpeeds"/>). A ship is the player's (Core's <see cref="Ship"/>) or a
    /// pilot's (<see cref="Npc"/>); wrecks, loot and rocks are left alone. Plain arithmetic and no random numbers, no store: nothing here is hashed but the velocity it changes, and a system with no ring does nothing at all.</summary>
    public sealed class IceSystem : ISystem
    {
        readonly IceRing[] rings;
        readonly ShipSpeeds speeds;

        public IceSystem(DataSet data, string system)
        {
            rings = IceFieldFeature.RingsOf(data, system).ToArray();
            speeds = rings.Length == 0 ? null : new ShipSpeeds(data);
        }

        /// <summary>The rings of the system this Sim was made for.</summary>
        public IReadOnlyList<IceRing> Rings => rings;

        public void Tick(Simulation sim)
        {
            if (rings.Length == 0) return;
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Bodies.Has(id) || !(world.Ships.Has(id) || world.Npcs.Has(id))) continue;
                ref var b = ref world.Bodies.Get(id);
                for (int i = 0; i < rings.Length; i++)
                {
                    var ring = rings[i];
                    if (!ring.Touches(b.Pos)) continue;
                    var top = Top(world, id);
                    var speed = b.Vel.Length;
                    var cap = top * ring.Slow;
                    if (top <= 0f || speed <= cap) break;
                    var now = cap + (speed - cap) / (1f + ring.Grip * Simulation.Dt);
                    b.Vel = b.Vel * (now / speed);
                    break;
                }
            }
        }

        /// <summary>The ship's top speed in cells a second (the same rule as Flight's and the pilots').</summary>
        float Top(World world, int id)
        {
            if (world.Ships.Has(id) && world.Stats.Has(id)) return Math.Max(0f, Ships.Cells(world.Stats.Get(id).Speed));
            var cls = world.Ships.Has(id) ? world.Ships.Get(id).Class : world.Npcs.Get(id).Class;
            return speeds.Knows(cls) ? speeds.Cells(cls) : 0f;
        }
    }
}
