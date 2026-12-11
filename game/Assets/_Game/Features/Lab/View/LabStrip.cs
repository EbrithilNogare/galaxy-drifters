using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The strip under the tabs: what runs now, the three slots of the lab (one upgrade, one craft, one research, each with what runs and the time left), the one-line note of what finished last and the Sim's reason for the last
    /// refusal. Every line is measured with the font: the name of what runs is cut short to leave room for its time, the note and the reason to the width of the strip. The words are made only when what runs or its seconds change.</summary>
    public sealed partial class LabScreen
    {
        int StripHeight() => 5 * Line + 10;

        void Strip(LabRoom room, Transform parent, int y, int height)
        {
            var card = Kit.Card(parent, 0, y, rw, height, 3, Plain);
            int labelW = PixelFont.Width(PixelFont.Normalize("Research"), z) + 10, full = rw - 16;
            for (var slot = 0; slot < 3; slot++)
            {
                var s = slot;
                var ty = 5 + slot * Line;
                Txt(card.transform, slot == 0 ? "Upgrade" : slot == 1 ? "Craft" : "Research", 8, ty, Palette.Dim);
                var what = Txt(card.transform, "", 8 + labelW, ty, Palette.White);
                var time = Txt(card.transform, "", rw - 8, ty, Palette.Chosen, 1f);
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
                    what.Text = name == null ? "Idle" : Short(name, full - labelW - PixelFont.Width(PixelFont.Normalize(text), z) - 10, z);
                    what.Color = name == null ? Palette.Dim : Palette.White;
                });
            }
            Txt(card.transform, Short(room.Done == null ? "Nothing has finished yet." : "Last: " + room.Done, full, z), 8, 5 + 3 * Line, Palette.Good);
            if (room.Message != null) Txt(card.transform, Short(room.Message, full, z), 8, 5 + 4 * Line, Palette.Bad);
        }
    }
}
