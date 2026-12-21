using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The floor keys at the left of the Fit screen: top down Hull, then the highest floor down to 1; each at least the phone's tap height on a phone.</summary>
    public sealed partial class FitScreen
    {
        // ---- the floor keys: small square keys, "Deck" over a big number, the Hull with a laser (the phone version of the user's pick, on every screen)

        /// <summary>The layer of each floor key as drawn, top down (the tests read them).</summary>
        public List<int> KeyLayers { get; } = new List<int>();

        /// <summary>A floor key's side: at least the phone's tap height on a phone (<paramref name="big"/>).</summary>
        public static int KeyHeight(bool big, int tapMin) => big ? Mathf.Max(tapMin, 64) : 46;

        void Keys(int floors)
        {
            int kh = KeyHeight(big, view.Hud.TapMin), gap = Mathf.RoundToInt(6 * zt);
            KeyLayers.Clear();
            for (var n = 0; n <= floors; n++)   // top down: Hull, then the highest deck, down to Deck 1
            {
                var index = floors - n;
                KeyLayers.Add(index);
                var b = Kit.Button(shipRoot, 0, shipRect.y + n * (kh + gap), keysW, kh, "", () => ShowLayer(index), zt);
                b.SetOn(index == layer);
                var ink = index == layer ? Palette.White : Palette.Menu;
                Kit.Text(b.transform, index == floors ? "Hull" : "Deck", keysW / 2f, kh * .16f, Palette.Label, .75f * zt, .5f);
                if (index == floors) Kit.Icon(b.transform, "Laser", keysW / 2f, kh * .62f, kh * .42f / Icons.Size).color = ink;
                else Kit.Text(b.transform, (index + 1).ToString(), keysW / 2f, kh * .42f, ink, 2.4f * zt, .5f, index == layer ? TextLook.Glow : TextLook.Plain);
            }
        }
    }
}
