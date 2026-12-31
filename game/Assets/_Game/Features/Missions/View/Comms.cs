using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>Earth Control's line (task teach-chain; decisions 2026-12-16 "The first hour is taught like an MMO"): when a step of the main mission's chain opens, a small glass card under the HUD's status block
    /// says its words for a few seconds, with a Skip key that sends <c>missions.skip</c>. It is no modal and never pauses the game: it takes presses only on its own card. It has a canvas of its own under the HUD's
    /// (screens cover it) and reads <see cref="Orders"/> afresh every frame; the card is made again only when the step, the time or the screen size change. A game that starts mid-chain says the open step once.
    /// It also says the words of a side mission when it opens (once no screen covers the flight), with a key that shows it on the Missions screen; one that was open when the game started is not said again.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class Comms : MonoBehaviour
    {
        /// <summary>How long a line stays, in seconds.</summary>
        public const float Seconds = 9f;
        const string From = "Earth Control";

        ViewContext view;
        UiRoot root;
        System.Collections.Generic.IReadOnlyList<MainMission> missions;   // read once: Refresh looks every frame
        MissionStep opened;   // the step last seen (null: none is open)
        float placedAt = -1;   // where the HUD's lines ended when the card was made
        string say;
        float until;
        readonly HashSet<string> known = new HashSet<string>();   // the side missions that were open at the last look
        readonly Queue<MainMission> fresh = new Queue<MainMission>();   // opened, not said yet
        MainMission side;   // the side mission the card speaks of (null: a step of the chain)
        int seen = -1;   // the orders' version at the last look

        public bool Showing => say != null && Time.unscaledTime < until;
        public string Line => Showing ? say : null;

        public static Comms Start(ViewContext view)
        {
            var self = new GameObject("Earth Control").AddComponent<Comms>();
            self.view = view;
            self.missions = view.Data.Get(MainMission.Topic());
            self.root = UiRoot.Create("Earth Control", 9, self.transform);
            self.root.Resized += self.Rebuild;
            return self;
        }

        void Update() => Refresh();

        /// <summary>Looks at the orders now: says a step that just opened, hides a line whose time is over (the editor's pictures call it, they run no Update).</summary>
        public void Refresh()
        {
            var store = view.Driver.Sim?.World.Find<Orders>();
            if (store == null || !store.Has(view.Player)) return;
            var o = store.Get(view.Player);
            var step = MissionsFeature.OpenStep(missions, o);
            if (step != opened)
            {
                opened = step;
                if (step == null) Hide();
                else Say(step.Say);
            }
            else if (say != null && Time.unscaledTime >= until) Hide();
            else if (say != null && placedAt != view.Hud.LinesBottom) Rebuild();   // the HUD was made again (another size): follow its lines
            Sides(o);
        }

        /// <summary>Notes the side missions that opened since the last look and says the next of them when nothing else is said and no screen covers the flight.</summary>
        void Sides(in Orders o)
        {
            if (o.Version != seen)
            {
                var first = seen < 0;
                seen = o.Version;
                for (int i = 0; i < missions.Count; i++)
                    if (missions[i].Side && MissionsFeature.IsOpen(missions, o, i) && known.Add(missions[i].Id) && !first) fresh.Enqueue(missions[i]);
            }
            if (fresh.Count == 0 || say != null || opened != null || view.ScreenNow?.Invoke() != null) return;
            var next = fresh.Dequeue();
            if (MissionsFeature.Story(missions, o, MissionsFeature.SideKey(next.Id)) == null) return;   // done in the meantime
            Say(next.Ask);
            side = next;
            Rebuild();
        }

        /// <summary>Opens the Missions screen on the side mission the card speaks of.</summary>
        void Show()
        {
            var key = MissionsFeature.SideKey(side.Id);
            Hide();
            view.OpenScreen?.Invoke(MissionsView.Screen);
            if (FindAnyObjectByType<MissionsScreen>() is { } screen && screen) screen.Show(MissionsScreen.TabActive, key);
        }

        /// <summary>Shows a line now (a step opening calls it; pictures and tests too).</summary>
        public void Say(string words)
        {
            side = null;
            say = words;
            until = Time.unscaledTime + Seconds;
            Rebuild();
        }

        void Hide()
        {
            if (say == null) return;
            say = null;
            Rebuild();
        }

        /// <summary>Draws the canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        void Rebuild()
        {
            for (var i = root.Art.childCount - 1; i >= 0; i--)
            {
                var child = root.Art.GetChild(i).gameObject;
                Scrap.Kill(child);
            }
            view.Speaking = say != null;
            if (say == null) return;
            bool big = root.Big;
            int z = big ? 2 : 1, pad = 7 * z, w = big ? 420 : 190;
            int head = big ? view.Hud.TapMin : 16;   // the Skip key is as high as a finger needs on a phone
            var words = UiWords.WrapChars(say, (w - 2 * pad) / (UiFont.Advance * z));
            int h = head + words.Count * 12 * z + pad;
            placedAt = view.Hud.LinesBottom;
            int x = Mathf.RoundToInt(view.Hud.StatusLeft), y = Mathf.CeilToInt(placedAt) + 8;   // under the HUD's small lines
            var card = Kit.Card(root.Art, x, y, w, h, 5, FrameStyle.Glass);
            Kit.Rule(card.transform, 10, 0, w - 20, .9f);
            Kit.Text(card.transform, side == null ? From : side.Name, pad, (head - UiFont.Cap * z) / 2f, Palette.Label, z);
            var key = side == null ? "Skip" : "Show";
            int kw = Kit.KeyWidth(key, z), kh = big ? head - 8 : 12;
            Kit.Button(card.transform, w - pad - kw, (head - kh) / 2, kw, kh, key, side == null ? Skip : Show, z).name = key;
            for (int i = 0; i < words.Count; i++) Kit.Text(card.transform, words[i], pad, head + i * 12 * z, Palette.White, z);
        }

        void Skip()
        {
            view.Driver.Sim?.Send(new Command(MissionsFeature.Skip, view.Player));
            Hide();
        }
    }
}
