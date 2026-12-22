using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Levels.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Levels.View
{
    /// <summary>The lane of levels in the level window: the rank stars of the badge (data/ranks.json) strung on one line from level 1 down to the last of the year plan, the line lit as far as the player has come. Beside each star its level, what it opens
    /// (<see cref="HudSlots.Unlocks"/>) and the XP earned in all when it begins; a new star class says its name. What is reached is quiet, what is to come stays readable, its star dark. Past the last level the lane goes on
    /// with the few levels round the player's.</summary>
    public sealed class LevelLane
    {
        /// <summary>How many levels before the player's the lane keeps once he is past the last.</summary>
        const int Behind = 10;

        readonly List<int> levels = new List<int>();
        readonly List<float> middles = new List<float>();
        UiRects line;
        float ring, zf;
        int at;

        public UiScroll Scroll { get; private set; }
        /// <summary>The levels shown, top down, and where the middle of each one's star is from the lane's top.</summary>
        public IReadOnlyList<int> Levels => levels;
        public float MiddleOf(int level) => middles[levels.IndexOf(level)];

        public static LevelLane Build(Transform parent, int x, int y, int w, int h, float zf, int level, LevelTuning tuning, Func<int, RankMark?> rankOf, List<Unlock> unlocks)
        {
            var self = new LevelLane { zf = zf, ring = 11f * zf };
            var scroll = self.Scroll = UiScroll.Make(parent, x, y, w, h);
            for (var n = 1; n <= tuning.Last; n++) self.levels.Add(n);
            for (var n = Mathf.Max(tuning.Last + 1, level - Behind); n <= Mathf.Min(level + 1, Save.MaxLevel); n++) self.levels.Add(n);
            self.at = self.levels.IndexOf(level);

            float cx = 20 * zf, size = .85f * zf, cap = UiFont.Cap * size, step = 13 * zf, right = w - 8 * zf;
            float numberX = 38 * zf, wordsX = 62 * zf, xpW = UiFont.Width(UiWords.Spaced(LevelsFeature.TotalAt(self.levels[self.levels.Count - 1], tuning.PerLevel)), size);
            var wordsW = right - xpW - 6 * zf - wordsX;
            var under = Kit.Rect("Yours", scroll.Content, 0, 0, 0, 0);   // the player's row is lit: made last, drawn first
            self.line = Kit.Rect("Line", scroll.Content, 0, 0, w, 0).gameObject.AddComponent<UiRects>();
            self.line.raycastTarget = false;
            var top = 2 * zf;
            string before = null;
            foreach (var n in self.levels)
            {
                bool reached = n <= level, mine = n == level;
                var rank = rankOf?.Invoke(n);
                var lines = Lines(unlocks, n, wordsW - 15 * zf, size);
                var named = rank.HasValue && rank.Value.Letter != before;
                before = rank?.Letter;
                var count = lines.Count + (named ? 1 : 0);
                float high = Mathf.Max(30 * zf, count * step + 10 * zf), mid = top + high / 2f;
                self.middles.Add(mid);
                if (mine)
                {
                    var lit = Kit.Card(under, 2 * zf, top, w - 6 * zf, high, 4, FrameStyle.Tint(Palette.Holo, .8f, .2f));
                    lit.name = "Yours " + n;
                }
                if (rank.HasValue)
                {
                    var badge = 52 * zf;
                    var holder = Kit.Rect("Star " + n, scroll.Content, cx - badge / 2f, mid - badge / 2f, badge, badge);
                    RankStar.Build(holder, badge / 2f, badge / 2f, badge, 7f * zf).Set(rank.Value.Color, rank.Value.Size, rank.Value.Step, rank.Value.Steps);
                    if (!reached) holder.gameObject.AddComponent<CanvasGroup>().alpha = .4f;
                }
                Kit.Text(scroll.Content, n.ToString(System.Globalization.CultureInfo.InvariantCulture), numberX, mid - UiFont.Cap * zf * .6f, mine ? Palette.White : reached ? Palette.Label : Palette.Menu, 1.2f * zf);
                Kit.Text(scroll.Content, UiWords.Spaced(LevelsFeature.TotalAt(n, tuning.PerLevel)), right, mid - cap / 2f, mine ? Palette.White : Palette.Dim, size, 1);
                var ty = mid - (count * step) / 2f + (step - cap) / 2f;
                if (named) { Kit.Text(scroll.Content, rank.Value.Name, wordsX, ty, reached ? rank.Value.Color : Palette.A(rank.Value.Color, .7f), size); ty += step; }
                foreach (var (icon, words) in lines)
                {
                    if (icon != null) Kit.Icon(scroll.Content, icon, wordsX + 5 * zf, ty + cap / 2f, 11 * zf / Icons.Size).color = reached ? Palette.Dim : Palette.Holo;
                    Kit.Text(scroll.Content, words, wordsX + 15 * zf, ty, mine ? Palette.White : reached ? Palette.Dim : Palette.Text, size);
                    ty += step;
                }
                top += high;
            }
            var all = Mathf.CeilToInt(top + 2 * zf);
            scroll.SetContentHeight(all);
            self.line.rectTransform.sizeDelta = new Vector2(w, all);
            var start = Mathf.Clamp(self.middles[self.at] - h * .4f, 0, Mathf.Max(0, all - h));   // opened at the player's level, more of what comes than of what was
            scroll.Content.anchoredPosition = new Vector2(0, Mathf.Round(start));
            return self;
        }

        /// <summary>What a level opens as lines: things of one kind share a line while they fit it; the icon stands on the first line of its kind.</summary>
        static List<(string icon, string words)> Lines(List<Unlock> unlocks, int level, float width, float size)
        {
            var lines = new List<(string icon, string words)>();
            string last = null;
            foreach (var u in unlocks)
            {
                if (u.Level != level) continue;
                if (u.Icon == last)
                {
                    var joined = lines[lines.Count - 1].words + ", " + u.Name;
                    if (UiFont.Width(joined, size) <= width) { lines[lines.Count - 1] = (lines[lines.Count - 1].icon, joined); continue; }
                }
                var first = u.Icon != last;
                foreach (var part in UiWords.Wrap(u.Name, width, size)) { lines.Add((first ? u.Icon : null, part)); first = false; }
                last = u.Icon;
            }
            return lines;
        }

        /// <summary>Lights the line down to the player's star and on toward the next one by the <paramref name="share"/> of the way.</summary>
        public void Light(float share)
        {
            line.Clear();
            int x = Mathf.RoundToInt(20 * zf) - 1, w = Mathf.Max(2, Mathf.RoundToInt(2 * zf));
            for (var i = 0; i + 1 < levels.Count; i++)
            {
                if (levels[i + 1] != levels[i] + 1) continue;   // levels left out between these two: a gap in the line
                int from = Mathf.RoundToInt(middles[i] + ring), to = Mathf.RoundToInt(middles[i + 1] - ring);
                var lit = i < at ? to - from : i == at ? Mathf.RoundToInt((to - from) * Mathf.Clamp01(share)) : 0;
                line.Add(x, from, w, lit, Palette.Holo);
                line.Add(x, from + lit, w, to - from - lit, Palette.A(Palette.Holo, .22f));
            }
        }
    }
}
