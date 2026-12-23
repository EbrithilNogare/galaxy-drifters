using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.CloudSave.View
{
    /// <summary>The pilot's card on the Account screen's home page: the rank star with the level and the class's name, and beside it the numbers the features put on <see cref="HudSlots.Facts"/>.
    /// The numbers follow the game while the page is open.</summary>
    public sealed partial class AccountScreen
    {
        const int Columns = 4;

        ViewContext view;
        readonly List<(UiText text, PilotFact fact)> facts = new List<(UiText, PilotFact)>();

        int FactRows => (view.Hud.Facts.Count + Columns - 1) / Columns;
        int FactHeight => big ? shownSignedIn ? 36 : 50 : 30;   // signed in, two rows of keys leave a phone less room
        int FactsHeight => FactRows * FactHeight + Mathf.Max(0, FactRows - 1) * 4;
        int BadgeHeight => big ? 76 : 60;

        int PilotHeight => Mathf.Max(BadgeHeight, FactsHeight);

        void PilotCard(int y)
        {
            var level = view.Driver.Sim == null ? null : view.Hud.ReadStat(HudSlots.Level, view.Driver.Sim, view.Player);
            var now = level.HasValue ? Mathf.RoundToInt(level.Value.value) : 1;
            var rank = view.Hud.Rank?.Invoke(now);
            float levelSize = big ? 2.6f : 2f, nameSize = big ? 2f : 1f;
            var name = rank?.Name ?? "";
            var middle = y + PilotHeight / 2f;
            if (rank.HasValue)
            {
                var badge = Kit.Rect("Rank", root, 0, middle - BadgeHeight / 2f, BadgeHeight, BadgeHeight);
                rank.Value.Draw(RankStar.Build(badge, BadgeHeight / 2f, BadgeHeight / 2f, BadgeHeight * 1.5f, big ? 12 : 9));
            }
            float x = BadgeHeight, high = UiFont.Cap * levelSize + 5 * z + UiFont.Cap * nameSize, top = middle - high / 2f;
            Kit.Text(root, "Level " + now, x, top, Palette.White, levelSize);
            if (rank.HasValue) Kit.Text(root, name, x, top + UiFont.Cap * levelSize + 5 * z, rank.Value.Color, nameSize);
            Facts(Mathf.CeilToInt(BadgeHeight + UiFont.Width("Yellow-white star", nameSize)) + 5 * z, y + (PilotHeight - FactsHeight) / 2);   // the longest class name, so the numbers stand still when the rank changes
        }

        void Facts(int x, int y)
        {
            var all = view.Hud.Facts;
            float cell = (w - x - (Columns - 1) * 4) / (float)Columns, valueSize = big ? 2.2f : 1.4f, labelSize = big ? 2f : 1f;
            for (var i = 0; i < all.Count; i++)
            {
                float cx = x + i % Columns * (cell + 4), cy = y + i / Columns * (FactHeight + 4);
                if (i % Columns == 0) Kit.Rule(root, x, cy - 2, w - x);   // thin lines, no boxes: a box looks like a key
                float gap = (FactHeight - UiFont.Cap * (valueSize + labelSize)) / 3f;
                facts.Add((Kit.Text(root, Read(all[i]), cx + cell / 2f, cy + gap, Palette.White, valueSize, .5f), all[i]));
                Kit.Text(root, all[i].Label, cx + cell / 2f, cy + 2 * gap + UiFont.Cap * valueSize, Palette.Dim, labelSize, .5f);
            }
        }

        string Read(PilotFact fact) => view.Driver.Sim == null ? "" : fact.Read(view.Driver.Sim, view.Player);

        void RefreshFacts() { foreach (var (text, fact) in facts) if (text) text.Text = Read(fact); }
    }
}
