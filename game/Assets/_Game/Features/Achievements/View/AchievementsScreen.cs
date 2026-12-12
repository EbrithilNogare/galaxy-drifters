using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Achievements.View
{
    /// <summary>The Achievements section of the Settings screen (docs/design/09-world.md; the honeycomb of decisions 2026-12-06 and 2026-12-07, a port of design/gdd.html awards): one big hexagon of cells cut into six touching
    /// triangles, one per kind, each facing its own edge, each cell the picture of one achievement, filled from the middle outward; the middle is the total. Gold is earned, an orange edge marks the three
    /// closest to done, and the one pressed shows large on the right: its name, its line, its kind and how much is left. The pictures are pictograms of the kit (a gem in the mineral's colour, the ship and the
    /// wrench) until the sprites of the design doc come over. Made again when what it shows changes; the rest of the time it only reads the Sim.</summary>
    public sealed class AchievementsScreen : MonoBehaviour, IScreenRefresh
    {
        const float Cell = 30f;   // the design's cell size: a frame 58 × 52, a hexagon behind it 68 × 62

        static string chosen;   // kept for the run: a rebuild (the GUI changed size) stays on the same one

        ViewContext view;
        RectTransform root;
        bool big;
        Achievement[] all;
        AchievementKind[] kinds;
        Counter[] counters;
        string shownKey;

        /// <summary>The id of the achievement shown large.</summary>
        public string Chosen => chosen;
        /// <summary>The cell buttons made, one per achievement (the tests press them).</summary>
        public readonly Dictionary<string, UnityEngine.UI.Button> Cells = new Dictionary<string, UnityEngine.UI.Button>();

        internal void Init(ViewContext v, bool isBig)
        {
            view = v; big = isBig;
            root = (RectTransform)transform;
            all = ToArray(v.Data.Get(Achievement.Topic()));
            kinds = ToArray(v.Data.Get(AchievementKind.Topic()));
            counters = ToArray(v.Data.Get(Counter.Topic()));
            Build();
        }

        static T[] ToArray<T>(IReadOnlyList<T> items)
        {
            var a = new T[items.Count];
            for (var i = 0; i < a.Length; i++) a[i] = items[i];
            return a;
        }

        public void Refresh()
        {
            var key = Key();
            if (key != shownKey) Build();
        }

        Achieved Now => view.Driver.Sim.World.Find<Achieved>() is { } store && store.Has(view.Player) ? store.Get(view.Player) : default;

        int CountOf(Achieved a, Achievement x)
        {
            if (a.Counts == null) return 0;
            for (var i = 0; i < counters.Length; i++) if (counters[i].Id == x.Counter) return a.Counts[i];
            return 0;
        }

        string Key()
        {
            var a = Now;
            if (a.Counts == null) return "none" + chosen;
            var x = Find(chosen);
            return $"{a.Total}/{chosen}/{(x == null ? 0 : CountOf(a, x))}";
        }

        Achievement Find(string id) { foreach (var x in all) if (x.Id == id) return x; return null; }

        bool Has(Achieved a, int i) => a.Got != null && a.Got[i];

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            Cells.Clear();
            var now = Now;
            shownKey = Key();
            int z = big ? 2 : 1, W = (int)root.sizeDelta.x, H = (int)root.sizeDelta.y;
            int detailW = Mathf.Min(Mathf.RoundToInt(W * 0.34f), (big ? 300 : 250)), leftW = W - detailW - 8 * z;
            // near: the three not earned that are the closest to their goal
            var near = new List<int>();
            for (var i = 0; i < all.Length; i++) if (!Has(now, i)) near.Add(i);
            near.Sort((u, v) => Share(now, all[v]).CompareTo(Share(now, all[u])));
            if (near.Count > 3) near.RemoveRange(3, near.Count - 3);
            if (chosen == null || Find(chosen) == null) chosen = near.Count > 0 ? all[near[0]].Id : all[0].Id;

            var most = 1;
            foreach (var k in kinds) { var n = 0; foreach (var x in all) if (x.Kind == k.Id) n++; most = Mathf.Max(most, n); }
            var sides = Honeycomb.Sides(most);
            var s = FitSize(sides, leftW, H, z);
            float cx = leftW / 2f, cy = H / 2f;
            Vector2 At(HoneyCell c) => new Vector2(Mathf.Round(cx + s * 1.5f * c.Q), Mathf.Round(cy + s * Mathf.Sqrt(3f) * (c.R + c.Q / 2f)));
            float k1 = s / Cell;
            int fw = Mathf.RoundToInt(58 * k1), fh = Mathf.RoundToInt(52 * k1), bw = Mathf.RoundToInt(68 * k1), bh = Mathf.RoundToInt(62 * k1);
            var gotTotal = 0;
            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                var color = Palette.Hex(kind.Color);
                var tint = new Color32(color.r, color.g, color.b, 128);
                var list = new List<int>();
                for (var j = 0; j < all.Length; j++) if (all[j].Kind == kind.Id) list.Add(j);
                var got = 0;
                foreach (var j in list) if (Has(now, j)) got++;
                gotTotal += got;
                var cells = sides[i];
                for (var j = 0; j < cells.Count; j++)
                {
                    var p = At(cells[j]);
                    var back = Kit.Hex(root, (int)p.x - bw / 2, (int)p.y - bh / 2, bw, bh, tint);   // the kind's colour shows round every cell, also the empty ones
                    back.raycastTarget = false;
                    if (j >= list.Count) { Kit.Plate(root, (int)p.x - fw / 2, (int)p.y - fh / 2, fw, fh, new FrameStyle("#1f2738", "#161c2a", Tinted(kind.Color))); continue; }
                    Cell_(list[j], now, p, fw, fh, near.Contains(list[j]), Color(kind));
                }
                // the kind's name sits outside its edge
                var b = Honeycomb.Aim(i) * Mathf.Deg2Rad;
                var d = 1.5f * Honeycomb.Rings(most) * s;
                var side = Mathf.Abs(Mathf.Sin(b)) > 0.1f;
                var lx = cx + Mathf.Cos(b) * d + Mathf.Sign(Mathf.Cos(b)) * (s * (side ? 3.5f : 1.3f) + kind.Name.Length * 7 * z / 2f);
                var ly = cy + Mathf.Sin(b) * d * (side ? 0.85f : 0f);
                Kit.Text(root, kind.Name, lx, ly - 8 * z, color, z, .5f);
                Kit.Text(root, got + "/" + list.Count, lx, ly + (big ? 10 : 4), got == list.Count ? Palette.Coins : Palette.Dim, z, .5f);
            }
            var mid = Kit.Plate(root, (int)cx - fw / 2, (int)cy - fh / 2, fw, fh, new FrameStyle("#c58cff", "#5a3290", "#1a1030"));
            var total = gotTotal + "/" + all.Length;
            var ts = PixelFont.Width(total, z) <= fw - 6 ? z : 1;
            Kit.Text(mid.transform, total, fw / 2f, (fh - 7 * ts) / 2f, Palette.White, ts, .5f);
            Detail(now, W - detailW, 0, detailW, H, z);
        }

        static Color32 Color(AchievementKind k) => Palette.Hex(k.Color);

        /// <summary>The kind's colour a fifth strong over the dark of an empty cell.</summary>
        static string Tinted(string html)
        {
            var c = Palette.Hex(html);
            int[] dark = { 8, 11, 20 }, mine = { c.r, c.g, c.b };
            var s = "#";
            for (var i = 0; i < 3; i++) s += Mathf.RoundToInt(mine[i] * .22f + dark[i] * .78f).ToString("x2");
            return s;
        }

        float Share(Achieved a, Achievement x) => Mathf.Clamp01(CountOf(a, x) / (float)x.Goal);

        /// <summary>The largest cell size (up to the design's 30) at which the cells and the names fit the room, in whole units.</summary>
        float FitSize(List<HoneyCell>[] sides, int w, int h, int z)
        {
            for (var s = 30; s > 8; s--)
            {
                float minX = 0, maxX = 0, minY = 0, maxY = 0;
                void Take(float x, float y, float rx, float ry) { minX = Mathf.Min(minX, x - rx); maxX = Mathf.Max(maxX, x + rx); minY = Mathf.Min(minY, y - ry); maxY = Mathf.Max(maxY, y + ry); }
                foreach (var side in sides)
                    foreach (var c in side) Take(s * 1.5f * c.Q, s * Mathf.Sqrt(3f) * (c.R + c.Q / 2f), 34f * s / Cell, 31f * s / Cell);
                var rings = Honeycomb.Rings(MostOfAKind());
                for (var i = 0; i < kinds.Length; i++)
                {
                    var b = Honeycomb.Aim(i) * Mathf.Deg2Rad;
                    var d = 1.5f * rings * s;
                    var side = Mathf.Abs(Mathf.Sin(b)) > 0.1f;
                    var half = kinds[i].Name.Length * 7 * z / 2f + 3;
                    Take(Mathf.Cos(b) * d + Mathf.Sign(Mathf.Cos(b)) * (s * (side ? 3.5f : 1.3f) + half - half), Mathf.Sin(b) * d * (side ? 0.85f : 0f), half + 2, 14 * z);
                    maxX = Mathf.Max(maxX, Mathf.Cos(b) * d + Mathf.Sign(Mathf.Cos(b)) * (s * (side ? 3.5f : 1.3f) + half * 2));
                    minX = Mathf.Min(minX, Mathf.Cos(b) * d + Mathf.Sign(Mathf.Cos(b)) * (s * (side ? 3.5f : 1.3f) + half * 2));
                }
                if (maxX - minX <= w - 8 && maxY - minY <= h - 4) return s;
            }
            return 8;
        }

        int MostOfAKind()
        {
            var most = 1;
            foreach (var k in kinds) { var n = 0; foreach (var x in all) if (x.Kind == k.Id) n++; most = Mathf.Max(most, n); }
            return most;
        }

        void Cell_(int index, Achieved now, Vector2 p, int fw, int fh, bool nearOne, Color32 kindColor)
        {
            var a = all[index];
            var earned = Has(now, index);
            var on = a.Id == chosen;
            var style = on ? new FrameStyle("#ffe09a", "#b5641a", "#2a1a10")
                : nearOne ? new FrameStyle("#ff9f3a", "#8a4a14", "#171018")
                : earned ? new FrameStyle("#ffc23d", "#8a5a14", "#2a2010")
                : new FrameStyle("#465066", "#2a3142", "#10162a");
            var frame = Kit.Plate(root, (int)p.x - fw / 2, (int)p.y - fh / 2, fw, fh, style);
            var button = frame.gameObject.AddComponent<UnityEngine.UI.Button>();
            frame.raycastTarget = true;
            button.targetGraphic = frame;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var id = a.Id;
            button.onClick.AddListener(() => { chosen = id; Build(); });
            Cells[a.Id] = button;
            Picture(frame.transform, a, fw / 2f, fh / 2f, 1, earned ? 1f : 0.45f);
        }

        /// <summary>The achievement's picture centred at (cx, cy): a gem in the mineral's colour, the ship, or the wrench, <paramref name="k"/> times the cell's size.</summary>
        void Picture(Transform parent, Achievement a, float cx, float cy, int k, float alpha)
        {
            if (a.PicKind == "resource")
            {
                var res = Resource.Find(view.Data, a.Pic);
                var color = res == null ? Palette.Dim : Palette.Hex(res.Color);
                int w = 20 * k, h = 18 * k;
                var dark = Kit.Hex(parent, Pixel.Round(cx) - w / 2, Pixel.Round(cy) - h / 2, w, h, Palette.Outline);
                var gem = Kit.Hex(dark.transform, 2, 2, w - 4, h - 4, color);
                dark.canvasRenderer.SetAlpha(alpha); gem.canvasRenderer.SetAlpha(1f);
                return;
            }
            var icon = Kit.Icon(parent, a.PicKind == "ship" ? "Garage" : "Fit", cx, cy, k);
            icon.canvasRenderer.SetAlpha(alpha);
        }

        void Detail(Achieved now, int x0, int y0, int w, int h, int z)
        {
            var a = Find(chosen);
            var index = Array.IndexOf(all, a);
            var card = Kit.Card(root, x0, y0 + 2, w, h - 4, 12, new FrameStyle("#8793a8", "#465066", "#081018f0"));
            var earned = Has(now, index);
            Picture(card.transform, a, w / 2f, 20 * z + 22, 2, earned ? 1f : 0.45f);
            var y = 20 * z + 56;
            var nameSize = PixelFont.Width(PixelFont.Normalize(a.Name), 2) <= w - 20 && big ? 2 : z;
            Kit.Text(card.transform, a.Name, w / 2f, y, earned ? Palette.CoinText : Palette.White, nameSize, .5f);
            y += (big ? 26 : 16);
            foreach (var line in Wrap(PixelFont.Normalize(a.Text), (w - 24) / (7 * z)))
            {
                Kit.Text(card.transform, line, w / 2f, y, Palette.Dim, z, .5f);
                y += big ? 20 : 12;
            }
            y += 8;
            var kind = kinds[Array.FindIndex(kinds, k => k.Id == a.Kind)];
            Kit.Text(card.transform, kind.Name, w / 2f, y, Palette.Hex(kind.Color), z, .5f);
            y += big ? 20 : 14;
            if (earned) { Kit.Text(card.transform, "Earned", w / 2f, y, Palette.Good, z, .5f); return; }
            var have = CountOf(now, a);
            var said = Spaced(have) + "/" + Spaced(a.Goal);
            var bs = PixelFont.Width(said, z) <= w - 28 - 12 ? z : 1;
            var bar = Kit.Bar(card.transform, 14, y, w - 28, big ? 20 : 16, BarKind.Cargo, "", bs);
            bar.Set(have, a.Goal, said);
            y += big ? 28 : 22;
            Kit.Text(card.transform, Spaced(a.Goal - have) + " to go", w / 2f, y, Palette.Chosen, z, .5f);
        }

        static string Spaced(long n)
        {
            var s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (var i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, " ");
            return s;
        }

        /// <summary>The words in lines of at most <paramref name="chars"/> letters.</summary>
        static List<string> Wrap(string text, int chars)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > chars) { lines.Add(line); line = word; }
                else line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
