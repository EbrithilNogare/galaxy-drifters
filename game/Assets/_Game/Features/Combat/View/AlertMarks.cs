using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>What the fight tells without a click (docs/design/07-ui-controls.md → Fighting): over every enemy that is Alert (it has seen you in a hostile zone and is about to attack: the Sim's <c>Fighter.Alert</c>)
    /// a small pill with "!" in the hostile marker colour, blinking; and, for a few seconds after a press on Fire was refused, the line "Weapons locked: station safe zone" at the top (the rim's pill style).
    /// Both are the GUI's own <see cref="Kit.Banner"/> on a canvas of their own; the pills are pooled, so a frame allocates nothing once the pool is big enough.</summary>
    public sealed class AlertMarks
    {
        public const string LockedText = "Weapons locked: station safe zone", AlertText = "!";
        const int LockedTop = 64;   // under the rim's warning (top 40), which never shows at a station

        readonly UiRoot root;
        readonly Color32 colour;
        readonly List<(RectTransform holder, CanvasGroup blink)> pool = new List<(RectTransform, CanvasGroup)>();
        readonly RectTransform locked;
        int used, builtWidth = -1;
        bool builtBig;

        AlertMarks(UiRoot root, Color32 colour, RectTransform locked) { this.root = root; this.colour = colour; this.locked = locked; }

        /// <summary>Alert marks shown this frame (the tests read it).</summary>
        public int Shown => used;
        public bool LockedShown => locked.gameObject.activeSelf && locked.childCount > 0;
        /// <summary>Where mark <paramref name="i"/> stands on the whole screen, art units from the top-left corner (y down), for the tests.</summary>
        public Vector2 MarkAt(int i) => new Vector2(pool[i].holder.anchoredPosition.x, -pool[i].holder.anchoredPosition.y);

        public static AlertMarks Create(Color32 colour)
        {
            var root = UiRoot.Create("Alert HUD", 9);
            var locked = Kit.Rect("Weapons locked", root.Art, 0, 0, 0, 0);
            locked.gameObject.SetActive(false);
            return new AlertMarks(root, colour, locked);
        }

        public void Begin()
        {
            used = 0;
            if (root.Width == builtWidth && root.Big == builtBig) return;   // a new size: the pills are made again in it
            builtWidth = root.Width; builtBig = root.Big;
            foreach (var p in pool) Kill(p.holder.gameObject);
            pool.Clear();
            for (int i = locked.childCount - 1; i >= 0; i--) Kill(locked.GetChild(i).gameObject);
            Kit.Banner(locked, LockedText, root.Width / 2f, LockedTop, Palette.Amber, root.Big ? 2 : 1);
        }

        /// <summary>The "!" over a ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells; <paramref name="clock"/> (seconds) blinks it <paramref name="hz"/> times a second.</summary>
        public void Show(Vector3 at, float radius, Camera camera, float clock, float hz)
        {
            var top = camera.WorldToViewportPoint(at + new Vector3(0f, 0f, radius));   // the viewport, so a picture of another size than the screen places it right too
            if (top.z <= 0f) return;
            if (used == pool.Count) pool.Add(Make());
            var (holder, blink) = pool[used++];
            holder.gameObject.SetActive(true);
            holder.anchoredPosition = new Vector2(Pixel.Round(top.x * root.FullWidth), -(Pixel.Round((1f - top.y) * root.FullHeight) - (root.Big ? 56 : 30)));   // the pill's top a little above the ship
            blink.alpha = hz > 0f && Mathf.Repeat(clock * hz, 1f) > 0.5f ? 0.35f : 1f;
        }

        (RectTransform, CanvasGroup) Make()
        {
            var holder = Kit.Rect("Alert", root.Full, 0, 0, 0, 0);   // the whole screen, not the safe area: it follows a ship
            var blink = holder.gameObject.AddComponent<CanvasGroup>();
            blink.blocksRaycasts = false; blink.interactable = false;
            Kit.Banner(holder, AlertText, 0f, 0f, colour, root.Big ? 4 : 2);   // twice the line's size: one glyph must read at a glance
            return (holder, blink);
        }

        /// <param name="lockedLine">Whether the "Weapons locked" line shows this frame.</param>
        public void End(bool lockedLine)
        {
            for (int i = used; i < pool.Count; i++) if (pool[i].holder.gameObject.activeSelf) pool[i].holder.gameObject.SetActive(false);
            if (locked.gameObject.activeSelf != lockedLine) locked.gameObject.SetActive(lockedLine);
        }

        /// <summary>Draws the canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        static void Kill(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
