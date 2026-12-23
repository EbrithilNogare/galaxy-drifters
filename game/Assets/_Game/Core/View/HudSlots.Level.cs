using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>Something a player level opens, as the level window shows it: the level, the icon of the screen it belongs to (GD.UI Icons) and its name.</summary>
    public readonly struct Unlock
    {
        public readonly int Level;
        public readonly string Icon, Name;

        public Unlock(int level, string icon, string name) { Level = level; Icon = icon; Name = name; }
    }

    public delegate void UnlockSource(Simulation sim, int player, List<Unlock> into);

    /// <summary>What the level badge does (HudSlots.cs) and what the features open at a level.</summary>
    public sealed partial class HudSlots
    {
        readonly List<UnlockSource> unlocks = new List<UnlockSource>();

        /// <summary>What a press on the level badge does (the feature that owns levels puts it here before the HUD starts); null = the badge is no key.</summary>
        public Action LevelPress { get; set; }

        /// <summary>Whether the window of the badge is open: the badge is lit.</summary>
        public bool LevelOpen { get; set; }

        /// <summary>The bottom of the status panel and its strip of currencies, in GUI units from the top of the safe area (the HUD sets it when it builds): the level window hangs under it.</summary>
        public float StatusBottom { get; set; }

        /// <summary>The left edge of the status panel, in GUI units from the left of the safe area (below 0: it reaches into the strip beside a cut-out); what hangs under it starts there too.</summary>
        public float StatusLeft { get; set; } = 8f;
        /// <summary>The status panel's right edge: on a phone the gap between it and the menu keys holds the Level up box.</summary>
        public float StatusRight { get; set; } = 8f;

        /// <summary>A feature that opens things at player levels lists them, in the order of its data.</summary>
        public void Unlocks(UnlockSource source) => unlocks.Add(source);

        public void CollectUnlocks(Simulation sim, int player, List<Unlock> into)
        {
            for (int i = 0; i < unlocks.Count; i++) unlocks[i](sim, player, into);
        }
    }
}
