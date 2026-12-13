using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Levels.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Levels.View
{
    /// <summary>Levels' View: puts the level and the XP bar of the HUD (the share of the way to the next level) and shows a small popup for a few seconds when the player reaches a level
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

        public bool Showing => Time.unscaledTime < until && until > 0f;
        public int PopupLevel => level;

        public static LevelsView Start(ViewContext view)
        {
            var self = new GameObject("Levels").AddComponent<LevelsView>();
            self.view = view;
            view.Hud.Stat(HudSlots.Level, (sim, player) => Of(sim, player, x => ((float)x.Level, 0f)));
            view.Hud.Stat(HudSlots.Xp, (sim, player) => Of(sim, player, x => ((float)x.Have, (float)x.Need)));
            self.root = UiRoot.Create("Level up", 60, self.transform);
            self.root.Resized += self.Rebuild;
            return self;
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

        void Rebuild()
        {
            for (var i = root.Art.childCount - 1; i >= 0; i--)
            {
                var child = root.Art.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            if (!Showing) return;
            int z = root.Big ? 2 : 1, w = (root.Big ? 150 : 110) * z, h = 38 * z + 6, x = (root.Width - w) / 2, y = root.Big ? 82 : 64;   // under the menu row
            var card = Kit.Card(root.Art, x, y, w, h, 6, FrameStyle.Tint(Palette.Of(BarKind.Xp), .9f, .25f));
            Kit.Text(card.transform, "Level up", w / 2f, 6 * z, Palette.Hex("#cfb6ff"), z, .5f);
            Kit.Text(card.transform, "Level " + level, w / 2f, 6 * z + 12 * z, Palette.White, z * 2, .5f);
        }
    }
}
