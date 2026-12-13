using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The inside of the Settings screen (the gear in the menu row; decision 2026-12-12 "Settings layout"): a rail of keys on the left, one per section, each with its icon (Graphics, then the
    /// ones other features and plugins add: Achievements, Account, Debug), and the chosen section on the right as a page: its tabs along the top (the Missions style) and its content
    /// below, in a list that scrolls when it is longer than the page. A section is a screen made like any menu screen (<see cref="ScreenFill"/>) and is built into the page; the page follows
    /// the Sim like the screen would (<see cref="IScreenRefresh"/> is passed on). The chosen section and tab are remembered while the game runs, also when the screen is built again.</summary>
    public sealed class SettingsScreen : MonoBehaviour, IScreenRefresh
    {
        public const string Graphics = "Graphics";

        /// <summary>The section and tab shown: kept for the whole run, so a rebuild (a new GUI size) stays where the player was.</summary>
        static string chosen = Graphics;
        static int tab;

        HudSlots slots;
        RectTransform pane, root, page;
        UiScroll scroll;
        bool big;
        int tapMin;
        readonly List<UiButton> rail = new List<UiButton>();
        readonly List<string> ids = new List<string>();

        /// <summary>The id of the section shown (pictures and tests read it), and its tab.</summary>
        public string Chosen => chosen;
        public int Tab => tab;
        public RectTransform Pane => pane;

        internal void Init(HudSlots hud, bool isBig)
        {
            slots = hud; big = isBig; tapMin = hud.TapMin;
            SettingsSections.TapMin = tapMin;   // the plugins' sections read it (the HUD set it from data/hud.json when it started)
            root = (RectTransform)transform;
            Build();
        }

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) Gone(root.GetChild(i).gameObject);
            rail.Clear(); ids.Clear();
            int kw = big ? 96 : 64, kh = big ? Mathf.Max(tapMin, 64) : 46, gap = big ? 8 : 5, y = 0;
            var all = new List<(string id, string title)> { (Graphics, Graphics) };
            foreach (var s in slots.Sections) all.Add((s.Id, s.Title));
            foreach (var s in SettingsSections.All) all.Add((s.Id, s.Title));
            var known = false;
            foreach (var (id, _) in all) known |= id == chosen;
            if (!known) { chosen = Graphics; tab = 0; }
            foreach (var (id, title) in all)
            {
                var section = id;
                var key = Kit.Button(root, 0, y, kw, kh, title, () => Choose(section), big ? 1.2f : .9f, System.Array.IndexOf(Icons.Ids, id) >= 0 ? id : "Settings", big ? 1.1f : .8f);
                key.SetOn(id == chosen);
                rail.Add(key); ids.Add(id);
                y += kh + gap;
            }
            int left = kw + (big ? 16 : 12);
            page = Kit.Rect("Page", root, left, 0, Mathf.Max(0, (int)root.sizeDelta.x - left), (int)root.sizeDelta.y);
            Kit.Rect("Line", root, left - (big ? 9 : 7), 0, 1, (int)root.sizeDelta.y).gameObject.AddComponent<UnityEngine.UI.Image>().color = Palette.A(Palette.Holo, .2f);
            Fill();
        }

        /// <summary>Shows a section by its id (the tests and pictures call it; a press on its key does the same).</summary>
        public void Show(string id, int tabIndex = 0) { Choose(id); ShowTab(tabIndex); }

        void Choose(string id)
        {
            if (id == chosen) return;
            chosen = id; tab = 0;
            for (var i = 0; i < rail.Count; i++) rail[i].SetOn(ids[i] == chosen);
            Fill();
        }

        void ShowTab(int index)
        {
            if (index == tab) return;
            tab = index;
            Fill();
        }

        string[] TabsOf(string id)
        {
            if (id == Graphics) return GraphicsPane.Tabs;
            foreach (var s in SettingsSections.All) if (s.Id == id) return new[] { s.Title };
            foreach (var s in slots.Sections) if (s.Id == id) return new[] { s.Title };
            return new[] { id };
        }

        void Fill()
        {
            for (var i = page.childCount - 1; i >= 0; i--) Gone(page.GetChild(i).gameObject);
            pane = null;
            var tabs = TabsOf(chosen);
            tab = Mathf.Clamp(tab, 0, tabs.Length - 1);
            int th = big ? tapMin : 22, w = (int)page.sizeDelta.x, h = (int)page.sizeDelta.y, top = th + (big ? 12 : 8);
            Kit.Tabs(page, 0, 0, th, tabs, tab, ShowTab, big ? 1.6f : 1f, big ? 8 : 4);
            scroll = UiScroll.Make(page, 0, top, w, h - top);
            pane = scroll.Content;
            pane.sizeDelta = new Vector2(w, h - top);   // a section is built into the page's size, like a screen
            if (chosen == Graphics) GraphicsPane.Build(pane, big, tapMin, tab);
            else
            {
                ScreenFill fill = null;
                foreach (var s in SettingsSections.All) if (s.Id == chosen) fill = s.Fill;
                fill ??= slots.ScreenOf(chosen);
                fill?.Invoke(pane, big);
            }
            scroll.FitContent();
        }

        static void Gone(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        public void Refresh()
        {
            if (!pane) return;
            foreach (var screen in pane.GetComponents<IScreenRefresh>()) screen.Refresh();
            scroll.FitContent();   // a section that rebuilt itself may have grown
        }
    }
}
