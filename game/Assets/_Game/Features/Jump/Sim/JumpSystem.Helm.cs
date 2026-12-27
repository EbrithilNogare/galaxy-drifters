using System;
using GD.Core.Sim;

namespace GD.Features.Jump.Sim
{
    /// <summary>While a jump charges the drive takes the ship's helm (Core's <see cref="Helm"/>, which Flight obeys): the ship brakes to rest, inside the arc it charges in, and turns its nose to the neighbour; a jump to Earth
    /// has no arc and no way to face. A crossing takes no helm: the ship flies itself into the hole.</summary>
    public sealed partial class JumpSystem
    {
        /// <summary>How far inside its arc the ship comes to rest: cells from the ring's edges, degrees from the arc's.</summary>
        const float Inside = 1f, InsideDegrees = .5f;

        /// <summary>The helm as the charge of this tick leaves it: taken when a charge has just begun, given back when it ended, whatever ended it.</summary>
        void SteerHelm(World world, int ship, in JumpDrive d)
        {
            if (!d.Charging || d.Holing) { world.Helms.Remove(ship); return; }
            if (world.Helms.Has(ship) || !world.Bodies.Has(ship)) return;
            var body = world.Bodies.Get(ship);
            var helm = new Helm { Rest = body.Pos + body.Vel * (1f / tuning.Brake), Brake = tuning.Brake };
            if (!d.Far)
            {
                helm.Rest = JumpFeature.Within(tuning, Gates[d.Gate], places.Get(ship), helm.Rest, Inside, InsideDegrees);
                helm.Heading = Heading.Wrap(Gates[d.Gate].Degrees * MathF.PI / 180f);
                helm.Turns = true;
            }
            world.Helms.Set(ship, helm);
        }
    }
}
