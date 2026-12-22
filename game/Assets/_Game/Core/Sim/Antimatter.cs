using System;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>Antimatter, the premium currency (docs/design/02-resources.md → Selling and money): a counter on the player's ship, 0 until something gives some (the daily reward). The lab's upgrades to levels 9 and 10 spend it; the HUD shows it next to Lode.
    /// Core's, because no feature owns it. The component exists only once there is something to count (a grant or a save that holds some), so a game that never has any hashes as before.</summary>
    public struct Antimatter
    {
        public int Amount;

        internal static ulong Hash(ulong h, in Antimatter a) => SimHash.Mix(h, (ulong)(uint)a.Amount);

        internal static void State(in Antimatter a, Json e) => e.Add("antimatter", Json.Of(a.Amount));

        /// <summary>The way a feature pays Antimatter to a ship: adds <paramref name="amount"/> (below 1: nothing; the total stops at <see cref="Save.MaxSingle"/>) and returns whether it was added.
        /// False when the game has no <see cref="Treasury"/> (nobody keeps the currency) or the entity is no ship. The only door: the Debug grant (<see cref="Treasury.Grant"/>) goes through it too.</summary>
        public static bool Give(World world, int entity, long amount)
        {
            var amounts = world.Find<Antimatter>();
            if (amounts == null || amount < 1 || !world.Ships.Has(entity)) return false;
            var have = amounts.Has(entity) ? amounts.Get(entity).Amount : 0;
            amounts.Set(entity, new Antimatter { Amount = (int)Math.Min((long)have + Math.Min(amount, GD.Core.Sim.Save.MaxSingle), GD.Core.Sim.Save.MaxSingle) });
            return true;
        }
    }

    /// <summary>Gives and keeps <see cref="Antimatter"/>. Features pay it through <see cref="Antimatter.Give"/> (the daily reward); the Debug tool is <see cref="Grant"/>. It is saved with the pilot.</summary>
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
                Antimatter.Give(sim.World, c.Entity, (long)Math.Min(c.Point.X, 1e9f));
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
