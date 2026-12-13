using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The strip under the tabs: what runs now, the three slots of the lab (one upgrade, one craft, one research, each with what runs and the time left), the one-line note of what finished last and the Sim's reason for the last
    /// refusal. It is always in size 1 text and five lines high, also on a phone, so it leaves the lists their room. Every line is measured with the font: the name of what runs is cut short to leave room for its time, the note and the reason to the width of the strip. The words are made only when what runs or its seconds change.</summary>
    public sealed partial class LabScreen
    {
        const int StripLine = 11;

        int StripHeight() => 5 * StripLine + 10;

        /// <summary>What the slot runs now (0 the upgrade, 1 the craft, 2 the research): its name (null: idle) and its ticks left.</summary>
        static void Lane(LabRoom r, int slot, out string name, out long left)
        {
            var plan = r.Plan;
            name = null; left = 0;
            if (slot == 0 && r.UpPart >= 0) { name = plan.PartName(r.UpPart) + " to " + r.UpTo; left = r.UpLeft; }
            else if (slot == 1 && r.QueueCount > 0) { name = plan.RecipeName[r.Queue[0]] + (r.QueueCount > 1 ? " +" + (r.QueueCount - 1) : ""); left = r.CraftLeft; }
            else if (slot == 2 && r.ResTopic >= 0) { name = plan.TopicName[r.ResTopic]; left = r.ResLeft; }
        }

        void Strip(LabRoom room, Transform parent, int y, int height)
        {
            var card = Kit.Card(parent, 0, y, rw, height, 3, Plain);
            int labelW = UiFont.WidthUnits(("Research"), 1) + 10, full = rw - 16 - FullscreenKey;   // the web page's fullscreen key covers the bottom right corner
            for (var slot = 0; slot < 3; slot++)
            {
                var s = slot;
                var ty = 5 + slot * StripLine;
                Kit.Text(card.transform, slot == 0 ? "Upgrade" : slot == 1 ? "Craft" : "Research", 8, ty, Palette.Dim, 1);
                var what = Kit.Text(card.transform, "", 8 + labelW, ty, Palette.White, 1);
                var time = Kit.Text(card.transform, "", rw - 8 - FullscreenKey, ty, Palette.Chosen, 1, 1f);
                var last = long.MinValue;
                live.Add(r =>
                {
                    Lane(r, s, out var name, out var left);
                    var sig = Mix(name == null ? 0 : name.GetHashCode(), name == null ? 0 : Seconds(left));
                    if (sig == last) return;
                    last = sig;
                    var text = name == null ? "" : LabText.Time(left);
                    time.Text = text;
                    // the name takes what the label and the time leave
                    what.Text = name == null ? "Idle" : Short(name, full - labelW - UiFont.WidthUnits((text), 1) - 10, 1);
                    what.Color = name == null ? Palette.Dim : Palette.White;
                });
            }
            Kit.Text(card.transform, Short(room.Done == null ? "Nothing has finished yet." : "Last: " + room.Done, full, 1), 8, 5 + 3 * StripLine, Palette.Good, 1);
            if (room.Message != null) Kit.Text(card.transform, Short(room.Message, full, 1), 8, 5 + 4 * StripLine, Palette.Bad, 1);
        }
    }
}
