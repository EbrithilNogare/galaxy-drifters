using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The line at the top for a few seconds after a press on Fire was refused: "Weapons locked: station safe zone" (docs/design/07-ui-controls.md → Fighting), the GUI's own <see cref="Kit.Banner"/> on a canvas of its own.
    /// The mark over an Alert enemy ("!") is on its label (<see cref="GD.Core.View.ShipLabel"/>).</summary>
    public sealed class LockedLine
    {
        public const string Text = "Weapons locked: station safe zone";
        const int Top = 64;   // under the rim's warning (top 40), which never shows at a station

        readonly UiRoot root;
        readonly RectTransform line;
        int builtWidth = -1;
        bool builtBig;

        LockedLine(UiRoot root, RectTransform line) { this.root = root; this.line = line; }

        /// <summary>Whether the line shows now (the tests read it).</summary>
        public bool Shown => line.gameObject.activeSelf && line.childCount > 0;

        public static LockedLine Create()
        {
            var root = UiRoot.Create("Alert HUD", 9);
            var line = Kit.Rect("Weapons locked", root.Art, 0, 0, 0, 0);
            line.gameObject.SetActive(false);
            return new LockedLine(root, line);
        }

        /// <summary>The line is made again at a new size.</summary>
        public void Begin()
        {
            if (root.Width == builtWidth && root.Big == builtBig) return;
            builtWidth = root.Width; builtBig = root.Big;
            for (int i = line.childCount - 1; i >= 0; i--) Kill(line.GetChild(i).gameObject);
            Kit.Banner(line, Text, root.Width / 2f, Top, Palette.Amber, root.Big ? 2 : 1);
        }

        /// <param name="on">Whether the line shows this frame.</param>
        public void End(bool on)
        {
            if (line.gameObject.activeSelf != on) line.gameObject.SetActive(on);
        }

        static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
