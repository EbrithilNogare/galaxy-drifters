using System;

namespace GD.Core.Sim
{
    /// <summary>How loud a ship flies (docs/design/04-combat-death.md → The Umbra): its engines, by how fast it goes for what it can. Who hears ships instead of seeing them (Combat, the missions of the Umbra) asks here.</summary>
    public static class Noise
    {
        /// <summary>The share a drifting ship is still heard at.</summary>
        public const float Idle = .2f;
        /// <summary>The top speed (cells a second) of a ship in a game that fits none.</summary>
        const float Usual = 12f;

        /// <summary>The ship's speed as a share of its top speed, 0 to 1.</summary>
        public static float Throttle(World world, int ship)
        {
            if (!world.Bodies.Has(ship)) return 0f;
            var top = (world.Stats.Has(ship) ? Ships.Cells(world.Stats.Get(ship).Speed) : Usual) * Conditions.SpeedOf(world, ship);
            return top <= .01f ? 0f : Math.Min(1f, world.Bodies.Get(ship).Vel.Length / top);
        }

        /// <summary>How loud the ship is, <see cref="Idle"/> to 1: its engines, or everything while its guns are on (<see cref="Gunfire"/>). A Muffler takes a share off the engines (<see cref="ShipStats.Muffle"/>), never off the guns.</summary>
        public static float Of(World world, int ship) =>
            world.Find<Gunfire>() is { } guns && guns.Has(ship) && guns.Get(ship).On ? 1f : Idle + (1f - Idle) * Throttle(world, ship) * (world.Stats.Has(ship) ? 1f - world.Stats.Get(ship).Muffle : 1f);
    }

    /// <summary>Whether the guns of a player's ship are on. Whoever fights (Combat) writes it every tick; not hashed: it follows the fight.</summary>
    public struct Gunfire
    {
        public bool On;

        public static ulong Hash(ulong h, in Gunfire g) => h;
    }
}
