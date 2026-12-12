using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The inside of the Settings screen (the gear in the menu row): a column of sections on the left (Graphics, then the ones other features and plugins add: Achievements, Account, Debug), the chosen one
    /// on the right. A section is a screen made like any menu screen (<see cref="ScreenFill"/>) and is built into the right pane; the pane follows the Sim like the screen would
    /// (<see cref="IScreenRefresh"/> is passed on). The chosen section is remembered while the game runs, also when the screen is built again (the GUI's size changed).</summary>
    public sealed class SettingsScreen : MonoBehaviour, IScreenRefresh
    {
        public const string Graphics = "Graphics";

        /// <summary>The section shown: kept for the whole run, so a rebuild (a new GUI size) stays where the player was.</summary>
        static string chosen = Graphics;

        HudSlots slots;
        RectTransform pane, root;
        bool big;
        int tapMin;
        readonly List<UiButton> tabs = new List<UiButton>();
        readonly List<string> ids = new List<string>();

        /// <summary>The id of the section shown (pictures and tests read it).</summary>
        public string Chosen => chosen;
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
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            tabs.Clear(); ids.Clear();
            int z = big ? 2 : 1, bh = big ? tapMin : 24, gap = 4 * z;
            var all = new List<(string id, string title)> { (Graphics, Graphics) };
            foreach (var s in slots.Sections) all.Add((s.Id, s.Title));
            foreach (var s in SettingsSections.All) all.Add((s.Id, s.Title));
            var widest = 0;
            foreach (var (_, title) in all) widest = Mathf.Max(widest, PixelFont.Width(PixelFont.Normalize(title), z));
            int listW = widest + 2 * (Shapes.Tip(0, bh) + 8 * z), y = 0;
            var known = false;
            foreach (var (id, _) in all) known |= id == chosen;
            if (!known) chosen = Graphics;
            foreach (var (id, title) in all)
            {
                var section = id;
                var tab = Kit.Button(root, 0, y, listW, bh, title, () => Choose(section), z);
                tab.SetOn(id == chosen);
                tabs.Add(tab); ids.Add(id);
                y += bh + gap;
            }
            int left = listW + 12 * z;
            pane = Kit.Rect("Section", root, left, 0, Mathf.Max(0, (int)root.sizeDelta.x - left), (int)root.sizeDelta.y);
            Fill();
        }

        /// <summary>Shows a section by its id (the tests and pictures call it; a press on its button does the same).</summary>
        public void Show(string id) => Choose(id);

        void Choose(string id)
        {
            if (id == chosen) return;
            chosen = id;
            for (var i = 0; i < tabs.Count; i++) tabs[i].SetOn(ids[i] == chosen);
            Fill();
        }

        void Fill()
        {
            for (var i = pane.childCount - 1; i >= 0; i--) { var child = pane.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            foreach (var c in pane.GetComponents<MonoBehaviour>()) if (c != null && c != this) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
            if (chosen == Graphics) { GraphicsPane.Build(pane, big, tapMin); return; }
            ScreenFill fill = null;
            foreach (var s in SettingsSections.All) if (s.Id == chosen) fill = s.Fill;
            fill ??= slots.ScreenOf(chosen);
            fill?.Invoke(pane, big);
        }

        public void Refresh()
        {
            foreach (var screen in pane.GetComponents<IScreenRefresh>()) screen.Refresh();
        }
    }
}
