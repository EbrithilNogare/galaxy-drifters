using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>What an order still wants of a resource, as the cargo window marks it: <see cref="Have"/> of <see cref="Need"/> are picked up for it.</summary>
    public readonly struct CargoWant
    {
        public readonly string Resource, Order;
        public readonly int Have, Need;

        public CargoWant(string resource, string order, int have, int need) { Resource = resource; Order = order; Have = have; Need = need; }
    }

    public delegate void CargoWants(Simulation sim, int player, List<CargoWant> into);

    /// <summary>Cargo sold from the cargo window, where the ship is (the feature that trades does it): only a ship that can sell away from a station has keys for it there.</summary>
    public interface ICargoSale
    {
        /// <summary>True when the ship can sell away from a station. <paramref name="percent"/>: how much of a station's price it gets here and now, 0 when it cannot sell just now.</summary>
        bool Here(Simulation sim, int player, out int percent);
        /// <summary>The Lode that all of an ore aboard brings at that share of the price.</summary>
        int Pays(Simulation sim, int player, string ore, int percent);
        /// <summary>Sells all of an ore aboard.</summary>
        void Sell(string ore);
    }

    /// <summary>The cargo row of the status panel as a key, and who wants what is in the hold.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>What a press on the cargo row does (the feature that owns the hold puts it here before the HUD starts); null = the row is no key.</summary>
        public Action CargoPress { get; set; }

        /// <summary>Whether the cargo window is open: the row is lit.</summary>
        public bool CargoOpen { get; set; }

        /// <summary>The feature with the orders lists what they collect.</summary>
        public CargoWants Wants { get; set; }

        /// <summary>Who sells the cargo from the cargo window; null = nobody.</summary>
        public ICargoSale Sale { get; set; }
    }
}
