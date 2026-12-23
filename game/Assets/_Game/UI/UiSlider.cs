using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A number the player drags (docs/design-system.md → Parts): a slanted track that is lit up to the value, a hexagon to hold, the number right of it. The mouse or a finger takes it anywhere on the track; the arrow keys move the one
    /// touched last by a step. <see cref="Moving"/> tells every change while it moves, <see cref="Chosen"/> the value once it is let go. Make it with <see cref="Kit.Slider"/>.</summary>
    public sealed class UiSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        /// <summary>The hexagon is solid: the track must not show through it.</summary>
        static readonly FrameStyle Rest = new FrameStyle(Palette.Holo, Palette.Hex("#0b2a35"), Palette.Hex("#d4f5ff")), Held = new FrameStyle(Palette.Hex("#d4f5ff"), Palette.Hex("#1d6076"), Palette.White);
        static UiSlider last;   // the arrow keys are its

        public Action<int> Moving, Chosen;
        int from, to, step, value, slant, handleH;
        float track, half;
        bool held;
        Image fill, handle, glow;
        UiText number;
        Func<int, string> words;

        public int Value => value;
        public string Number => number.Text;

        /// <param name="w">All of it, the number included.</param>
        /// <param name="h">The part that takes a finger; the track and the hexagon are drawn in its middle.</param>
        internal void Init(int w, int h, int from, int to, int step, int value, float size, Func<int, string> words)
        {
            this.from = from; this.to = to; this.step = Mathf.Max(1, step); this.words = words ?? (v => v.ToString(System.Globalization.CultureInfo.InvariantCulture));
            handleH = Mathf.RoundToInt(20 * size); half = Frames.HexWidth(handleH) / 2f;
            int barH = Mathf.RoundToInt(7 * size), numbers = Mathf.Max(UiFont.WidthUnits(this.words(to), size), UiFont.WidthUnits(this.words(from), size)) + Mathf.RoundToInt(8 * size);
            slant = Mathf.RoundToInt(barH * .8f); track = w - numbers;
            var area = gameObject.AddComponent<Image>();   // the whole height takes the press
            area.color = Color.clear; area.canvasRenderer.cullTransparentMesh = false;
            Bar("Track", new FrameStyle(Palette.A(Palette.Holo, .4f), Palette.Hex("#03090de0"), Palette.A(Palette.Holo, .4f)), barH, h).rectTransform.sizeDelta = new Vector2(track, barH);
            fill = Bar("Fill", new FrameStyle(Palette.Holo, Palette.A(Palette.Holo, .8f), Color32.Lerp(Palette.Holo, Palette.White, .5f)), barH, h);
            handle = Kit.Rect("Handle", transform, 0, (h - handleH) / 2f, 2f * half, handleH).gameObject.AddComponent<Image>();
            handle.raycastTarget = false;
            glow = Kit.Rect("Glow", handle.transform, -5, -5, 2f * half + 10, handleH + 10).gameObject.AddComponent<Image>();
            glow.sprite = Frames.HexGlow(handleH, 5, Palette.Holo); glow.raycastTarget = false;
            number = Kit.Text(transform, "", w, (h - UiFont.Cap * size) / 2f, Palette.White, size, 1);
            this.value = Mathf.Clamp(value, from, to);
            Draw();
        }

        Image Bar(string name, FrameStyle style, int barH, int h)
        {
            var img = Kit.Rect(name, transform, 0, (h - barH) / 2f, 0, barH).gameObject.AddComponent<Image>();
            img.sprite = Frames.Slant(barH, slant, style); img.type = Image.Type.Sliced; img.raycastTarget = false;
            return img;
        }

        void Draw()
        {
            var x = half + (track - 2f * half) * (value - from) / Mathf.Max(1f, to - from);   // the hexagon stays on the track at both ends
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(x, 2 * slant + 4), fill.rectTransform.sizeDelta.y);
            fill.enabled = value > from;
            handle.rectTransform.anchoredPosition = new Vector2(x - half, handle.rectTransform.anchoredPosition.y);
            handle.sprite = Frames.Hex(handleH, held ? Held : Rest);
            glow.enabled = held;
            number.Text = words(value);
        }

        /// <summary>The value at that place of the track (units from its left end), to the next step.</summary>
        public int At(float x) => Mathf.Clamp(from + Mathf.RoundToInt((x - half) / Mathf.Max(1f, track - 2f * half) * (to - from) / step) * step, from, to);

        /// <summary>Shows a value nobody dragged; tells nobody.</summary>
        public void Show(int now) { if (held || now == value) return; value = Mathf.Clamp(now, from, to); Draw(); }

        /// <summary>Drags it there without letting go (the pointer does it; pictures and tests call it).</summary>
        public void Drag(int to)
        {
            last = this; held = true;
            var changed = to != value;
            value = Mathf.Clamp(to, from, this.to);
            Draw();
            if (changed) Moving?.Invoke(value);
        }

        public void LetGo()
        {
            if (!held) return;
            held = false; Draw();
            Chosen?.Invoke(value);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) => Follow(e);
        public void OnDrag(PointerEventData e) => Follow(e);
        public void OnPointerUp(PointerEventData e) => LetGo();
        void OnDisable() { LetGo(); if (last == this) last = null; }

        void Follow(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p)) Drag(At(p.x - ((RectTransform)transform).rect.xMin));
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (last != this || held || keys == null) return;
            var by = (keys.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            if (by != 0) { Drag(value + by * Mathf.Max(step, (to - from) / 20)); LetGo(); }   // a twentieth of the way: a key press can be heard
        }
    }
}
