using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Levels.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Levels.View
{
    /// <summary>Levels' View: puts the level, the XP (the share of the way to the next level, the light along the level's hexagon) and the rank of a level (data/ranks.json: the star class and the step inside it) on the HUD, and shows a small popup for a few seconds when the player reaches a level
    /// (docs/design/07-ui-controls.md → GUI). It reads <see cref="Experience"/> afresh every frame, so a Sim swapped in by a scenario is followed too, and it shows no popup for the level the
    /// game starts at or loads at. The popup has its own canvas above the HUD and takes no press.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class LevelsView : MonoBehaviour
    {
        const float Seconds = 3f;

        ViewContext view;
        UiRoot root;
        int shown;
        float until;
        int level;
        System.Collections.Generic.IReadOnlyList<StarRank> ranks;

        public bool Showing => Time.unscaledTime < until && until > 0f;
        public int PopupLevel => level;

        public static LevelsView Start(ViewContext view)
        {
            var self = new GameObject("Levels").AddComponent<LevelsView>();
            self.view = view;
            view.Hud.Stat(HudSlots.Level, (sim, player) => Of(sim, player, x => ((float)x.Level, 0f)));
            view.Hud.Stat(HudSlots.Xp, (sim, player) => Of(sim, player, x => ((float)x.Have, (float)x.Need)));
            self.ranks = view.Data.Get(StarRank.Topic());
            view.Hud.Rank = self.Rank;
            LevelWindow.Start(view, self.transform);
            self.root = UiRoot.Create("Level up", 60, self.transform);
            self.root.Resized += self.Rebuild;
            return self;
        }

        /// <summary>The rank of a level as the badge draws it, or null when data/ranks.json has none.</summary>
        public RankMark? Rank(int level)
        {
            var at = StarRank.Of(ranks, level);
            if (at == null) return null;
            var (r, step) = at.Value;
            return new RankMark(r.Letter, r.Name, Palette.Hex(r.Color), r.Size, step, r.Levels, r.Shape);
        }

        static (float, float)? Of(Simulation sim, int player, System.Func<Experience, (float, float)> read)
        {
            var store = sim.World.Find<Experience>();
            return store != null && store.Has(player) ? read(store.Get(player)) : ((float, float)?)null;
        }

        void Update()
        {
            var sim = view.Driver.Sim;
            var store = sim?.World.Find<Experience>();
            if (store == null || !store.Has(view.Player)) return;
            var now = store.Get(view.Player).Level;
            if (shown == 0 || now < shown) shown = now;   // the first look, or another game: no popup for a level you already had
            else if (now > shown) { shown = now; Popup(now); }
            if (until > 0f && Time.unscaledTime >= until) { until = 0f; Rebuild(); }
        }

        /// <summary>Draws the popup canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        /// <summary>Shows the popup for a level now (the Sim's level-up calls it; pictures and tests too).</summary>
        public void Popup(int newLevel)
        {
            level = newLevel;
            until = Time.unscaledTime + Seconds;
            Rebuild();
        }

        /// <summary>A desktop's warning lines (Core.View's TopLine) end above this.</summary>
        const int UnderLines = 124;

        void Rebuild()
        {
            for (var i = root.Art.childCount - 1; i >= 0; i--)
            {
                var child = root.Art.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            if (!Showing) return;
            var rank = Rank(level);
            var before = Rank(level - 1);
            var newClass = rank.HasValue && before.HasValue && rank.Value.Letter != before.Value.Letter;   // a new star class: the rank is the news
            int z = root.Big ? 2 : 1, w = (root.Big ? 150 : 120) * z, h = (rank.HasValue ? 50 : 38) * z + 6, x = (root.Width - w) / 2, y = UnderLines;   // under the menu row and the warning lines
            if (root.Big) { x = Mathf.RoundToInt((view.Hud.StatusRight + MenuRow.Slot(0, 6, root.Width, true).x - w) / 2f); y = MenuRow.Margin; }   // a phone's lines are under the HUD: the box stands in the gap between the status panel and the keys
            var card = Kit.Card(root.Art, x, y, w, h, 5, FrameStyle.Tint(Palette.Holo, .9f, .2f));
            Kit.Text(card.transform, newClass ? "New rank" : "Level up", w / 2f, 6 * z, Palette.Label, z, .5f);
            Kit.Text(card.transform, "Level " + level, w / 2f, 6 * z + 12 * z, Palette.White, z * 2, .5f);
            if (rank.HasValue) Kit.Text(card.transform, "Class " + rank.Value.Letter + " · " + rank.Value.Name, w / 2f, 6 * z + 32 * z, rank.Value.Color, z, .5f);
        }
    }
}
