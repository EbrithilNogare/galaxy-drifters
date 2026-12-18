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
    /// (screens cover it) and reads <see cref="Orders"/> afresh every frame; the card is made again only when the step, the time or the screen size change. A game that starts mid-chain says the open step once.</summary>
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
        }

        /// <summary>Shows a line now (a step opening calls it; pictures and tests too).</summary>
        public void Say(string words)
        {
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
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            if (say == null) return;
            bool big = root.Big;
            int z = big ? 2 : 1, pad = 7 * z, w = big ? 420 : 190;
            int head = big ? view.Hud.TapMin : 16;   // the Skip key is as high as a finger needs on a phone
            var words = Wrap(say, (w - 2 * pad) / (UiFont.Advance * z));
            int h = head + words.Count * 12 * z + pad;
            placedAt = view.Hud.LinesBottom;
            int x = 8, y = Mathf.CeilToInt(placedAt) + 8;   // under the HUD's small lines
            var card = Kit.Card(root.Art, x, y, w, h, 6, FrameStyle.Glass);
            Kit.Rule(card.transform, 10, 0, w - 20, .9f);
            Kit.Text(card.transform, From, pad, (head - UiFont.Cap * z) / 2f, Palette.Label, z);
            int kw = Kit.KeyWidth("Skip", z), kh = big ? head - 8 : 12;
            Kit.Button(card.transform, w - pad - kw, (head - kh) / 2, kw, kh, "Skip", Skip, z).name = "Skip";
            for (int i = 0; i < words.Count; i++) Kit.Text(card.transform, words[i], pad, head + i * 12 * z, Palette.White, z);
        }

        void Skip()
        {
            view.Driver.Sim?.Send(new Command(MissionsFeature.Skip, view.Player));
            Hide();
        }

        /// <summary>Words broken into lines of at most <paramref name="max"/> letters.</summary>
        static List<string> Wrap(string text, int max)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > max) { lines.Add(line); line = ""; }
                line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
