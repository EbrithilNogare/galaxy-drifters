using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GD.Core.View
{
    /// <summary>Whether a screen point is over something of the GUI that catches presses (a button, a frame): a press there belongs to the GUI, never to the world
    /// (the ship's movement, the zoom). The one EventSystem says; none = nothing.</summary>
    public static class GuiHits
    {
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        public static bool Over(Vector2 screen)
        {
            var events = EventSystem.current;
            if (!events) return false;
            Hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screen }, Hits);
            return Hits.Count > 0;
        }
    }
}
