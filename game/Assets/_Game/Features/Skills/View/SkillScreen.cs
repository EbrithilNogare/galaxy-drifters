using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Skills.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Skills.View
{
    /// <summary>The inside of the Skills screen (the user's pick: honeycomb): the 66 cells round the lab's sign, a colour per branch (dark: shut, coloured edge: can be learned, filled: learned; the big skills have
    /// a second line), and beside them the chosen skill with its Learn key. The sign itself shows the points and the key that takes them all back. The Finds tab is the Lab's own desk: what books and drops
    /// teach. It sends <see cref="SkillsFeature"/> commands; the Sim decides and says why not.</summary>
    public sealed class SkillScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        sealed class Press : MonoBehaviour, IPointerClickHandler
        {
            public System.Action Do;
            public void OnPointerClick(PointerEventData e) => Do();
        }

        /// <summary>The chosen cell when it is the sign.</summary>
        const int Sign = -1;

        ViewContext view;
        SkillPlan plan;
        IReadOnlyList<SkillStat> stats;
        IReadOnlyList<SkillBranch> branches;
        RectTransform root, card, side;
        bool big;
        int chosen = Sign, refused;
        bool sure;
        long shown;
        float z, y, inner;

        /// <summary>The chosen skill's id, or null for the sign.</summary>
        public string Chosen => chosen < 0 ? null : plan.Skills[chosen].Id;
        /// <summary>The Learn key (or the key that takes the points back); null when the chosen skill is known.</summary>
        public UiButton Key { get; private set; }
        /// <summary>The words of the side panel, for the tests.</summary>
        public List<string> Words { get; } = new List<string>();

        internal void Init(ViewContext view, SkillPlan plan, bool big)
        {
            this.view = view; this.plan = plan; this.big = big;
            root = (RectTransform)transform;
            stats = view.Data.Get(SkillStat.Topic()); branches = view.Data.Get(SkillBranch.Topic());
            z = big ? 2 : 1.5f;
            Backdrop.Show(root, MenuPattern.AlienPages);
            if (Tree is { } tree) refused = tree.Refused;   // an old refusal is not this visit's
            Build();
        }

        Simulation Sim => view.Driver.Sim;
        SkillTree? Tree => Sim == null ? null : SkillsFeature.Of(Sim.World, view.Player);
        int Free(in SkillTree tree) => SkillsFeature.Free(plan.Tuning, tree, Rank.LevelOf(Sim.World, view.Player));

        public void Refresh() { if (Tree is { } tree && Shown(tree) != shown) Build(); }

        /// <summary><paramref name="tab"/>: a skill's id, or "Sign".</summary>
        public void Pose(float seconds, string tab) { if (tab != null) Choose(plan.IndexOf(tab)); }

        public void Choose(int skill)
        {
            chosen = skill; sure = false;
            if (Tree is { } tree) refused = tree.Refused;
            Build();
        }

        /// <summary>Changes with everything the screen shows.</summary>
        long Shown(in SkillTree tree)
        {
            long k = tree.Version * 1000003L ^ tree.Refused * 7919L ^ Free(tree) * 104729L ^ chosen * 31L ^ (sure ? 1L << 40 : 0);
            if (chosen < 0) return k ^ (AtStation() ? 1L << 41 : 0);
            foreach (var (id, _) in plan.Skills[chosen].Needs) k = k * 31 + plan.Held(Sim.World, view.Player, id);
            return k;
        }

        bool AtStation() => Dock.At(Sim.World, Sim.World.Bodies.Get(view.Player).Pos, out _);

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--)
                if (Application.isPlaying) Destroy(root.GetChild(i).gameObject); else DestroyImmediate(root.GetChild(i).gameObject);
            Key = null; Words.Clear();
            float w = root.sizeDelta.x, h = root.sizeDelta.y;
            if (!(Tree is { } tree)) { Kit.Text(root, "No skills on this ship.", w / 2f, h / 2f, Palette.Dim, z, .5f); return; }
            shown = Shown(tree);
            var wide = 11.2f * Mathf.Sqrt(3f);   // eleven cells across the middle row, nine rows
            var r = Mathf.Min((h - 2) / 14f, w * (big ? .6f : .66f) / wide);
            float panel = Mathf.Min(big ? 340 : 270, w - wide * r - 8 * z), room = w - panel - 8 * z;   // the words get what the comb leaves
            Comb(tree, room / 2f, h / 2f, r);
            Side(tree, w - panel, panel, h);
        }

        // ---- the honeycomb

        void Comb(in SkillTree tree, float cx, float cy, float r)
        {
            var step = r * Mathf.Sqrt(3f);
            for (int i = 0; i < plan.Skills.Count; i++)
            {
                var s = plan.Skills[i];
                var colour = Colour(s.Branch);
                float x = cx + step * (s.Q + s.R / 2f), top = cy + 1.5f * r * s.R;
                bool known = tree.Has(i), open = !known && s.Built && plan.Open(tree, i), on = i == chosen;
                Color32 dark = Palette.Glass, fill, edge, ink;
                if (known) { fill = Mix(colour, Color.white, .08f); edge = Mix(colour, Color.white, .4f); ink = Palette.Space; }
                else if (open) { fill = Mix(dark, colour, .22f); edge = colour; ink = Mix(colour, Color.white, .35f); }
                else { fill = Mix(dark, colour, s.IsBig ? .16f : .04f); edge = Mix(dark, colour, s.IsBig ? .6f : .38f); ink = Mix(dark, colour, .62f); }
                if (on) { edge = Palette.Chosen; if (!known) { fill = Palette.Hex("#3a2410"); ink = Palette.ChosenText; } }
                var cell = i;
                Cell(s.Id, x, top, r * (on ? 1.94f : 1.86f), fill, edge, () => Choose(cell));
                if (s.IsBig) Line(x, top, r * 1.5f, edge);
                Mark(s.Stat == null ? s.Icon : Stat(s).Icon, x, top, r, ink);
            }
            Cell("Sign", cx, cy, r * 1.8f, Palette.Hex("#12384a"), chosen == Sign ? Palette.Chosen : Palette.Ink, () => Choose(Sign));
            Mark("Lab", cx, cy, r, Palette.Ink);
        }

        void Cell(string id, float x, float y, float high, Color32 fill, Color32 edge, System.Action press)
        {
            var h = Mathf.Max(6, Mathf.RoundToInt(high));
            var w = Frames.HexWidth(h);
            var img = Kit.Rect("Skill " + id, root, x - w / 2f, y - h / 2f, w, h).gameObject.AddComponent<Image>();
            img.sprite = Frames.Hex(h, new FrameStyle(edge, fill));
            img.alphaHitTestMinimumThreshold = .1f;   // the rows overlap: a tip belongs to its own cell
            img.gameObject.AddComponent<Press>().Do = press;
        }

        void Line(float x, float y, float high, Color32 colour)
        {
            var h = Mathf.RoundToInt(high);
            var w = Frames.HexWidth(h);
            var img = Kit.Rect("Line", root, x - w / 2f, y - h / 2f, w, h).gameObject.AddComponent<Image>();
            img.sprite = Frames.HexRing(h, 1f); img.color = colour; img.raycastTarget = false;
        }

        void Mark(string icon, float x, float y, float r, Color32 ink) => Kit.Icon(root, icon, x, y, r * .95f / Icons.Size).color = ink;

        // ---- the side: the tabs, the points and the chosen skill

        void Side(in SkillTree tree, float x, float w, float h)
        {
            int key = big ? view.Hud.TapMin : 28, half = Mathf.FloorToInt((w - 4 * z) / 2f);
            Kit.Button(root, x, 0, half, key, "Skills", () => { }, z).SetOn(true);
            if (view.Hud.ScreenOf(SkillsView.Lab) != null) Kit.Button(root, x + w - half, 0, half, key, "Finds", () => ScreenRemote.Open?.Invoke(SkillsView.Lab, -1f, "Pick-desk"), z);
            var free = Free(tree);
            var line = key + 5 * z;
            var words = free == 1 ? "1 point free" : free + " points free";
            Kit.Text(root, words, x, line, free > 0 ? Palette.ChosenText : Palette.Dim, 1.2f * z);
            Words.Add(words);
            var top = line + 14 * z;
            card = Kit.Notch(root, x, top, w, h - top, Frames.NotchSmall, new FrameStyle(Palette.Chosen, Palette.Hex("#1c1208ff"))).rectTransform;
            float pad = 8 * z;
            inner = w - 2 * pad;
            y = 0;
            var bottom = h - top - pad - key;
            var scroll = UiScroll.Make(card, Mathf.RoundToInt(pad), Mathf.RoundToInt(pad), Mathf.RoundToInt(inner), 10);
            side = scroll.Content;
            if (chosen < 0) About(tree, pad, bottom, key); else One(tree, plan.Skills[chosen], pad, bottom, key);
            scroll.Viewport.sizeDelta = new Vector2(inner, (Key ? bottom - 4 * z : bottom + key) - pad);   // the key stands under the words, wherever they are scrolled to
            scroll.SetContentHeight(Mathf.CeilToInt(y));
        }

        void One(in SkillTree tree, Skill s, float pad, float bottom, int key)
        {
            var colour = Colour(s.Branch);
            int have = plan.LearnedIn(tree, s.Branch);
            if (bottom - pad > 45 * z) Say(Branch(s.Branch).Name + " " + have + "/10", colour);   // the smallest phone has no line for it: the cell shows the colour
            Say(s.Stat == null ? s.Name : Stat(s).Name, Palette.White, 1.15f);
            var no = tree.Has(chosen) ? null : plan.WhyNot(Sim.World, view.Player, tree, chosen) ?? Refusal(tree);
            if (no != null) Say(no, Palette.Bad);   // first of all: a small phone shows it without scrolling
            if (s.Stat == null) Say(s.Says + ".", Palette.Good);
            else Say((s.Step > 0 ? "+" : "") + s.Step + " %", Palette.Good, 1.15f);
            if (tree.Has(chosen)) { y += 2 * z; Say("Learned", Palette.Label); return; }
            Say("Costs 1 point", Palette.Label);
            foreach (var (id, amount) in s.Needs)
            {
                var held = plan.Held(Sim.World, view.Player, id);
                Say(Resource.Find(view.Data, id).Name + " " + UiWords.Spaced(Mathf.Min(held, amount)) + "/" + UiWords.Spaced(amount), held >= amount ? Palette.Good : Palette.AmberInk);
            }
            if (!s.IsBig) Ahead(tree, s, colour, have);
            var press = s.Id;
            Key = Kit.Button(card, pad, bottom, Mathf.FloorToInt(inner), key, "Learn", () => Sim.Send(new Command(SkillsFeature.LearnOf(press), view.Player)), 1.2f * z);
            Key.Interactable = plan.WhyNot(Sim.World, view.Player, tree, chosen) == null;
        }

        /// <summary>The big skill this branch leads to.</summary>
        void Ahead(in SkillTree tree, Skill s, Color32 colour, int have)
        {
            foreach (var other in plan.Skills)
            {
                if (!other.IsBig || other.Branch != s.Branch) continue;
                y += 2 * z;
                Kit.Rule(side, 0, y, inner, .25f);
                y += 4 * z;
                Say(other.Name, Palette.ChosenText);
                Say(!other.Built ? "Not in the game yet" : have >= plan.Tuning.BigAfter ? "Open" : "Opens at " + plan.Tuning.BigAfter + "/10", Palette.Label);
            }
        }

        void About(in SkillTree tree, float pad, float bottom, int key)
        {
            Say("Learned " + tree.Count + "/" + plan.Skills.Count, Palette.White, 1.15f);
            Say("Every level gives a point. A skill needs one of its colour beside it.", Palette.Label);
            if (tree.Count == 0) return;
            var cost = plan.Tuning.CostOfReset(tree.Resets);
            var no = !AtStation() ? "Points are taken back at a station." : Refusal(tree);
            if (no != null) { y += 2 * z; Say(no, AtStation() ? Palette.Bad : Palette.Dim); }
            Key = Kit.Button(card, pad, bottom, Mathf.FloorToInt(inner), key, sure ? "Yes, " + cost + " AM" : "Take all back", () =>
            {
                if (!sure) { sure = true; Build(); return; }
                sure = false;
                Sim.Send(new Command(SkillsFeature.Reset, view.Player));
            }, z);
            Key.Interactable = AtStation();
        }

        string Refusal(in SkillTree tree) => tree.Refused > refused ? tree.Message : null;

        void Say(string text, Color32 colour, float size = 1f)
        {
            Words.Add(text);
            var line = "";
            foreach (var word in (text + " \n").Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (word != "\n" && (line.Length == 0 || UiFont.WidthUnits(next, size * z) <= inner)) { line = next; continue; }
                Kit.Text(side, line, 0, y, colour, size * z);
                y += 11 * size * z;
                line = word;
            }
        }

        SkillStat Stat(Skill s) { foreach (var e in stats) if (e.Id == s.Stat) return e; return null; }
        SkillBranch Branch(string id) { foreach (var e in branches) if (e.Id == id) return e; return null; }
        Color32 Colour(string branch) => Palette.Hex(Branch(branch).Color);
        static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);
    }
}
