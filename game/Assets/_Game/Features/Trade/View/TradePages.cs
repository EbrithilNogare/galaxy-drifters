using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>The pages other features sell on (Core.View's <see cref="ShopPage"/>): a tab after Sell and Buy at the stations that have one. It lies over the hall, which goes dim behind it.</summary>
    public sealed partial class TradeScreen
    {
        readonly List<ShopPage> pages = new List<ShopPage>();   // those of this station, in the order of their tabs

        /// <summary>The words on the tabs at this station.</summary>
        string[] Names(Simulation sim)
        {
            pages.Clear();
            var names = new List<string>(TabNames);
            foreach (var page in view.Hud.ShopPages) if (sim != null && page.Here(sim, view.Player)) { pages.Add(page); names.Add(page.Name); }
            return names.ToArray();
        }

        /// <summary>What the pages show, for the screen's key.</summary>
        long Pages(Simulation sim)
        {
            long key = 0;
            foreach (var page in pages) key = key * 31 + page.Stamp(sim, view.Player);
            return key * 104729L;
        }

        void Page()
        {
            Kit.Dim(root, .8f).transform.SetSiblingIndex(pictureFrame ? 1 : 0);   // over the hall, under the tabs; it takes the presses too: the platforms behind are not in reach
            pages[tab - TabNames.Length].Fill(Kit.Rect("Page", root, 0, top, w, h - top), big);
        }
    }
}
