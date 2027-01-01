using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>One button of the menu: its id (the icon's too unless it names one), the name of its screen, what pointing at it says, and whether it only exists over a station.</summary>
    readonly struct MenuEntry
    {
        public readonly string Id, Title, Hint, Icon;
        /// <summary>The letter of the keyboard that opens it, and closes it again.</summary>
        public readonly Key Letter;
        public readonly bool AtStation;

        public MenuEntry(string id, string title, string hint, Key letter, bool atStation = false, string icon = null) { Id = id; Letter = letter; Icon = icon ?? id; Title = title; Hint = hint; AtStation = atStation; }
    }

    /// <summary>Shows the name of a button while the pointer is on it (a plate under the row).</summary>
    sealed class PointedAt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<int> Enter;
        public Action Exit;
        public int Index;

        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke(Index);
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
    }

    /// <summary>The menu row beside the map (docs/design/07-ui-controls.md → GUI): hexagon glass keys (decisions 2026-12-13) with an icon and, where it can be read (<see cref="MenuRow.Named"/>), a name, Fit (the hull plan), Lab, Missions and Settings (the gear) always,
    /// Trade and Garage in amber only while over the station, on the left of the others: the row ends at the map, so keys that come and go are first and the others never move (decisions 2026-12-14). The Map opens only from the round map (decisions 2026-12-13); Account and the Debug menu are sections inside Settings, Achievements opens from Account.
    /// Pointing at one says what it does; a press opens its screen.</summary>
    sealed class MenuPanel
    {
        public static readonly MenuEntry[] Entries =
        {
            new MenuEntry("Trade", "Trade", "Sell and buy here", Key.T, true),   // the keys of the station first: the row grows to the left
            new MenuEntry("Garage", "Garage", "Your ships", Key.Y, true),
            new MenuEntry("Fit", "Fit", "Fit your ship", Key.U),
            new MenuEntry("Lab", "Lab", "Your ship's lab", Key.I),
            new MenuEntry("Missions", "Missions", "Missions and contracts", Key.O),
            new MenuEntry("Settings", "Settings", "Settings", Key.P),
        };

        /// <summary>The screens that have no key in the row (the Map: a press on the round map opens it; Skills: the Lab's research desk does), for the frame's title and icon.</summary>
        static readonly MenuEntry[] Others = { new MenuEntry("Map", "Map", "Map of the universe", Key.M), new MenuEntry("Skills", "Skills", "Your skills", Key.None, icon: "Lab") };

        /// <summary>The entry of a screen by its id, a key of the row or not; false when none has it.</summary>
        public static bool Find(string id, out MenuEntry entry)
        {
            foreach (var e in Entries) if (e.Id == id) { entry = e; return true; }
            foreach (var e in Others) if (e.Id == id) { entry = e; return true; }
            entry = default;
            return false;
        }

        readonly UiButton[] buttons = new UiButton[Entries.Length];
        readonly GameObject[] dots = new GameObject[Entries.Length];
        UiRoot root;
        GameObject caption;
        bool atStation, placed;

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
            var named = MenuRow.Named(root.Big, root.Scale);
            int bw = MenuRow.KeyWidth(root.Big), bh = MenuRow.KeyHeight(root.Big);
            for (var i = 0; i < Entries.Length; i++)
            {
                var id = Entries[i].Id;
                var b = Kit.HexButton(root.Art, 0, MenuRow.Margin, bh, named ? Entries[i].Title : null, () => open(id), .72f, id, named ? .72f : root.Big ? 1.35f : 1.05f);
                b.SetDocked(Entries[i].AtStation);
                var pointed = b.gameObject.AddComponent<PointedAt>();
                pointed.Index = i; pointed.Enter = self.Show; pointed.Exit = self.Hide;
                self.buttons[i] = b;
                self.dots[i] = Dot(b.transform, bw, root.Big);
            }
            return self;
        }

        /// <summary>The small dot of a key (docs/design/07-ui-controls.md → GUI): an orange light in its top right corner; off until a badge says so.</summary>
        static GameObject Dot(Transform button, int bw, bool big)
        {
            int s = big ? 12 : 7;
            var glow = Kit.Glow(button, bw * .72f - s / 2f, bw * .16f, s, s, s / 2 - 1, Palette.A(Palette.Chosen, .6f), 3);   // on the hexagon's upper right side
            var dot = Kit.Rect("Dot", glow.transform, 3, 3, s, s).gameObject.AddComponent<UnityEngine.UI.Image>();
            dot.sprite = Frames.Disc(); dot.color = Palette.Chosen; dot.raycastTarget = false;
            glow.gameObject.SetActive(false);
            return glow.gameObject;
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

        public RectTransform KeyOf(string id)
        {
            for (var i = 0; i < Entries.Length; i++) if (Entries[i].Id == id) return (RectTransform)buttons[i].transform;
            return null;
        }

        /// <summary>The screen whose letter that is, when it can be opened now (Trade and Garage only over a station); null when none is.</summary>
        public string Of(Key letter)
        {
            for (var i = 0; i < Entries.Length; i++) if (Entries[i].Letter == letter) return buttons[i].gameObject.activeInHierarchy ? Entries[i].Id : null;
            return letter == Others[0].Letter && root.gameObject.activeInHierarchy ? Others[0].Id : null;
        }

        /// <summary>The letters that open a screen: the keys of the row from right to left, then the Map.</summary>
        public static (Key letter, string screen)[] Letters()
        {
            var n = Entries.Length;
            var all = new (Key, string)[n + 1];
            for (var i = 0; i < n; i++) all[i] = (Entries[n - 1 - i].Letter, Entries[n - 1 - i].Id);
            all[n] = (Others[0].Letter, Others[0].Id);
            return all;
        }

        /// <summary>The id of the shown key at a point of the screen; null when none is there.</summary>
        public string KeyAt(Vector2 point, Camera camera)
        {
            for (var i = 0; i < Entries.Length; i++)
                if (buttons[i].gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)buttons[i].transform, point, camera)) return Entries[i].Id;
            return null;
        }

        /// <summary>The left edge of the key of that screen, NaN when it is not shown.</summary>
        public float X(string id)
        {
            for (var i = 0; i < Entries.Length; i++)
                if (Entries[i].Id == id) return buttons[i].gameObject.activeSelf ? ((RectTransform)buttons[i].transform).anchoredPosition.x : float.NaN;
            return float.NaN;
        }

        /// <summary>Hides Trade and Garage unless over the station, and puts the keys shown in a row that ends at the map.</summary>
        public void Refresh(bool station)
        {
            if (station == atStation && placed) return;
            atStation = station; placed = true;
            int n = Count(station), k = 0;
            for (var i = 0; i < Entries.Length; i++)
            {
                var shown = !Entries[i].AtStation || station;
                buttons[i].gameObject.SetActive(shown);
                if (!shown) continue;
                var (x, y) = MenuRow.Slot(k++, n, root.Width, root.Big);
                ((RectTransform)buttons[i].transform).anchoredPosition = new Vector2(x, -y);
            }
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
            int bw = MenuRow.KeyWidth(root.Big), bh = MenuRow.KeyHeight(root.Big);
            var x = ((RectTransform)buttons[i].transform).anchoredPosition.x;
            var plate = Kit.Banner(root.Art, root.Big ? Entries[i].Hint : Entries[i].Hint + "  (" + Entries[i].Letter + ")", x + bw / 2f, MenuRow.Margin + bh + 6, Entries[i].AtStation ? Palette.Amber : Palette.Menu, root.Big ? 1.6f : 1f);
            plate.raycastTarget = false;
            caption = plate.gameObject;
        }

        public bool CaptionShown => caption != null;

        public void Hide()
        {
            if (!caption) return;
            Scrap.Kill(caption);
            caption = null;
        }
    }
}
