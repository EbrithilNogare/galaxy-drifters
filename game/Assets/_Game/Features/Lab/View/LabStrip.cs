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

        void Strip(LabRoom room, Transform parent, int y, int height)
        {
            var card = Kit.Card(parent, 0, y, rw, height, 3, Plain);
            int labelW = PixelFont.Width(PixelFont.Normalize("Research"), 1) + 10, full = rw - 16;
            for (var slot = 0; slot < 3; slot++)
            {
                var s = slot;
                var ty = 5 + slot * StripLine;
                Kit.Text(card.transform, slot == 0 ? "Upgrade" : slot == 1 ? "Craft" : "Research", 8, ty, Palette.Dim, 1);
                var what = Kit.Text(card.transform, "", 8 + labelW, ty, Palette.White, 1);
                var time = Kit.Text(card.transform, "", rw - 8, ty, Palette.Chosen, 1, 1f);
                var last = long.MinValue;
                live.Add(r =>
                {
                    var plan = r.Plan;
                    long id = 0, left = 0;   // what runs (0: nothing) and its ticks left
                    if (s == 0 && r.UpPart >= 0) { id = Mix(r.UpPart + 1, r.UpTo); left = r.UpLeft; }
                    else if (s == 1 && r.QueueCount > 0) { id = Mix(r.Queue[0] + 1, r.QueueCount); left = r.CraftLeft; }
                    else if (s == 2 && r.ResTopic >= 0) { id = r.ResTopic + 1; left = r.ResLeft; }
                    var sig = Mix(id, id == 0 ? 0 : Seconds(left));
                    if (sig == last) return;
                    last = sig;
                    string name = null;
                    if (s == 0 && r.UpPart >= 0) name = plan.PartName(r.UpPart) + " to " + r.UpTo;
                    else if (s == 1 && r.QueueCount > 0) name = plan.RecipeName[r.Queue[0]] + (r.QueueCount > 1 ? " +" + (r.QueueCount - 1) : "");
                    else if (s == 2 && r.ResTopic >= 0) name = plan.TopicName[r.ResTopic];
                    var text = name == null ? "" : LabText.Time(left);
                    time.Text = text;
                    // the name takes what the label and the time leave
                    what.Text = name == null ? "Idle" : Short(name, full - labelW - PixelFont.Width(PixelFont.Normalize(text), 1) - 10, 1);
                    what.Color = name == null ? Palette.Dim : Palette.White;
                });
            }
            Kit.Text(card.transform, Short(room.Done == null ? "Nothing has finished yet." : "Last: " + room.Done, full, 1), 8, 5 + 3 * StripLine, Palette.Good, 1);
            if (room.Message != null) Kit.Text(card.transform, Short(room.Message, full, 1), 8, 5 + 4 * StripLine, Palette.Bad, 1);
        }
    }
}
