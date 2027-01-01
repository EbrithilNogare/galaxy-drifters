using System;
using GD.Features.Keys.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Keys.View
{
    /// <summary>One hexagon of the <see cref="KeyBar"/>: its line icon, the charges at the bottom right, on a desktop its digit on a tab at the top point. The chosen shot is lit; the dark part from the top down is what is left of its rest; a light
    /// that runs round the edge is what is left of its work.</summary>
    public sealed class BarKey : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>How far the digit's tab stands over the key.</summary>
        public const int Tab = 6;

        KeyBar bar;
        UiButton button;
        Image veil, runs;
        UiText count, digit;
        int counted = -1, numbered = -1;
        float grabbed;

        public FightKey Key { get; private set; }
        public UiButton Button => button;
        /// <summary>What is moved; its middle is <see cref="At"/>, in the screen's units from the top left.</summary>
        public RectTransform Frame { get; private set; }
        public Vector2 At { get; private set; }
        /// <summary>What it says (the tests).</summary>
        public string Charges => count.Text;
        public string Digit => digit ? digit.Text : null;
        public float Dark => veil.fillAmount;
        public float Light => runs.fillAmount;

        public static string IconOf(FightKey key) => "Key " + key.Id;

        internal static BarKey Make(KeyBar bar, Transform parent, FightKey key, int index, Vector2 at, int high, int wide, Action<FightKey> press)
        {
            var big = high >= 56 && parent.GetComponentInParent<UiRoot>().Big;
            var frame = Kit.Rect("Key " + key.Id, parent, 0f, 0f, wide, high);
            frame.pivot = new Vector2(.5f, .5f);
            var b = Kit.HexButton(frame, 0f, 0f, high, "", () => press(key), 1f, IconOf(key), high * .46f / Icons.Size);
            var self = b.gameObject.AddComponent<BarKey>();
            self.bar = bar; self.button = b; self.Key = key; self.Frame = frame;
            self.veil = Layer("Rest", Frames.Hex(high, new FrameStyle(default, Palette.Hex("#01060ad0"), default)), Color.white);
            self.veil.transform.SetParent(b.transform, false); self.veil.transform.SetSiblingIndex(1);   // over the glass, under the icon
            self.veil.type = Image.Type.Filled; self.veil.fillMethod = Image.FillMethod.Vertical; self.veil.fillOrigin = (int)Image.OriginVertical.Top; self.veil.fillAmount = 0f;
            self.runs = Layer("Works", Frames.HexRing(high, big ? 4f : 3f), Palette.Holo);
            self.runs.type = Image.Type.Filled; self.runs.fillMethod = Image.FillMethod.Radial360; self.runs.fillOrigin = (int)Image.Origin360.Top; self.runs.fillClockwise = false; self.runs.fillAmount = 0f;
            var size = big ? 1.6f : 1.2f;
            self.count = Kit.Text(frame, "", wide * .93f, high * .9f - UiFont.Cap * size, Palette.White, size, 1f, TextLook.Rim);
            if (!big)
            {
                var tab = Kit.Cut(frame, wide / 2f - 7f, -Tab, 14f, 12f, 3, new FrameStyle(Palette.A(Palette.Holo, .5f), Palette.Hex("#071822ff")));
                self.digit = Kit.Text(tab.transform, "", 7f, 2.7f, Palette.Label, .95f, .5f);
            }
            self.Put(at);
            self.Number(index + 1);
            return self;

            Image Layer(string name, Sprite sprite, Color colour)
            {
                var img = Kit.Rect(name, frame, 0f, 0f, wide, high).gameObject.AddComponent<Image>();
                img.sprite = sprite; img.color = colour; img.raycastTarget = false;
                return img;
            }
        }

        /// <summary>What the Sim says of it this frame.</summary>
        internal void Set(int charges, float rest, float left, bool chosen)
        {
            if (charges != counted) { counted = charges; count.Text = Key.Free ? "" : charges.ToString(); }
            if (veil.fillAmount != rest) veil.fillAmount = rest;
            if (runs.fillAmount != left) runs.fillAmount = left;
            if (button.On != chosen) button.SetOn(chosen);
        }

        internal void Put(Vector2 at) { if (at == At) return; At = at; Frame.anchoredPosition = new Vector2(at.x, -at.y); }

        internal void Number(int n) { if (!digit || n == numbered) return; numbered = n; digit.Text = n.ToString(); }

        /// <summary>In hand: amber, tilted, over the others.</summary>
        internal void Lift(bool up)
        {
            button.SetDocked(up);
            Frame.localRotation = Quaternion.Euler(0f, 0f, up ? 3f : 0f);
            if (up) Frame.SetAsLastSibling();
        }

        // ---- the pointer, a finger or the mouse; the lock decides

        public void OnBeginDrag(PointerEventData e)
        {
            if (!Local(e.pressPosition, e, out var x) || !bar.Grab(this)) return;
            grabbed = At.x - x;
            e.eligibleForClick = false;   // letting go is no press
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e) { if (bar.Held == this && Local(e.position, e, out var x)) bar.Drag(x + grabbed); }

        public void OnEndDrag(PointerEventData e) { if (bar.Held == this) bar.Drop(); }

        bool Local(Vector2 screen, PointerEventData e, out float x)
        {
            var art = (RectTransform)Frame.parent;
            var ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(art, screen, e.pressEventCamera, out var at);
            x = at.x - art.rect.xMin;
            return ok;
        }
    }
}
