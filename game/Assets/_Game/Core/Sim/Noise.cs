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

        /// <summary>How loud its engines are, <see cref="Idle"/> to 1.</summary>
        public static float Engines(World world, int ship) => Idle + (1f - Idle) * Throttle(world, ship);
    }
}
