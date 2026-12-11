using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The strip under the tabs: what runs now, the three slots of the lab (one upgrade, one craft, one research, each with what runs and the time left), the one-line note of what finished last and the Sim's reason for the last refusal.</summary>
    public sealed partial class LabScreen
    {
        int StripHeight() => 5 * Line + 10;

        void Strip(LabRoom room, Transform parent, int y, int height)
        {
            var card = Kit.Card(parent, 0, y, rw, height, 3, Plain);
            var labelW = PixelFont.Width(PixelFont.Normalize("Research"), z) + 10;
            for (var slot = 0; slot < 3; slot++)
            {
                var s = slot;
                var ty = 5 + slot * Line;
                Txt(card.transform, slot == 0 ? "Upgrade" : slot == 1 ? "Craft" : "Research", 8, ty, Palette.Dim);
                var what = Txt(card.transform, "", 8 + labelW, ty, Palette.White);
                var time = Txt(card.transform, "", rw - 8, ty, Palette.Chosen, 1f);
                live.Add(r =>
                {
                    var plan = r.Plan;
                    string name = null;
                    var left = 0;
                    if (s == 0 && r.UpPart >= 0) { name = plan.PartName(r.UpPart) + " to " + r.UpTo; left = r.UpLeft; }
                    else if (s == 1 && r.QueueCount > 0) { name = plan.RecipeName[r.Queue[0]] + (r.QueueCount > 1 ? " +" + (r.QueueCount - 1) : ""); left = r.CraftLeft; }
                    else if (s == 2 && r.ResTopic >= 0) { name = plan.TopicName[r.ResTopic]; left = r.ResLeft; }
                    what.Text = name ?? "Idle";
                    what.Color = name == null ? Palette.Dim : Palette.White;
                    time.Text = name == null ? "" : LabText.Time(left);
                });
            }
            Txt(card.transform, room.Done == null ? "Nothing has finished yet." : "Last: " + room.Done, 8, 5 + 3 * Line, Palette.Good);
            if (room.Message != null) Txt(card.transform, room.Message, 8, 5 + 4 * Line, Palette.Bad);
        }
    }
}
