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
        readonly Dictionary<string, ScreenWish> wishes = new Dictionary<string, ScreenWish>();

        void Wish(string id, ScreenWish wish)
        {
            if (wish != null) wishes[id] = wish; else wishes.Remove(id);
        }

        public ScreenWish WishOf(string id) => wishes.TryGetValue(id, out var wish) ? wish : null;
    }
}
