using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The one line at the bottom of the Lab screen (the user's pick "Plates on pins"): what came in while the game was closed and what was made (the gas of every tank, the cells and parts; only when a whole unit came in, and until the player's first order), else the Sim's reason
    /// for the last refusal (light red), else the last thing that finished (green). A pill in the middle of the screen's foot, cut to its width.</summary>
    public sealed partial class LabScreen
    {
        float NewsH => UiFont.Cap * z + 8 * z;

        /// <summary>What the line says now, and whether it is a refusal (the tests read it).</summary>
        public string News(out bool refused)
        {
            refused = false;
            var room = Room;
            if (room == null) return null;
            if (room.AwayNews)
            {
                var plan = room.Plan;
                var text = "Away " + LabText.Span(room.AwaySeconds) + ":";
                for (var g = 0; g < plan.Gases && g < room.AwayGas.Length; g++) if (room.AwayGas[g] > 0) text += "  +" + room.AwayGas[g] + " " + Symbol(plan, g);
                var made = "";
                if (room.AwayParts > 0) made += room.AwayParts + " module parts";
                if (room.AwayCells > 0) made += (made.Length > 0 ? ", " : "") + room.AwayCells + (room.AwayCells == 1 ? " fuel cell" : " fuel cells");
                return made.Length > 0 ? text + "   ·   Made " + made : text;
            }
            if (room.Message != null) { refused = true; return room.Message; }
            return room.Done == null ? null : "Last: " + room.Done;
        }

        void BuildNews(LabRoom room)
        {
            var text = News(out var refused);
            if (text == null) return;
            var pill = Kit.Banner(root, LabKit.Short(text, w - 60 * z, z), w / 2f, h - NewsH - 4 * z, refused ? Palette.Bad : Palette.Good, z);
            pill.raycastTarget = false;
        }
    }
}
