using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>One button of the menu: its id (also the icon's), the name of its screen, what pointing at it says, and whether it only exists over a station.</summary>
    readonly struct MenuEntry
    {
        public readonly string Id, Title, Hint;
        public readonly bool AtStation;

        public MenuEntry(string id, string title, string hint, bool atStation = false) { Id = id; Title = title; Hint = hint; AtStation = atStation; }
    }

    /// <summary>Shows the name of a button while the pointer is on it (design/hud.js: a plate under the row).</summary>
    sealed class PointedAt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<int> Enter;
        public Action Exit;
        public int Index;

        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke(Index);
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    }

    /// <summary>The menu row beside the map (docs/design/07-ui-controls.md → GUI): hexagon buttons with icons, Fit, Lab, Missions, Achievements and Account always, Trade and Garage
    /// only while over the station. The Debug menu adds its button after these (<see cref="MenuRow"/>). Pointing at one shows its name; a press opens its screen.</summary>
    sealed class MenuPanel
    {
        public static readonly MenuEntry[] Entries =
        {
            new MenuEntry("Fit", "Fit", "Fit your ship"),
            new MenuEntry("Lab", "Lab", "Lab"),
            new MenuEntry("Missions", "Missions", "Missions"),
            new MenuEntry("Achievements", "Achievements", "Achievements"),
            new MenuEntry("Account", "Account", "Account"),
            new MenuEntry("Trade", "Trade", "Trade", true),
            new MenuEntry("Garage", "Garage", "Garage", true),
        };

        readonly UiButton[] buttons = new UiButton[Entries.Length];
        readonly GameObject[] dots = new GameObject[Entries.Length];
        UiRoot root;
        GameObject caption;
        bool atStation;

        public int Count(bool station)
        {
            var n = 0;
            foreach (var e in Entries) if (!e.AtStation || station) n++;
            return n;
        }

        public UiButton Button(int i) => buttons[i];
        public bool Visible(int i) => buttons[i].gameObject.activeSelf;

        public static MenuPanel Build(UiRoot root, Action<string> open)
        {
            var self = new MenuPanel { root = root };
            int z = root.Big ? 2 : 1, bw = MenuRow.ButtonWidth(root.Big), bh = MenuRow.ButtonHeight(root.Big);
            for (var i = 0; i < Entries.Length; i++)
            {
                var id = Entries[i].Id;
                var (x, y) = MenuRow.Slot(i, root.Width, root.Big);
                var b = Kit.Button(root.Art, x, y, bw, bh, "", () => open(id), z, id, z);
                var pointed = b.gameObject.AddComponent<PointedAt>();
                pointed.Index = i; pointed.Enter = self.Show; pointed.Exit = self.Hide;
                self.buttons[i] = b;
                self.dots[i] = Dot(b.transform, bw, root.Big);
            }
            return self;
        }

        /// <summary>The small dot of a button (docs/design/07-ui-controls.md → GUI): an orange hexagon with a dark rim in the top right corner of the button; off until a badge says so.</summary>
        static GameObject Dot(Transform button, int bw, bool big)
        {
            int w = big ? 20 : 12, h = big ? 18 : 10;
            var rim = Kit.Hex(button, bw - w - (big ? 8 : 4) - 2, big ? 6 : 2, w + 4, h + 4, Palette.Outline);
            Kit.Hex(rim.transform, 2, 2, w, h, Palette.Chosen);
            rim.gameObject.SetActive(false);
            return rim.gameObject;
        }

        /// <summary>Lights the dot of every shown button whose screen's badge (<see cref="HudSlots.Badge"/>) says true.</summary>
        public void Badges(HudSlots slots, Simulation sim, int player)
        {
            for (var i = 0; i < Entries.Length; i++)
            {
                var on = buttons[i].gameObject.activeSelf && slots.HasBadge(Entries[i].Id, sim, player);
                if (dots[i].activeSelf != on) dots[i].SetActive(on);
            }
        }

        public bool DotShown(int i) => dots[i].activeSelf;

        /// <summary>Hides Trade and Garage unless over the station, and tells the row how many places are used.</summary>
        public void Refresh(bool station)
        {
            atStation = station;
            for (var i = 0; i < Entries.Length; i++) buttons[i].gameObject.SetActive(!Entries[i].AtStation || station);
            MenuRow.SetUsed(Count(station));
        }

        /// <summary>Lights the button whose screen is open.</summary>
        public void SetOpen(string id)
        {
            for (var i = 0; i < Entries.Length; i++) buttons[i].SetOn(Entries[i].Id == id);
        }

        public void Show(int i)
        {
            Hide();
            if (!buttons[i].gameObject.activeSelf) return;
            int bw = MenuRow.ButtonWidth(root.Big), bh = MenuRow.ButtonHeight(root.Big);
            var (x, _) = MenuRow.Slot(i, root.Width, root.Big);
            var plate = Kit.Banner(root.Art, Entries[i].Hint, x + bw / 2f, MenuRow.Margin + (int)(bh * 1.5f) + 4, Palette.Menu, root.Big ? 2 : 1);
            plate.raycastTarget = false;
            caption = plate.gameObject;
        }

        public bool CaptionShown => caption != null;

        public void Hide()
        {
            if (!caption) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(caption); else UnityEngine.Object.DestroyImmediate(caption);
            caption = null;
        }
    }
}
