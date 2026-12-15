using System;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>Antimatter, the premium currency (docs/design/02-resources.md → Selling and money): a counter on the player's ship, 0 until something gives some. Nothing spends it yet; the HUD shows it next to Lode.
    /// Core's, because no feature owns it. The component exists only once there is something to count (a grant or a save that holds some), so a game that never has any hashes as before.</summary>
    public struct Antimatter
    {
        public int Amount;

        internal static ulong Hash(ulong h, in Antimatter a) => SimHash.Mix(h, (ulong)(uint)a.Amount);

        internal static void State(in Antimatter a, Json e) => e.Add("antimatter", Json.Of(a.Amount));
    }

    /// <summary>Gives and keeps <see cref="Antimatter"/>. The only way to get some today is the Debug tool (<see cref="Grant"/>); it is saved with the pilot.</summary>
    public sealed class Treasury : ISystem, IHasStores, ISaves
    {
        /// <summary>Debug tool, anywhere: adds <c>point.x</c> Antimatter. Entity = the ship.</summary>
        public const string Grant = "debug.antimatter";

        Store<Antimatter> amounts;

        public void AddStores(World world)
        {
            if (amounts != null) throw new InvalidOperationException("this Treasury already belongs to a Simulation: make one per Simulation");
            amounts = world.AddStore<Antimatter>(Antimatter.Hash, Antimatter.State);
        }

        public void Tick(Simulation sim)
        {
            foreach (var c in sim.Commands)
            {
                if (c.Type != Grant || !sim.World.Ships.Has(c.Entity) || !(c.Point.X >= 1f)) continue;   // also NaN
                var have = amounts.Has(c.Entity) ? amounts.Get(c.Entity).Amount : 0;
                amounts.Set(c.Entity, new Antimatter { Amount = (int)Math.Min((long)have + (long)Math.Min(c.Point.X, 1e9f), GD.Core.Sim.Save.MaxSingle) });
            }
        }

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (amounts.Has(player)) into.Antimatter = amounts.Get(player).Amount;
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            if (from.Antimatter > 0) amounts.Set(player, new Antimatter { Amount = from.Antimatter });
        }
    }
}
