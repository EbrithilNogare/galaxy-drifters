using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The inside of the Settings screen (the gear in the menu row; decisions 2026-12-13 "Settings are one level"): the sections as tabs across the top (Graphics, then the ones other features and plugins add:
    /// Achievements, Account, Debug), and the chosen section below as one list that scrolls when it is longer than the page. A section is a screen made like any menu screen (<see cref="ScreenFill"/>) and is built into
    /// the page; the page follows the Sim like the screen would (<see cref="IScreenRefresh"/> is passed on). The chosen section is remembered while the game runs, also when the screen is built again. A scenario's
    /// snapshot picks a section by its id as the tab (<see cref="IScreenPose"/>).</summary>
    public sealed class SettingsScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public const string Graphics = "Graphics";

        /// <summary>The section shown: kept for the whole run, so a rebuild (a new GUI size) stays where the player was.</summary>
        static string chosen = Graphics;

        HudSlots slots;
        RectTransform pane, root, page;
        UiScroll scroll;
        bool big;
        int tapMin;
        readonly List<string> ids = new List<string>();

        /// <summary>The id of the section shown (pictures and tests read it).</summary>
        public string Chosen => chosen;
        public RectTransform Pane => pane;
        /// <summary>The ids of the sections, as the tabs show them left to right.</summary>
        public string[] Sections => ids.ToArray();
        /// <summary>The list of the section (the tests ask whether it scrolls).</summary>
        public UiScroll Scroll => scroll;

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
            ids.Clear();
            var titles = new List<string>();
            ids.Add(Graphics); titles.Add(Graphics);
            foreach (var s in slots.Sections) { ids.Add(s.Id); titles.Add(s.Title); }
            foreach (var s in SettingsSections.All) { ids.Add(s.Id); titles.Add(s.Title); }
            if (!ids.Contains(chosen)) chosen = Graphics;
            int th = big ? tapMin : 24, gap = big ? 8 : 4, top = th + (big ? 12 : 8);
            Kit.Tabs(root, 0, 0, th, titles.ToArray(), ids.IndexOf(chosen), i => Choose(ids[i]), big ? 1.6f : 1f, gap);
            Kit.Rule(root, 0, th + (big ? 6 : 4), (int)root.sizeDelta.x, .25f);
            page = Kit.Rect("Page", root, 0, top, (int)root.sizeDelta.x, Mathf.Max(0, (int)root.sizeDelta.y - top));
            Fill();
        }

        /// <summary>Shows a section by its id (the tests and pictures call it; a press on its tab does the same).</summary>
        public void Show(string id) => Choose(id);

        /// <summary>A scenario's snapshot: the tab is a section's id ("Graphics", "Achievements", "Account", "Debug").</summary>
        public void Pose(float seconds, string tab) { if (tab != null && ids.Contains(tab)) Choose(tab); }

        void Choose(string id)
        {
            if (id == chosen && pane) return;
            chosen = id;
            Build();
        }

        void Fill()
        {
            for (var i = page.childCount - 1; i >= 0; i--) Gone(page.GetChild(i).gameObject);
            int w = (int)page.sizeDelta.x, h = (int)page.sizeDelta.y;
            scroll = UiScroll.Make(page, 0, 0, w, h);
            pane = scroll.Content;
            pane.sizeDelta = new Vector2(w, h);   // a section is built into the page's size, like a screen
            if (chosen == Graphics) GraphicsPane.Build(pane, big, tapMin);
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
