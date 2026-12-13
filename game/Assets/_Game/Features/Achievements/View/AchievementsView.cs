using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Achievements.View
{
    /// <summary>Achievements' View (docs/design/09-world.md → Achievements): puts the Achievements screen into the Settings screen (a section; <see cref="HudSlots.Section"/>) and shows a small popup for a few
    /// seconds when one is earned. It reads <see cref="Achieved"/> afresh every frame, so a Sim swapped in by a scenario is followed too, and it shows no popup for what the game starts or loads with. The popup has its
    /// own canvas above the HUD and takes no press.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class AchievementsView : MonoBehaviour
    {
        public const string Screen = "Achievements";
        const float Seconds = 3.5f;

        ViewContext view;
        Achievement[] list;
        UiRoot root;
        int shown;
        float until;
        int popup = -1;
        bool[] known;   // what was earned when last looked at: every new one gets its popup, also two in one tick
        readonly System.Collections.Generic.Queue<int> waiting = new System.Collections.Generic.Queue<int>();

        public bool Showing => Time.unscaledTime < until && until > 0f;
        /// <summary>The place in data/achievements.json of the achievement the popup names, or -1.</summary>
        public int PopupIndex => popup;

        public static AchievementsView Start(ViewContext view)
        {
            var self = new GameObject("Achievements").AddComponent<AchievementsView>();
            self.view = view;
            self.list = new Achievement[view.Data.Get(Achievement.Topic()).Count];
            for (var i = 0; i < self.list.Length; i++) self.list[i] = view.Data.Get(Achievement.Topic())[i];
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<AchievementsScreen>().Init(view, big));
            view.Hud.Section(Screen, Screen);
            self.root = UiRoot.Create("Achievement popup", 61, self.transform);
            self.root.Resized += self.Rebuild;
            return self;
        }

        void Update()
        {
            var store = view.Driver.Sim?.World.Find<Achieved>();
            if (store == null || !store.Has(view.Player)) return;
            var a = store.Get(view.Player);
            if (known == null || a.Total < shown) { known = (bool[])a.Got.Clone(); waiting.Clear(); }   // the first look, or another game: no popup for what you already had
            else if (a.Total > shown)
                for (var i = 0; i < a.Got.Length; i++)
                    if (a.Got[i] && !known[i]) { known[i] = true; waiting.Enqueue(i); }
            shown = a.Total;
            if (until > 0f && Time.unscaledTime >= until) { until = 0f; Rebuild(); }
            if (!Showing && waiting.Count > 0) Popup(waiting.Dequeue());   // one after the other
        }

        /// <summary>Draws the popup canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        /// <summary>Shows the popup for the achievement at this place of the data now (the Sim's unlock calls it; pictures and tests too).</summary>
        public void Popup(int index)
        {
            if (index < 0 || index >= list.Length) return;
            popup = index;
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
            var a = list[popup];
            int z = root.Big ? 2 : 1, h = 38 * z + 6, nameSize = z * 2, w = Mathf.Max((root.Big ? 190 : 150) * z, UiFont.WidthUnits((a.Name), nameSize) + 24 * z), x = (root.Width - w) / 2, y = root.Big ? 174 : 116;   // under the level-up card (Levels: y 82 or 64, 38 × z + 6 high), so the two never cover each other
            var card = Kit.Card(root.Art, x, y, w, h, 6, FrameStyle.Tint(Palette.Gold, .9f, .2f));
            Kit.Text(card.transform, "Achievement", w / 2f, 6 * z, Palette.Gold, z, .5f);
            Kit.Text(card.transform, a.Name, w / 2f, 6 * z + 12 * z, Palette.White, nameSize, .5f);
        }
    }
}
