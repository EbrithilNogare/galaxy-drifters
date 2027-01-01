using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Names keep out from behind the HUD (card #470): a label that would stand behind a panel hangs under its ship instead, while there is room; the label of the ship you fight, when its ship is behind the
    /// panel too, hangs from the panel's lower edge. The label still belongs to its ship and moves with it.</summary>
    public sealed partial class ShipLabels
    {
        /// <summary>How far a label must be clear of a panel before it goes back over its ship, and how far under a panel one hangs (shares of half the screen's height).</summary>
        const float Back = .06f, Under = .03f;

        static readonly List<Rect> panels = new List<Rect>();

        /// <summary>The row of keys at the bottom of the screen, a share of it like <see cref="Panels"/> (a zero rect: none): names and arrows stand on it, never behind it. Whoever shows the row sets it every frame.</summary>
        public static Rect Floor { get; set; }

        /// <summary>How high the floor reaches there (0: it is not there), for something <paramref name="half"/> wide to each side; all shares of the screen.</summary>
        public static float FloorAt(float x, float half) => Floor.width > 0f && x + half > Floor.xMin && x - half < Floor.xMax ? Floor.yMax : 0f;

        /// <summary>The HUD says which parts of the screen its panels take: shares of the screen from its lower left corner. Read every frame.</summary>
        public static void Panels(IReadOnlyList<Rect> shares)
        {
            panels.Clear();
            for (var i = 0; i < shares.Count; i++) panels.Add(shares[i]);
        }

        /// <summary>Puts a label where it can be read: over its ship (its foot is <paramref name="foot"/>), or under it when a panel is there.</summary>
        void Stand(ShipLabel label, Vector3 foot, Vector3 at, float radius, in LabelInfo info)
        {
            var under = info.Below;
            if (!info.Below)
            {
                label.Under = Behind(Seen(label, foot, radius, false), label.Under ? Back : 0f, out _) && RoomUnder(label, ref foot, at, radius, info);
                under = label.Under;
            }
            label.Hang(under);
            var p = Front(foot, radius + Push);
            label.Place(p, cam.transform.rotation, Unit(p));
        }

        /// <summary>Where the label's words would be seen with its foot there.</summary>
        Rect Seen(ShipLabel label, Vector3 foot, float radius, bool under)
        {
            var p = Front(foot, radius + Push);
            return label.Box(cam, p, cam.transform.rotation, Unit(p), under);
        }

        /// <summary>Whether a box (in <see cref="ShipLabel.Seen"/>'s measure) lies behind a panel, and which one.</summary>
        bool Behind(Rect box, float margin, out Rect panel)
        {
            var wide = cam.aspect;
            foreach (var s in panels)
            {
                panel = Rect.MinMaxRect((s.xMin * 2f - 1f) * wide, s.yMin * 2f - 1f, (s.xMax * 2f - 1f) * wide, s.yMax * 2f - 1f);
                if (box.xMin < panel.xMax + margin && box.xMax > panel.xMin - margin && box.yMin < panel.yMax + margin && box.yMax > panel.yMin - margin) return true;
            }
            panel = default;
            return false;
        }
    }
}
