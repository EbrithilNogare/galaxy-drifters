using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A key (docs/design-system.md → Parts): glass with a thin edge, a label and/or an icon. <see cref="SetOn"/> lights it (the open screen, the chosen tab), with a soft
    /// light round it; <see cref="SetDocked"/> gives it the amber of the station's own screens. Make it with <see cref="Kit.Button"/>.</summary>
    public sealed class UiButton : MonoBehaviour
    {
        public const int Radius = 4, Reach = 4, Cut = 5;   // Cut: the two cut corners of a key (a square key is not rounded)
        Image frame, glow, icon;
        UiText label;
        bool on, docked;
        int hex;   // a hexagon key this high (the HUD's menu), 0 = a square key with two cut corners

        /// <summary>A key was pressed, any key of the GUI (the Sound feature answers it).</summary>
        public static event System.Action Pressed;

        public Button Button { get; private set; }
        public bool On => on;

        public bool Interactable
        {
            get => Button.interactable;
            set { Button.interactable = value; Paint(); }
        }

        public void Init(Image frame, Button button, int w, int h, float size, string text, string iconId, float iconScale, int hex = 0)
        {
            this.frame = frame; Button = button; this.hex = hex;
            button.onClick.AddListener(() => Pressed?.Invoke());
            glow = Kit.Rect("Glow", transform, -Reach, -Reach, w + 2 * Reach, h + 2 * Reach).gameObject.AddComponent<Image>();
            if (hex > 0) { glow.sprite = Frames.HexGlow(hex, Reach, Palette.A(Palette.White, .5f)); glow.rectTransform.sizeDelta = new Vector2(Frames.HexWidth(hex) + 2 * Reach, hex + 2 * Reach); }
            else { glow.sprite = Frames.CutGlow(Cut, Reach, Palette.A(Palette.White, .5f)); glow.type = Image.Type.Sliced; }
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            glow.enabled = false;
            var both = iconId != null && !string.IsNullOrEmpty(text);
            if (!string.IsNullOrEmpty(text)) size = Mathf.Min(size, (w - (hex > 0 ? w * .3f : 6)) / Mathf.Max(1f, UiFont.Width(text, 1)));   // a hexagon narrows toward its points   // a long word in a narrow key gets smaller, never wider than the key
            if (iconId != null)
            {
                var k = iconScale * (both ? .8f : 1f);
                icon = Kit.Icon(transform, iconId, w / 2f, both ? h / 2f - UiFont.Cap * size * .5f - 1 : h / 2f, k);
            }
            float ty = both ? h - UiFont.Cap * size - Mathf.Max(3, h * (hex > 0 ? .26f : .12f)) : (h - UiFont.Cap * size) / 2f;
            label = Kit.Text(transform, text, w / 2f, ty, Palette.Menu, size, .5f);
            Paint();
        }

        public string Label { get => label.Text; set => label.Text = value; }

        public void SetOn(bool value) { on = value; Paint(); }

        /// <summary>The amber of a key that only exists while docked (Trade, Garage).</summary>
        public void SetDocked(bool value) { docked = value; Paint(); }

        void Paint()
        {
            if (!frame) return;
            var style = on ? (docked ? FrameStyle.DockedLit : FrameStyle.Lit) : docked ? FrameStyle.Docked : FrameStyle.Key;
            frame.sprite = hex > 0 ? Frames.Hex(hex, style) : Frames.Cut(Cut, style);
            var ink = docked ? Palette.AmberInk : on ? Palette.White : Palette.Menu;
            if (!Interactable) ink = Palette.A(Palette.Dim, .7f);
            label.Color = ink;
            if (icon) icon.color = docked ? Palette.AmberInk : on ? Palette.White : Palette.Ink;
            glow.enabled = on;
            glow.color = docked ? Palette.Amber : Palette.Holo;
        }
    }
}
