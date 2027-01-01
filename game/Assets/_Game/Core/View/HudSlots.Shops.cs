using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>A page of the Trade screen that another feature sells on: a tab after Trade's own, at the stations where <see cref="Here"/> says yes.</summary>
    public sealed class ShopPage
    {
        /// <summary>The word on its tab.</summary>
        public string Name;
        /// <summary>Whether the station the player is at has it.</summary>
        public Func<Simulation, int, bool> Here;
        /// <summary>A number that changes with what the page shows: then it is filled again (the money is watched by the screen itself).</summary>
        public Func<Simulation, int, long> Stamp;
        /// <summary>Fills the part of the screen under the tabs.</summary>
        public ScreenFill Fill;
    }

    /// <summary>The pages other features add to the Trade screen.</summary>
    public sealed partial class HudSlots
    {
        readonly List<ShopPage> shopPages = new List<ShopPage>();

        public IReadOnlyList<ShopPage> ShopPages => shopPages;

        public void Shop(ShopPage page) => shopPages.Add(page);
    }
}
