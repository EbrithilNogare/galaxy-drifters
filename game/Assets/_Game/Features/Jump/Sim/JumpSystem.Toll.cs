using System;
using GD.Core.Sim;

namespace GD.Features.Jump.Sim
{
    /// <summary>The toll of a jump (docs/design/05-energy-flight.md → Jumps between systems): some systems ask Lode for every jump in and out (<see cref="JumpGate.Toll"/>, <see cref="JumpFar.TollTo"/>). It is taken with the fuel cell in the tick
    /// the jump is done, never for a charge that was stopped, out of Core's <see cref="Wallet"/>; who has less pays what there is and still jumps, so nobody is ever stuck.</summary>
    public sealed partial class JumpSystem
    {
        Store<Wallet> wallets;

        /// <summary>The toll of the jump the skill Earth and back would make now.</summary>
        public int FarToll(World world, int ship) => Far.TollTo(FarTarget(world, ship));

        /// <summary>What the ship would pay of that toll now: all of it, or the Lode it has.</summary>
        public int PaysOf(World world, int ship, int toll) => Math.Min(toll, Math.Max(0, Wallet.FreeOf(world, ship)));

        void PayToll(World world, int ship, ref JumpDrive d, int toll)
        {
            d.Toll = toll; d.Paid = 0;
            var pays = PaysOf(world, ship, toll);
            if (pays <= 0) return;
            wallets ??= world.Find<Wallet>();
            if (wallets.Get(ship).TryPay(pays)) d.Paid = pays;
        }
    }
}
