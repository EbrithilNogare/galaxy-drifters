using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>What the Lab screen puts over the picture of the room itself (no panel open): the Flow key (lights the gas lines between the machines, the flow plan the user wanted as a highlight, not a screen), a hint, and at the bottom the
    /// three lanes of the lab, one upgrade, one craft and one research, each with what runs and the time left, with a line for what finished last and the Sim's reason for the last refusal. The numbers follow the Sim five times a second.</summary>
    public sealed partial class LabScreen
    {
        void BuildTop(LabRoom room)
        {
            int cw = big ? 150 : 74, ch = big ? btn : 22;
            Kit.Button(root, 10, 10, cw, ch, "Flow", () => { flowOn = !flowOn; Build(); }, z * .8f).SetOn(flowOn);
            if (closeup) return;
            var hint = flowOn ? "Gas is flowing to the crafter." : "Tap a machine.";
            float size = z * .9f, pillH = UiFont.Cap * size + 8 * size, pillW = UiFont.WidthUnits(hint, size) + 14 * size;
            // top right: no plate hangs there (the plates start well below the top of the room)
            Kit.Banner(root, hint, w - 12 - pillW / 2f, 10 + (ch - pillH) / 2f, Palette.Menu, size).raycastTarget = false;
        }

        /// <summary>How many units at the right edge stay clear of the web page's fullscreen button, which sits in the bottom right corner over the game.</summary>
        int FullscreenKey => big ? 72 : 40;

        /// <summary>The height the lanes take at the bottom of the picture, with their margin and the line of the last thing that finished.</summary>
        int LaneBlock => 2 * 11 * z + 12 + 8 + 11 * z + 8;

        void BuildLanes(LabRoom room)
        {
            int line = 11 * z, height = 2 * line + 12;
            int width = Mathf.Min(3 * (big ? 250 : 170) + 8, w - 24 - FullscreenKey), laneW = (width - 8) / 3;
            int x = 12, y = h - height - 8;
            var card = Kit.Card(root, x, y, width, height, 6, FrameStyle.Screen);   // nearly solid: the room behind must not show through the words
            var names = new[] { "Upgrade", "Craft", "Research" };
            for (var slot = 0; slot < 3; slot++)
            {
                var s = slot;
                int lx = 8 + slot * laneW, full = laneW - 16;
                if (slot > 0) Kit.Rule(card.transform, lx - 5, 6, 1, .3f).rectTransform.sizeDelta = new Vector2(1, height - 12);
                Kit.Text(card.transform, names[slot], lx, 6, Palette.Dim, z);
                var what = Kit.Text(card.transform, "", lx, 6 + line, Palette.White, z);
                var time = Kit.Text(card.transform, "", lx + full, 6, Palette.Chosen, z, 1f);
                var last = long.MinValue;
                live.Add(r =>
                {
                    Lane(r, s, out var name, out var left);
                    var sig = Mix(name == null ? 0 : name.GetHashCode(), name == null ? 0 : Seconds(left));
                    if (sig == last) return;
                    last = sig;
                    time.Text = name == null ? "" : LabText.Time(left);
                    what.Text = name == null ? "Idle" : Short(name, full, z);
                    what.Color = name == null ? Palette.Dim : Palette.White;
                });
            }
            var note = room.Message != null ? room.Message : room.Done == null ? null : "Last: " + room.Done;
            if (note != null) Kit.Text(root, Short(note, width, z), x + width / 2f, y - line - 3, room.Message != null ? Palette.Bad : Palette.Good, z, .5f, TextLook.Rim);
        }
    }
}
