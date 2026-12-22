using System;
using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What a thing on a rack is to the player: owned, for sale, or not earned yet.</summary>
    public enum RackState { Own, Sale, Locked }

    /// <summary>One thing on a <see cref="ScreenRack"/>: its two colours (null: the model's own), its state and whether it is the one shown now.</summary>
    public readonly struct RackItem
    {
        public readonly string Id;
        public readonly PaintColours? Colours;
        public readonly RackState State;
        public readonly bool On;

        public RackItem(string id, PaintColours? colours, RackState state, bool on) { Id = id; Colours = colours; State = state; On = on; }
    }

    /// <summary>What one feature puts on the 3D rack in the room of another feature's screen (the paints in the Garage) without either knowing the other: the things on it, what the rack's monitor says, and what a
    /// press on a thing or on the monitor's key does. The screen draws the rack again when <see cref="Key"/> changes. The ship is the class the screen shows.</summary>
    public sealed class ScreenRack
    {
        /// <summary>Everything the rack shows as one number (sim, player, ship); read every frame.</summary>
        public Func<Simulation, int, string, long> Key;
        /// <summary>Fills the list with the things on the rack for a ship, in their order.</summary>
        public Action<string, List<RackItem>> Items;
        /// <summary>A press on a thing: the ship, the thing's id (null: back to the one the ship has) and the open screen (gone once the screen closes).</summary>
        public Action<string, string, Transform> Pick;
        /// <summary>Whether another thing is shown on this ship than the one it has.</summary>
        public Func<string, bool> Trying;
        /// <summary>Writes on the monitor's canvas (about 100 units wide) and returns where its key is in it, from the top left (zero: nothing to press).</summary>
        public Func<RectTransform, string, Rect> Write;
        /// <summary>A press on the monitor's key: the deed it names, when it may be done.</summary>
        public Action<string> Deed;
    }
}
