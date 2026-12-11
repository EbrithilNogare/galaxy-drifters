using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A hexagon button (design/hud.js button): a plate with a label and/or an icon. <see cref="SetOn"/> lights it orange, the look of the
    /// chosen one. Make it with <see cref="Kit.Button"/>.</summary>
    public sealed class UiButton : MonoBehaviour
    {
        Image frame;
        PixelText label;
        int h;
        bool on;

        public Button Button { get; private set; }
        public bool On => on;

        public bool Interactable { get => Button.interactable; set => Button.interactable = value; }

        public void Init(Image frame, Button button, int w, int h, int size, string text)
        {
            this.frame = frame; Button = button; this.h = h;
            label = Kit.Text(transform, text, w / 2f, (h - 7 * size) / 2f, Palette.Menu, size, .5f);
        }

        public string Label { get => label.Text; set => label.Text = value; }

        public void SetOn(bool value)
        {
            on = value;
            frame.sprite = Frames.Plate(h, on ? FrameStyle.Accent : FrameStyle.Default);
            label.Color = on ? Palette.ChosenText : Palette.Menu;
        }
    }
}
