using GD.UI;
using UnityEngine;

namespace GD.Features.Garage.View
{
    public sealed partial class GarageScreen
    {
        /// <summary>The main monitor after a loss, until the next deal (docs/design/04-combat-death.md → Ship loss): what destroyed the ship, how, and what helps against it.</summary>
        void Report(RectTransform into, (string who, string how, string tip) why)
        {
            if (into == null) return;
            float mw = into.sizeDelta.x, mh = into.sizeDelta.y, width = mw - 14f;
            Frame(into, mw, mh);
            Kit.Text(into, "Destroyed by", 7, 6, Palette.Label, .6f);
            Kit.Text(into, why.who, 7, 15, Palette.Bad, Fit(why.who, width, 1.05f));
            var size = .8f;
            while (size > .5f && (UiWords.Wrap(why.how, width, size).Count + UiWords.Wrap(why.tip, width, size).Count) * 12f * size + 4f > mh - 34f) size -= .05f;
            var y = 31f;
            foreach (var l in UiWords.Wrap(why.how, width, size)) { Kit.Text(into, l, 7, y, Palette.Text, size); y += 12f * size; }
            y += 4f;
            foreach (var l in UiWords.Wrap(why.tip, width, size)) { Kit.Text(into, l, 7, y, Palette.Good, size); y += 12f * size; }
        }
    }
}
