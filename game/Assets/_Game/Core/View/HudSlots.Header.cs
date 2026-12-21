using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The header of the open menu screen (HudSlots.cs): the band the warning lines stand in and which of them holds it.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>The free part of the open menu screen's header, between its title and its Close key (art units; x from the left and y from the top of the safe area); null while no screen is open. The HUD sets it
        /// (<see cref="Header"/>), the warning lines stand in it (<see cref="TopLine"/>).</summary>
        public Rect? HeaderBand { get; private set; }

        /// <summary>The band or the line that holds it changed.</summary>
        public event Action HeaderChanged;

        /// <summary>How much free room there is above the open screen's panel (art units from the top of the safe area): a line too long for the band stands in its own row if that ends above the panel.</summary>
        public float HeaderClear { get; private set; }

        public void Header(Rect? band, float clear = 0)
        {
            if (HeaderBand == band && HeaderClear == clear) return;
            HeaderBand = band; HeaderClear = clear;
            HeaderChanged?.Invoke();
        }

        readonly Dictionary<object, int> headerClaims = new Dictionary<object, int>();

        /// <summary>A line wants the header band (or no longer does); of those that do, the one of the highest rank holds it.</summary>
        public void HeaderClaim(object line, int rank, bool wants)
        {
            if (wants == headerClaims.ContainsKey(line)) return;
            if (wants) headerClaims[line] = rank; else headerClaims.Remove(line);
            HeaderChanged?.Invoke();
        }

        public bool HeaderHolds(object line)
        {
            if (!headerClaims.TryGetValue(line, out var mine)) return false;
            foreach (var other in headerClaims.Values) if (other > mine) return false;
            return true;
        }
    }
}
