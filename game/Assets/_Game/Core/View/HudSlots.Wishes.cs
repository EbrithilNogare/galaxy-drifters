using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The size a screen wishes for its panel (art units; <paramref name="big"/>: a phone): x the width of its content, y the content height the panel is centred for (its top edge stays there, whatever
    /// height the screen then takes: <see cref="ScreenPanel"/>). Both are cut to what the full panel has (<c>float.PositiveInfinity</c>: all of it).</summary>
    public delegate Vector2 ScreenWish(bool big);

    /// <summary>The panel sizes screens wish for (HudSlots.cs): a screen with none gets the full panel.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>What an achievement asks for, by its id (the feature that has achievements puts it here; null: none has): whoever gives something for one says it.</summary>
        public System.Func<string, string> DeedAsks { get; set; }
        /// <summary>What an achievement gives, by its id, null for nothing (the feature that gives it puts it here).</summary>
        public System.Func<string, string> DeedGives { get; set; }
        /// <summary>The two colours of the paint an achievement gives, by its id, null when it gives none.</summary>
        public System.Func<string, PaintColours?> DeedPaint { get; set; }

        readonly Dictionary<string, ScreenWish> wishes = new Dictionary<string, ScreenWish>();

        void Wish(string id, ScreenWish wish)
        {
            if (wish != null) wishes[id] = wish; else wishes.Remove(id);
        }

        public ScreenWish WishOf(string id) => wishes.TryGetValue(id, out var wish) ? wish : null;
    }
}
