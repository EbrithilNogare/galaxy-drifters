using System;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>On the content rect of an open screen that wished a size (<see cref="HudSlots.Screen"/>): how high the content may get, and the way to make the panel as high as what is shown. The top edge and
    /// the width stay; only the bottom edge moves. A screen lays itself out in <see cref="Room"/> (never in the height it got back), so asking again cannot loop.</summary>
    public sealed class ScreenPanel : MonoBehaviour
    {
        Func<float, int> resize;

        /// <summary>The most the content can be high, in art units.</summary>
        public int Room { get; private set; }

        public void Init(int room, Func<float, int> apply) { Room = room; resize = apply; }

        /// <summary>Makes the panel fit a content <paramref name="height"/> high (at most <see cref="Room"/>); returns the content height it has now.</summary>
        public int Fit(float height) => resize(height);
    }
}
