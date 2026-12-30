using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Achievements.View
{
    /// <summary>Achievements' View (docs/design/09-world.md → Achievements): makes the Achievements screen (<see cref="AchievementsScreen"/>), gives the Account screen a key to it (<see cref="HudSlots.Door"/>) and shows a small popup for a few
    /// seconds when one is earned. It reads <see cref="Achieved"/> afresh every frame, so a Sim swapped in by a scenario is followed too, and it shows no popup for what the game starts or loads with. The popup has its
    /// own canvas above the HUD and takes no press; it stands at the bottom right, over the web page's fullscreen key and the panels at the bottom (<see cref="HudSlots.Bottom"/>), so it never covers a fight in the middle of the screen.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class AchievementsView : MonoBehaviour
    {
        public const string Screen = "Achievements";
        const float Seconds = 3.5f;

        ViewContext view;
        Achievement[] list;
        AchievementKind[] kinds;
        UiRoot root;
        int shown;
        float until;
        int popup = -1;
        bool[] full;    // the same for a whole kind
        bool[] known;   // what was earned when last looked at: every new one gets its popup, also two in one tick
        readonly System.Collections.Generic.Queue<int> waiting = new System.Collections.Generic.Queue<int>();

        /// <summary>The places in data/achievements.json of those earned since the screen was open last: it hangs their tags up, then clears the list.</summary>
        public System.Collections.Generic.List<int> Fresh { get; } = new System.Collections.Generic.List<int>();

        public bool Showing => Time.unscaledTime < until && until > 0f;
        /// <summary>The place in data/achievements.json of the achievement the popup names (from the end of the list on: a whole kind, by its place in data/achkinds.json), or -1.</summary>
        public int PopupIndex => popup;
        /// <summary>The popup's canvas (the tests read where the card is).</summary>
        public UiRoot Root => root;

        public static AchievementsView Start(ViewContext view)
        {
            var self = new GameObject("Achievements").AddComponent<AchievementsView>();
            self.view = view;
            self.list = new Achievement[view.Data.Get(Achievement.Topic()).Count];
            for (var i = 0; i < self.list.Length; i++) self.list[i] = view.Data.Get(Achievement.Topic())[i];
            self.kinds = new AchievementKind[view.Data.Get(AchievementKind.Topic()).Count];
            for (var i = 0; i < self.kinds.Length; i++) self.kinds[i] = view.Data.Get(AchievementKind.Topic())[i];
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<AchievementsScreen>().Init(self, view, big));
            view.Hud.Door = new PilotDoor(Screen, Screen, Screen, (sim, player) => (sim.World.Find<Achieved>() is { } a && a.Has(player) ? a.Get(player).Total : 0) + " / " + self.list.Length);
            PilotRecord.Register(view);
            view.Hud.DeedAsks = id => { foreach (var a in self.list) if (a.Id == id) return a.Text; foreach (var k in self.kinds) if (AchievementsFeature.All(k.Id) == id) return "Earn every " + k.Name + " achievement"; return null; };
            self.root = UiRoot.Create("Achievement popup", 61, self.transform);
            self.root.Resized += self.Rebuild;
            return self;
        }

        void Update()
        {
            var store = view.Driver.Sim?.World.Find<Achieved>();
            if (store == null || !store.Has(view.Player)) return;
            var a = store.Get(view.Player);
            if (known == null || a.Total < shown) { known = (bool[])a.Got.Clone(); full = (bool[])a.Full.Clone(); waiting.Clear(); Fresh.Clear(); }   // the first look, or another game: no popup for what you already had
            else if (a.Total > shown)
                for (var i = 0; i < a.Got.Length; i++)
                    if (a.Got[i] && !known[i]) { known[i] = true; waiting.Enqueue(i); Fresh.Add(i); }
            for (var k = 0; k < full.Length; k++) if (a.Full[k] && !full[k]) { full[k] = true; waiting.Enqueue(list.Length + k); }
            shown = a.Total;
            if (until > 0f && Time.unscaledTime >= until) { until = 0f; Rebuild(); }
            if (!Showing && waiting.Count > 0 && !view.Speaking) Popup(waiting.Dequeue());   // one after the other, and never over Earth Control's message (its Skip key)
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
            if (index < 0 || index >= list.Length + kinds.Length) return;
            popup = index;
            until = Time.unscaledTime + Seconds;
            Rebuild();
        }

        void Rebuild()
        {
            for (var i = root.Art.childCount - 1; i >= 0; i--)
            {
                var child = root.Art.GetChild(i).gameObject;
                Scrap.Kill(child);
            }
            if (!Showing) return;
            var whole = popup >= list.Length ? kinds[popup - list.Length] : null;
            var named = whole != null ? "All of " + whole.Name : list[popup].Name;
            var gives = view.Hud.DeedGives?.Invoke(whole != null ? AchievementsFeature.All(whole.Id) : list[popup].Id);
            var big = root.Big;
            float label = big ? 1.6f : 1f, name = big ? 2.4f : 2f;   // a phone's words as large as the HUD's (docs/design-system.md)
            int pad = big ? 10 : 6, nameY = pad + (big ? 20 : 12), h = nameY + Mathf.CeilToInt(UiFont.Cap * name) + pad + 4;
            int w = Mathf.Max(big ? 240 : 150, Mathf.Max(UiFont.WidthUnits(named, name), UiFont.WidthUnits("Achievement: " + gives, label)) + 4 * pad), margin = big ? 16 : 10, key = big ? 84 : 44;   // key: the corner the web page's fullscreen key takes
            var up = Mathf.Max(key, Mathf.CeilToInt(Mathf.Max(view.Hud.BottomUnder(Screen), view.Hud.CornerTop)) + margin);   // no panel of its own there: the sum of all of them
            var card = Kit.Card(root.Art, root.Width - w - margin, root.Height - h - up, w, h, 5, FrameStyle.Tint(Palette.Gold, .9f, .2f));
            Kit.Text(card.transform, gives == null ? "Achievement" : "Achievement: " + gives, w / 2f, pad, Palette.Gold, label, .5f);
            Kit.Text(card.transform, named, w / 2f, nameY, Palette.White, name, .5f);
        }
    }
}
