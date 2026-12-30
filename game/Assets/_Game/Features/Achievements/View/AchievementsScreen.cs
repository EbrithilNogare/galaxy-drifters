using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>The Achievements section of the Settings screen (docs/design/08-progress.md → Achievements; the round-4 pick "Kind dials"): six hexagon dials across the top, one per kind (data/achkinds.json), each
    /// showing its kind's progress as light along its edge, the share earned as a percentage, done/all and its name; the one pressed is lit. Under them the chosen kind's achievements are wide rows (<see cref="AchievementRows"/>)
    /// in a list that scrolls when it is longer than the room. The first time it opens it stands on the kind the player counted something for last (else the last one earned, else the first kind); after that on
    /// the last one pressed. Made again when what it shows changes (the scroll place is kept); the rest of the time it only reads the Sim.</summary>
    public sealed class AchievementsScreen : MonoBehaviour, IScreenRefresh
    {
        static string chosen;   // the kind's id, kept for the run: a rebuild (the GUI changed size) stays on the same one

        ViewContext view;
        RectTransform root;
        bool big;
        Achievement[] all;
        AchievementKind[] kinds;
        Counter[] counters;
        string shownKey;
        UiScroll list;

        /// <summary>The id of the kind shown.</summary>
        public string Chosen => chosen;
        /// <summary>The dial of each kind, by the kind's id (the tests press them).</summary>
        public readonly Dictionary<string, Button> Dials = new Dictionary<string, Button>();
        /// <summary>The ids of the achievements listed, top to bottom.</summary>
        public readonly List<string> Shown = new List<string>();
        /// <summary>The list under the dials (the tests ask whether it scrolls and move it).</summary>
        public UiScroll List => list;

        /// <summary>Forgets the kind pressed last, so the next screen opens on its own pick (pictures and tests call it; the game does not: the choice stays for the run).</summary>
        public static void Forget() => chosen = null;

        internal void Init(ViewContext v, bool isBig)
        {
            view = v; big = isBig;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.Honeycomb);
            all = ToArray(v.Data.Get(Achievement.Topic()));
            kinds = ToArray(v.Data.Get(AchievementKind.Topic()));
            counters = ToArray(v.Data.Get(Counter.Topic()));
            Build(false);
        }

        static T[] ToArray<T>(IReadOnlyList<T> items)
        {
            var a = new T[items.Count];
            for (var i = 0; i < a.Length; i++) a[i] = items[i];
            return a;
        }

        public void Refresh()
        {
            if (Key() != shownKey) Build(true);
        }

        Achieved Now => view.Driver.Sim.World.Find<Achieved>() is { } store && store.Has(view.Player) ? store.Get(view.Player) : default;

        int CountOf(Achieved a, Achievement x)
        {
            if (a.Counts == null) return 0;
            for (var i = 0; i < counters.Length; i++) if (counters[i].Id == x.Counter) return a.Counts[i];
            return 0;
        }

        bool Has(Achieved a, int i) => a.Got != null && a.Got[i];

        /// <summary>What the screen shows, in one string: the kind, the number earned and every counter.</summary>
        string Key()
        {
            var a = Now;
            if (a.Counts == null) return "none" + chosen;
            var h = 17;
            foreach (var c in a.Counts) h = h * 31 + c;
            return $"{chosen}/{a.Total}/{h}";
        }

        int RowsOf(string kind)
        {
            var n = 0;
            foreach (var x in all) if (x.Kind == kind) n++;
            return n;
        }

        string FirstKind(Achieved a)
        {
            if (a.Counts != null)
            {
                if (a.Touched >= 0 && a.Touched < counters.Length)
                    foreach (var x in all) if (x.Counter == counters[a.Touched].Id) return x.Kind;
                if (a.Last >= 0 && a.Last < all.Length) return all[a.Last].Kind;
            }
            return kinds[0].Id;
        }

        void Build(bool keepScroll)
        {
            var scrollY = keepScroll && list ? list.Content.anchoredPosition.y : 0f;
            for (var i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);   // Destroy waits for the end of the frame: it must not count in the panel's height
                Scrap.Kill(child);
            }
            Dials.Clear(); Shown.Clear();
            var now = Now;
            if (chosen == null || Array.FindIndex(kinds, k => k.Id == chosen) < 0) chosen = FirstKind(now);
            shownKey = Key();
            int W = (int)root.sizeDelta.x, H = (int)root.sizeDelta.y, tap = view.Hud.TapMin;
            var s = new AchievementRows.Sizes(big);
            int rowH = big ? 34 : 26, gap = big ? 5 : 3, pad = 4;   // a row is not pressed, so it may be lower than a finger
            float step = W / (float)kinds.Length;
            int dh = Mathf.Min(big ? 52 : 50, Mathf.FloorToInt((step - 8) / .866f));
            int nameH = Mathf.CeilToInt(7 * s.Kind), below = 4 + nameH + (big ? 9 : 7);
            const int least = 44;
            if (H - pad - dh - below < rowH * 1.5f + gap) dh = Mathf.Max(least, Mathf.FloorToInt(H - pad - below - rowH * 1.5f - gap));   // a short page gives the list room first, but never makes a dial smaller than a finger
            for (var k = 0; k < kinds.Length; k++) Dial(kinds[k], now, step * (k + .5f), pad, dh, s);

            var top = pad + dh + below;
            var high = (RowsOf(chosen) + 1) * (rowH + gap) - gap;   // the list is as high as the chosen kind's rows (the panel follows), or what is left
            list = UiScroll.Make(root, 0, top, W, Mathf.Clamp(H - top, 0, Mathf.Max(0, high)));
            var at = Array.FindIndex(kinds, k => k.Id == chosen);
            var kind = kinds[at];
            var done = 0;
            for (var i = 0; i < all.Length; i++) if (all[i].Kind == chosen && Has(now, i)) done++;
            AchievementRows.Whole(list.Content, view, kind, done, RowsOf(chosen), now.Full != null && now.Full[at], W, rowH, big);   // what the whole kind gives, first
            var y = rowH + gap;
            for (var i = 0; i < all.Length; i++)
            {
                if (all[i].Kind != chosen) continue;
                AchievementRows.Row(list.Content, view, all[i], Palette.Hex(kind.Color), CountOf(now, all[i]), Has(now, i), y, W, rowH, big);
                Shown.Add(all[i].Id);
                y += rowH + gap;
            }
            list.FitContent();
            var max = Mathf.Max(0f, list.Content.sizeDelta.y - list.Viewport.rect.height);
            list.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(scrollY, 0f, max));
        }

        /// <summary>One dial: a hexagon key standing on a point at x = cx, its kind's progress as light along its edge from the top point, the share earned as a percentage and done/all inside, the kind's name under it.</summary>
        void Dial(AchievementKind kind, Achieved now, float cx, int pad, int dh, AchievementRows.Sizes s)
        {
            var color = Palette.Hex(kind.Color);
            int got = 0, count = 0;
            float share = 0;
            for (var i = 0; i < all.Length; i++)
            {
                if (all[i].Kind != kind.Id) continue;
                count++;
                if (Has(now, i)) got++;
                share += Has(now, i) ? 1f : Mathf.Clamp01(CountOf(now, all[i]) / (float)all[i].Goal);
            }
            share = count == 0 ? 0 : share / count;   // the edge light: progress toward every goal of the kind, partial counts included
            var earned = count == 0 ? 0 : got / (float)count;   // the big number: the share earned, so "0/5" never reads 30 %
            var on = kind.Id == chosen;
            var w = Frames.HexWidth(dh);
            var id = kind.Id;
            var b = Kit.Button(root, Mathf.Round(cx - w / 2f), pad, Mathf.CeilToInt(w), dh, null, () => { chosen = id; Build(false); }, 1, null, 1, Corner.TopLeft, dh);
            b.name = "Dial " + kind.Id;
            b.SetOn(on);
            Dials[kind.Id] = b.Button;
            var t = b.transform;
            if (big)   // the drawing is smaller than a finger: what takes the press is not
            {
                float tap = view.Hud.TapMin, wide = Mathf.Max(tap, w);
                var reach = Kit.Rect("Reach", t, (w - wide) / 2f, -pad, wide, Mathf.Max(tap, dh + pad + 4 + 7 * s.Kind)).gameObject.AddComponent<Image>();
                reach.color = Color.clear;
                reach.transform.SetAsFirstSibling();
            }
            AchievementRows.Img(t, Frames.HexRing(dh, 2f), 0, 0, w, dh, Palette.A(color, .25f));
            var ring = AchievementRows.Img(t, Frames.HexRing(dh, 2f), 0, 0, w, dh, color, Image.Type.Filled);
            ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true; ring.fillAmount = share;
            var pct = Mathf.RoundToInt(earned * 100) + "%";
            float cap = 7 * s.Percent, small = 7 * s.Count, mid = dh / 2f;
            Kit.Text(t, pct, w / 2f, mid - cap / 2f - small / 2f - 2, Palette.Ink, s.Percent, .5f, on ? TextLook.Glow : TextLook.Plain);
            Kit.Text(t, got + "/" + count, w / 2f, mid + cap / 2f - small / 2f + 1, got == count ? Palette.Gold : Palette.Dim, s.Count, .5f);
            var name = Mathf.Min(s.Kind, (w + 24) / Mathf.Max(1f, UiFont.Width(kind.Name, 1)));
            Kit.Text(t, kind.Name, w / 2f, dh + 4, color, name, .5f);
        }
    }
}
