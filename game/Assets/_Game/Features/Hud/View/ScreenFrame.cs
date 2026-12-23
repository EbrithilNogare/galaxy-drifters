using GD.Core.View;
using System;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>A press on the dim round a screen's panel.</summary>
    sealed class OutsidePress : MonoBehaviour, IPointerClickHandler
    {
        public Action<Vector2, Camera> Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke(e.position, e.pressEventCamera);
    }

    /// <summary>The frame of a menu screen (Fit, Lab, Missions, ...): the game dimmed behind a glass panel with light brackets on its corners, the screen's icon and title and a Close key, over the whole view, so no press
    /// reaches the world and the wheel does not zoom. The panel is the full view, or as wide as the screen wishes (<see cref="ScreenWish"/>) and then as high as it asks (<see cref="ScreenPanel"/>), centred, with a lighter dim
    /// round a narrow one. What is inside comes from the feature that owns the screen (<see cref="HudSlots.Screen"/>); a screen nobody fills says,
    /// in the game's voice (docs/design/09-world.md → Voice), that it is not built yet. Its own canvas, above the HUD and below the Debug menu.</summary>
    sealed class ScreenFrame
    {
        readonly HudSlots slots;
        readonly int tapMin;

        public UiRoot Root { get; }
        public string Open { get; private set; }
        public RectTransform Content { get; private set; }

        /// <summary>A press outside the panel, at a point of the screen (the HUD says what it does).</summary>
        public Action<Vector2, Camera> Outside { get; set; }

        /// <summary>Whether something on the screen holds what a stray press must not throw away (<see cref="IScreenGuard"/>).</summary>
        public bool Guarded
        {
            get
            {
                if (!Content) return false;
                foreach (var guard in Content.GetComponentsInChildren<IScreenGuard>()) if (guard.Holds) return true;
                return false;
            }
        }

        public ScreenFrame(Transform parent, HudSlots slots, int phoneTapMin)
        {
            this.slots = slots; tapMin = phoneTapMin;
            Root = UiRoot.Create("Hud screens", 50, parent);
            Root.Resized += Rebuild;
        }

        public void Show(string id)
        {
            Open = id;
            Rebuild();
        }

        public void Close()
        {
            Open = null;
            Rebuild();
        }

        /// <summary>What a screen says while nobody has built it.</summary>
        static string Voice(string id) => id switch
        {
            "Fit" => "The yard has not opened this bay.",
            "Lab" => "The lab is dark. Nobody has switched it on.",
            "Missions" => "No messages. Earth says that is normal.",
            "Settings" => "Nothing to set. The screen is empty.",
            "Trade" => "The counter is closed.",
            "Garage" => "The garage doors are shut.",
            "Map" => "The map is still being drawn. Earth sends the charts later.",
            _ => "Nothing here yet.",
        };

        public void Rebuild()
        {
            var small = Open != null && slots.WishOf(Open) is { } asks && !float.IsInfinity(asks(Root.Big).x);   // a narrow panel (Settings on a desktop) may grow as far as the HUD
            (int, int)? least = Open == null || small ? null : UiScale.MenuLeast(Root.Big);
            if (Root.Least != least) { var was = Root.Scale; Root.Least = least; if (Root.Scale != was) return; }   // another size: the root has called this again
            Parts.Clear(Root.Full);
            Parts.Clear(Root.Art);
            Content = null;
            if (Open == null) { slots.Header(null); return; }
            var big = Root.Big;
            int z = big ? 2 : 1, inset = 20, edge = 12, bh = big ? tapMin : 24, bw = big ? 120 : 64, top = 10, header = top + bh + 8;
            int full = Root.Width - 2 * inset, pw = full, y = edge, room = Root.Height - 3 * edge - header;   // room: the most the content can be high
            var wish = slots.WishOf(Open);
            if (wish != null)
            {
                var wished = wish(big);
                pw = Mathf.CeilToInt(Mathf.Min(wished.x, full - 24)) + 24;
                y += Mathf.FloorToInt((room - Mathf.Min(wished.y, room)) / 2f);   // centred for the height it names; the top edge stays there
                room = Root.Height - y - header - 2 * edge;
            }
            int x = (Root.Width - pw) / 2, ph = header + room + 12;
            var dim = Kit.Dim(Root.Full, pw < full ? .3f : .6f);   // behind the whole screen, the panel keeps to the safe area; round a narrow panel the game stays visible
            dim.gameObject.AddComponent<OutsidePress>().Do = Outside;   // a press outside the panel closes it, or opens the menu key under it
            var card = Kit.Notch(Root.Art, x, y, pw, ph, Frames.NotchBig, FrameStyle.Screen);   // nearly solid: the HUD behind it must not show through; the notched outline has its own bold corners
            card.raycastTarget = true;   // a press on the panel is not a press outside it
            var wall = Backdrop.Make(card.transform, 10, 10, pw - 20, ph - 20, FrameStyle.Screen.Fill);   // the screen inside names its pattern (Backdrop.Show)
            string title = Open, icon = null;
            if (MenuPanel.Find(Open, out var entry)) { title = entry.Title; icon = entry.Icon; }
            var tx = 16;
            if (icon != null) { Kit.Icon(card.transform, icon, 16 + 10 * z, top + bh / 2f, .85f * z); tx += 24 * z; }
            Kit.Text(card.transform, title, tx, top + (bh - 14) / 2f, Palette.Ink, 2, 0, TextLook.Glow);
            Kit.Rule(card.transform, 12, top + bh + 4, pw - 24, .25f);
            Kit.Button(card.transform, pw - 12 - bw, top, bw, bh, Open == "Fit" ? "Fly" : "Close", Close, z);   // the Fit screen's way out is back to flying (the user's design)
            float free = x + tx + UiFont.WidthUnits(title, 2) + 8 * z, end = x + pw - 12 - bw - 8 * z;
            slots.Header(new Rect(free, y + top, end - free, bh), y);   // where the warning lines stand while this screen is open (Core.View's TopLine)
            var content = Content = Kit.Rect("Content", card.transform, 12, header, pw - 24, room);
            if (wish != null)
                content.gameObject.AddComponent<ScreenPanel>().Init(room, wanted =>
                {
                    var high = Mathf.Clamp(Mathf.CeilToInt(wanted), 1, room);
                    content.sizeDelta = new Vector2(content.sizeDelta.x, high);
                    card.rectTransform.sizeDelta = new Vector2(pw, header + high + 12);
                    wall.rectTransform.sizeDelta = new Vector2(pw - 20, header + high + 12 - 20);
                    return high;
                });
            var fill = slots.ScreenOf(Open);
            if (fill != null) { fill(Content, big); return; }
            float mid = Content.sizeDelta.x / 2f, cy = Content.sizeDelta.y / 2f;
            Kit.Text(Content, "Not built yet", mid, cy - 14 * z, Palette.Dim, 2, .5f);
            Kit.Text(Content, Voice(Open), mid, cy + 6 * z, Palette.Dim, z, .5f);
        }
    }
}
