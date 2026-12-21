using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The frame of a menu screen (Fit, Lab, Missions, ...): the game dimmed behind a glass panel with light brackets on its corners, the screen's icon and title and a Close key, over the whole view, so no press
    /// reaches the world and the wheel does not zoom. What is inside comes from the feature that owns the screen (<see cref="HudSlots.Screen"/>); a screen nobody fills says,
    /// in the game's voice (docs/design/09-world.md → Voice), that it is not built yet. Its own canvas, above the HUD and below the Debug menu.</summary>
    sealed class ScreenFrame
    {
        readonly HudSlots slots;
        readonly int tapMin;

        public UiRoot Root { get; }
        public string Open { get; private set; }
        public RectTransform Content { get; private set; }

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
            "Map" => "The galaxy map is still being drawn. Earth sends the charts later.",
            _ => "Nothing here yet.",
        };

        public void Rebuild()
        {
            Parts.Clear(Root.Full);
            Parts.Clear(Root.Art);
            Content = null;
            if (Open == null) { slots.Header(null); return; }
            var big = Root.Big;
            int z = big ? 2 : 1, inset = 20, pw = Root.Width - 2 * inset, ph = Root.Height - 2 * 12;
            var dim = Kit.Dim(Root.Full);   // behind the whole screen, the panel keeps to the safe area
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);   // a press outside the panel closes it
            var card = Kit.Notch(Root.Art, inset, 12, pw, ph, Frames.NotchBig, FrameStyle.Screen);   // nearly solid: the HUD behind it must not show through; the notched outline has its own bold corners
            card.raycastTarget = true;   // a press on the panel is not a press outside it
            var hatch = Kit.Rect("Hatching", card.transform, 10, 10, pw - 20, ph - 20).gameObject.AddComponent<Image>();   // fine diagonal lines behind the content of a big screen
            hatch.sprite = Frames.Hatch(); hatch.type = Image.Type.Tiled; hatch.color = Palette.A(Palette.Holo, .07f); hatch.raycastTarget = false;
            int bh = big ? tapMin : 24, bw = big ? 120 : 64, top = 10;
            string title = Open, icon = null;
            if (MenuPanel.Find(Open, out var entry)) { title = entry.Title; icon = entry.Id; }
            var tx = 16;
            if (icon != null) { Kit.Icon(card.transform, icon, 16 + 10 * z, top + bh / 2f, .85f * z); tx += 24 * z; }
            Kit.Text(card.transform, title, tx, top + (bh - 14) / 2f, Palette.Ink, 2, 0, TextLook.Glow);
            Kit.Rule(card.transform, 12, top + bh + 4, pw - 24, .25f);
            Kit.Button(card.transform, pw - 12 - bw, top, bw, bh, Open == "Fit" ? "Fly" : "Close", Close, z);   // the Fit screen's way out is back to flying (the user's design)
            float free = inset + tx + UiFont.WidthUnits(title, 2) + 8 * z, end = inset + pw - 12 - bw - 8 * z;
            slots.Header(new Rect(free, 12 + top, end - free, bh));   // where the warning lines stand while this screen is open (Core.View's TopLine)
            int header = top + bh + 8;
            Content = Kit.Rect("Content", card.transform, 12, header, pw - 24, ph - header - 12);
            var fill = slots.ScreenOf(Open);
            if (fill != null) { fill(Content, big); return; }
            float mid = Content.sizeDelta.x / 2f, cy = Content.sizeDelta.y / 2f;
            Kit.Text(Content, "Not built yet", mid, cy - 14 * z, Palette.Dim, 2, .5f);
            Kit.Text(Content, Voice(Open), mid, cy + 6 * z, Palette.Dim, z, .5f);
        }
    }
}
