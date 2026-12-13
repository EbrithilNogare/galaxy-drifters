using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>What the Lab screen puts over the picture of the room: a hint at the top right, and at the bottom the Flow key (lights the gas lines between the machines, the flow plan the user wanted as a highlight,
    /// not a screen; at the bottom because the tanks' plates hang at the top) and beside it a line for what finished last or the Sim's reason for the last refusal. What runs now is the strip of the panel on the right (LabStrip.cs).</summary>
    public sealed partial class LabScreen
    {
        void BuildTop(LabRoom room)
        {
            Kit.Button(root, 10, h - FlowH - 10, FlowW, FlowH, "Flow", () => { flowOn = !flowOn; Build(); }, z * .8f).SetOn(flowOn);
            var hint = flowOn ? "Gas is flowing to the crafter." : "Tap a machine.";
            float size = z * .9f, pillW = UiFont.WidthUnits(hint, size) + 14 * size;
            if (pillW > picW - 24) return;   // a narrow room has no room for the hint
            // top right of the room: no plate hangs there (the plates start well below the top of the room)
            Kit.Banner(root, hint, picW - 12 * z - pillW / 2f, 12 * z, Palette.Menu, size).raycastTarget = false;
        }

        /// <summary>How many units at the right edge stay clear of the web page's fullscreen button, which sits in the bottom right corner over the game.</summary>
        int FullscreenKey => big ? 72 : 40;

        int FlowW => big ? 150 : 74;
        int FlowH => big ? btn : 22;

        /// <summary>The last thing that finished (green) or why the last order was refused (red), at the bottom of the room.</summary>
        void BuildNote(LabRoom room)
        {
            var note = room.Message != null ? room.Message : room.Done == null ? null : "Last: " + room.Done;
            int left = 10 + FlowW + 12, width = picW - left - 12;
            if (note != null && width > 40) Kit.Text(root, Short(note, width, z), left, h - 10 - (FlowH + 7 * z) / 2f, room.Message != null ? Palette.Bad : Palette.Good, z, 0f, TextLook.Rim);
        }
    }
}
