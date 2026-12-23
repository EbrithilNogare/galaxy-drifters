using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The inside of the Settings screen (the gear in the menu row; decisions 2026-12-13 "Settings are one level"): the sections as tabs across the top (Graphics, then the ones other features and plugins add:
    /// Achievements, Account, Debug, and last its own Credits), and the chosen section below as one list; the panel is as high as that section needs (<see cref="ScreenPanel"/>)
    /// and the list scrolls when it is longer than the screen. A section is a screen made like any menu screen (<see cref="ScreenFill"/>) and is built into
    /// the page; the page follows the Sim like the screen would (<see cref="IScreenRefresh"/> is passed on). The chosen section is remembered while the game runs, also when the screen is built again. A scenario's
    /// snapshot picks a section by its id as the tab (<see cref="IScreenPose"/>).</summary>
    public sealed class SettingsScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public const string Graphics = "Graphics";

        /// <summary>The panel a desktop wishes (art units): how wide its inside is, and the inside height it is centred for (a tall section: the top edge stays put). A phone takes the full width.</summary>
        public const int Width = 496, Stand = 440;

        public static Vector2 Wish(bool big) => big ? new Vector2(float.PositiveInfinity, float.PositiveInfinity) : new Vector2(Width, Stand);

        /// <summary>The section shown: kept for the whole run, so a rebuild (a new GUI size) stays where the player was.</summary>
        static string chosen = Graphics;

        HudSlots slots;
        RectTransform pane, root, page;
        UiScroll scroll;
        ScreenPanel panel;
        bool big;
        int tapMin, room, top;   // room: the most this screen's content can be high; top: where the section starts under the tabs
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
            panel = GetComponent<ScreenPanel>();
            room = panel ? panel.Room : (int)root.sizeDelta.y;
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
            ids.Add(CreditsPane.Id); titles.Add(CreditsPane.Id);
            if (!ids.Contains(chosen)) chosen = Graphics;
            int th = big ? tapMin : 24, gap = big ? 8 : 4;
            top = th + (big ? 12 : 8);
            Kit.Tabs(root, 0, 0, th, titles.ToArray(), ids.IndexOf(chosen), i => Choose(ids[i]), big ? 1.6f : 1f, gap);
            Kit.Rule(root, 0, th + (big ? 6 : 4), (int)root.sizeDelta.x, .25f);
            page = Kit.Rect("Page", root, 0, top, (int)root.sizeDelta.x, Mathf.Max(0, room - top));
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
            pane = Kit.Rect("Section", scroll.Content, 0, 0, w, h);   // a section is built into all the room there is, like a screen; the panel follows what it uses, never the other way
            Backdrop.Show(root, MenuPattern.Circuit);   // a section may name its own after this
            if (chosen == Graphics) GraphicsPane.Build(pane, big, tapMin);
            else if (chosen == CreditsPane.Id) CreditsPane.Build(pane, big);
            else
            {
                ScreenFill fill = null;
                foreach (var s in SettingsSections.All) if (s.Id == chosen) fill = s.Fill;
                fill ??= slots.ScreenOf(chosen);
                fill?.Invoke(pane, big);
            }
            Fit();
        }

        /// <summary>Makes the panel as high as the section reaches; a section longer than the screen scrolls.</summary>
        void Fit()
        {
            var need = UiScroll.Reach(pane);
            var high = panel ? panel.Fit(top + need) - top : room - top;
            var size = new Vector2(page.sizeDelta.x, Mathf.Max(0, high));
            if (page.sizeDelta != size) page.sizeDelta = scroll.Viewport.sizeDelta = size;
            scroll.FitContent(need);
        }

        static void Gone(GameObject go)
        {
            go.SetActive(false);   // Destroy waits for the end of the frame: it must not count in this frame's height
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }

        public void Refresh()
        {
            if (!pane) return;
            foreach (var screen in pane.GetComponents<IScreenRefresh>()) screen.Refresh();
            Fit();   // a section that rebuilt itself may have grown or shrunk
        }
    }
}
