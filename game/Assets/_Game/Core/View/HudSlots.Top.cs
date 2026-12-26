using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>What covers the top of a phone's screen (HudSlots.cs): the parts the HUD draws there and the warning lines already placed, so that a warning line (<see cref="TopLine"/>) stands clear of them.
    /// All rects are in the HUD's units, x from the left and y from the top of the safe area.</summary>
    public sealed partial class HudSlots
    {
        readonly List<Rect> taken = new List<Rect>();
        readonly Dictionary<TopLine, Rect> topLines = new Dictionary<TopLine, Rect>();

        /// <summary>The HUD's parts; empty where no line has to make room (a desktop, no HUD).</summary>
        public IReadOnlyList<Rect> TopTaken => taken;

        /// <summary>Real pixels per unit of <see cref="TopTaken"/>.</summary>
        public float TopScale { get; private set; } = 1f;

        /// <summary>A part or a placed line changed.</summary>
        public event Action TopChanged;

        /// <summary>The HUD says every frame what it covers; nothing happens while that stays the same.</summary>
        public void Take(List<Rect> parts, float scale)
        {
            var same = parts.Count == taken.Count && scale == TopScale;
            for (var i = 0; same && i < parts.Count; i++) same = parts[i] == taken[i];
            if (same) return;
            taken.Clear();
            taken.AddRange(parts);
            TopScale = scale;
            TopChanged?.Invoke();
        }

        /// <summary>A line says where it stands in its own row, or that it no longer does.</summary>
        public void TopClaim(TopLine line, Rect? at)
        {
            var had = topLines.TryGetValue(line, out var was);
            if (at.HasValue ? had && was == at.Value : !had) return;
            if (at.HasValue) topLines[line] = at.Value; else topLines.Remove(line);
            TopChanged?.Invoke();
        }

        /// <summary>The parts and the lines that stand before <paramref name="line"/>: it goes round them.</summary>
        public void TopBefore(TopLine line, List<Rect> into)
        {
            into.Clear();
            into.AddRange(taken);
            foreach (var other in topLines) if (other.Key != line && other.Key.Before(line)) into.Add(other.Value);
        }
    }
}
