using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Guide.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Guide.View
{
    /// <summary>The cheat sheet (the user's pick D, 2027-01-01), a book with a list: on the left the groups in amber with the pages of the open one under them, on the right one thing at a time: a large picture, its name, a few coloured
    /// dots with a word and a short line each, and at most one sentence. A press on a group opens it at its first page. Only the list ever scrolls. A page of something the pilot has not met is ???, after the others of its group.
    /// Everything is sized to the window, so the words keep their place on every screen. A scenario's snapshot turns to a page by its id as the tab (<see cref="IScreenPose"/>).</summary>
    public sealed partial class GuideScreen : MonoBehaviour, IScreenPose
    {
        ViewContext view;
        GuideWords words;
        GuideState state;
        List<GuidePage> groups;
        RectTransform root, page;
        UiScroll list;
        readonly Dictionary<string, UiButton> keys = new Dictionary<string, UiButton>();
        bool big;
        float z;         // the size of the text
        int keyH, gap, pad, w, h, listW, listH;

        /// <summary>The page shown, its part of the window, the list and its keys by group or page id (the tests read them).</summary>
        public string Shown => state.Open.Id;
        public string Group => state.Open.Group;
        public RectTransform Page => page;
        public UiScroll List => list;
        public IReadOnlyDictionary<string, UiButton> Keys => keys;
        public IReadOnlyList<GuideSheet> Sheets => state.Sheets;

        internal void Init(ViewContext context, IMet met, GuideState kept, bool isBig)
        {
            view = context; state = kept; big = isBig;
            words = new GuideWords(view, met);
            groups = GuideFeature.Groups(view.Data);
            root = (RectTransform)transform;
            w = (int)root.sizeDelta.x;
            h = TryGetComponent<ScreenPanel>(out var panel) ? panel.Fit(Mathf.Min(panel.Room, big ? panel.Room : GuideView.Wish(false).y)) : (int)root.sizeDelta.y;
            var k = Mathf.Min(1f, w / GuideView.Wish(false).x, h / GuideView.Wish(false).y);   // a smaller window: all of it smaller
            z = big ? 1.8f : Mathf.Max(1f, 2.3f * k);
            keyH = big ? view.Hud.TapMin : Mathf.RoundToInt(Mathf.Max(20f, 42f * k));
            gap = big ? 6 : Mathf.RoundToInt(7f * k);
            pad = Mathf.RoundToInt(big ? 14f : 24f * k);
            listH = h - (big ? 8 : 4);   // it ends over the step in the window's lower edge
            listW = Mathf.RoundToInt(w * (big ? .26f : .25f));
            Build();
        }

        /// <summary>Turns to a page by its id.</summary>
        public void Show(string id) { if (state.Turn(id)) Build(); }

        public void Pose(float seconds, string tab) => Show(tab);

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) Scrap.OffAndKill(root.GetChild(i).gameObject);
            BuildList();
            BuildPage();
        }

        /// <summary>The pages of a group, those the pilot has met first.</summary>
        List<GuideSheet> PagesOf(string group)
        {
            var known = state.Sheets.FindAll(s => s.Group == group && words.Knows(s));
            known.AddRange(state.Sheets.FindAll(s => s.Group == group && !words.Knows(s)));
            return known;
        }

        void BuildList()
        {
            keys.Clear();
            const int Edge = UiButton.Reach;   // the light round the lit key
            list = UiScroll.Make(root, -Edge, -Edge, listW + 2 * Edge, listH + Edge);
            int y = Edge, from = 0, to = 0;
            foreach (var group in groups)
            {
                var pages = PagesOf(group.Id);
                if (pages.Count == 0) continue;
                var open = group.Id == state.Open.Group;
                if (open) from = y;
                Key(group.Id, group.Name, Edge, ref y, Palette.Amber, pad * .7f, () => Show(pages[0].Id));
                if (!open) continue;
                foreach (var sheet in pages)
                {
                    var known = words.Knows(sheet);
                    if (sheet == state.Open) to = y + keyH;
                    var key = Key(sheet.Id, known ? sheet.Name : GuideWords.Unmet, Edge, ref y, known ? Palette.White : Palette.Dim, pad * 1.5f, () => Turn(sheet));
                    key.SetOn(sheet == state.Open);
                }
            }
            int all = y - gap, room = listH + Edge;
            list.SetContentHeight(Mathf.Max(all, room));
            var at = to <= room ? 0 : Mathf.Max(from - Edge, to + gap - room);   // from its top as long as the open page is in sight, else the open group first, or further down
            list.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(at, 0, Mathf.Max(0, all - room)));
            list.Draw();
        }

        UiButton Key(string id, string name, int x, ref int y, Color32 ink, float indent, Action press)
        {
            var key = Kit.Button(list.Content, x, y, listW, keyH, null, () => press());
            key.name = "Key " + id;
            var size = Mathf.Min(z * .95f, (listW - indent - pad * .5f) / Mathf.Max(1f, UiFont.Width(name, 1f)));
            Kit.Text(key.transform, name, indent, (keyH - UiFont.Cap * size) / 2f, ink, size);
            keys[id] = key;
            y += keyH + gap;
            return key;
        }

        /// <summary>Another page of the open group: the list stays where it is.</summary>
        void Turn(GuideSheet sheet)
        {
            if (keys.TryGetValue(state.Open.Id, out var before)) before.SetOn(false);
            state.Open = sheet;
            if (keys.TryGetValue(sheet.Id, out var now)) now.SetOn(true);
            Scrap.OffAndKill(page.gameObject);
            BuildPage();
        }

        void BuildPage()
        {
            Clear();
            int x = listW + (big ? 12 : Mathf.RoundToInt(pad * .7f)), pw = w - x;
            page = Kit.Card(root, x, 0, pw, h, 5, new FrameStyle(Palette.A(Palette.Holo, .35f), Palette.Hex("#071821ff"))).rectTransform;
            page.name = "Page";
            var sheet = state.Open;
            if (!words.Knows(sheet))
            {
                Kit.Icon(page, "Help", pw / 2f, h * .42f, h * .3f / Icons.Size).color = Palette.A(Palette.Holo, .35f);
                Kit.Text(page, words.Words("unknown"), pw / 2f, h * .68f, Palette.Dim, z, .5f);
                return;
            }

            float cap = UiFont.Cap * z, inner = pw - 2 * pad, dot = cap * .95f, left = pad + dot + 7f * z;
            var wordW = 0f;
            foreach (var m in sheet.Marks) if (words.Line(sheet, m, _ => true) is { } wide) wordW = Mathf.Max(wordW, UiFont.Width(wide.word, z));
            var textX = left + wordW + 9f * z;
            var lines = new List<(GuideMark mark, string word, string text)>();
            foreach (var m in sheet.Marks)
                if (words.Line(sheet, m, s => UiFont.Width(s, z) <= pw - pad - textX) is { } line) lines.Add((m, line.word, line.text));
            var sentence = sheet.Text == null ? new List<string>() : UiWords.Wrap(sheet.Text, inner, z);

            float step = 12.5f * z, name = z * 1.55f, head = UiFont.Cap * name + 9f * z;
            var need = head + lines.Count * step + 4f * z + Mathf.Max(0, sentence.Count * 11f * z - 4f * z);
            var y = h - pad - Mathf.Max(need, (h - 2 * pad) * (big ? .5f : .36f));   // the name stands at the same place on most pages; a full one begins higher
            Draw(sheet, pad, pad * .5f, inner, y - pad * .5f - 2f * z);

            Kit.Text(page, sheet.Name, pad, y, Palette.White, Mathf.Min(name, inner / Mathf.Max(1f, UiFont.Width(sheet.Name, 1f)))).name = "Name";
            y += head;
            foreach (var (mark, word, text) in lines)
            {
                var hex = Kit.Rect("Dot", page, pad, y + (cap - dot) / 2f, Frames.HexWidth(dot), dot).gameObject.AddComponent<Image>();
                hex.sprite = Frames.Hex(12, new FrameStyle(Palette.White, Palette.White, Palette.White)); hex.raycastTarget = false;
                hex.color = word == GuideWords.Unmet ? Palette.Dim : Ink(mark.Colour);
                Kit.Text(page, word, left, y, word == GuideWords.Unmet ? Palette.Dim : Palette.White, z);
                if (text.Length > 0) Kit.Text(page, text, textX, y, Palette.Menu, z);
                y += step;
            }
            y += 4f * z;
            foreach (var line in sentence) { Kit.Text(page, line, pad, y, Palette.Text, z); y += 11f * z; }
        }

        /// <summary>A colour of the data ("#rrggbb"), or one of the GUI's by its name.</summary>
        public static Color32 Ink(string colour) => colour switch
        {
            "ally" => Palette.Ally,
            "amber" => Palette.Amber,
            "chosen" => Palette.Chosen,
            "holo" => Palette.Holo,
            "good" => Palette.Good,
            "bad" => Palette.Bad,
            "dim" => Palette.Dim,
            "lode" => Palette.Lode,
            "antimatter" => Palette.Antimatter,
            "hp" => Palette.Of(BarKind.Hp),
            "attack" => Palette.Of(BarKind.Hp),
            "shield" => Palette.Of(BarKind.Shield),
            "energy" => Palette.Of(BarKind.Energy),
            "cargo" => Palette.Of(BarKind.Cargo),
            _ => colour.Length == 7 && colour[0] == '#' ? Palette.Hex(colour) : throw new ArgumentException($"guide.json: no colour \"{colour}\""),
        };
    }
}
