using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>The row of module keys at the bottom right of the flight screen.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>A key at the bottom right (a module the player switches) says whether it is there and how high it reaches (units from the bottom, 0: not there). They stand side by side from the right in the
        /// order they first said it (<see cref="CornerPlace"/>); <see cref="CornerSpot"/> says where exactly.</summary>
        public void Corner(string id, float top)
        {
            var i = corner.FindIndex(k => k.id == id);
            if (i < 0) corner.Add((id, top)); else corner[i] = (id, top);
        }

        readonly List<(string id, float top)> corner = new List<(string, float)>();

        /// <summary>How many keys stand to the right of this one now.</summary>
        public int CornerPlace(string id)
        {
            var n = 0;
            foreach (var k in corner) { if (k.id == id) break; if (k.top > 0f) n++; }
            return n;
        }

        /// <summary>How high the keys at the bottom right reach, 0 with none: a toast there stands on them.</summary>
        public float CornerTop { get { var top = 0f; foreach (var k in corner) top = Math.Max(top, k.top); return top; } }
    }
}
