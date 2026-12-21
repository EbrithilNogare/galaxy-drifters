using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Jump.View.Looks
{
    /// <summary>The canvas a jump look is shown on: one full-screen picture over everything (the flash's order), made when the first look shows and drawn again each frame without allocating.
    /// <see cref="Show"/> draws a look at a progress; <see cref="Hide"/> takes it away.</summary>
    public sealed class JumpLookHost
    {
        readonly UiRoot root;
        readonly RawImage image;
        JumpBuffer buffer;
        JumpFx fx;
        string name;
        Vector4 last = new Vector4(-1f, 0f, 0f, 0f);   // what the picture shows now: p, arrive, strength, heading

        public JumpLookHost(Transform parent, int order)
        {
            root = UiRoot.Create("Jump look", order, parent);
            var full = Kit.Rect("Look", root.Full, 0, 0, 0, 0);
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.sizeDelta = Vector2.zero;
            image = full.gameObject.AddComponent<RawImage>();
            image.enabled = false;
        }

        public UiRoot Root => root;
        public JumpFx Fx => fx;
        public JumpBuffer Buffer => buffer;
        public bool Showing => image.enabled;
        public bool Covered { get; private set; }

        /// <summary>Draws the look of that name at <paramref name="p"/> (and the arrival at <paramref name="arrive"/> above 0); false when the game has no such look. <paramref name="block"/>: the picture takes the presses.</summary>
        public bool Show(string look, float p, float arrive, float strength, bool block, float heading = 0f)
        {
            if (fx == null || name != look)
            {
                fx = JumpLooks.Make(look); name = look; last = new Vector4(-1f, 0f, 0f, 0f);
                if (fx == null) { Hide(); return false; }
            }
            var width = JumpBuffer.WidthFor(Mathf.Max(1, root.FullWidth), Mathf.Max(1, root.FullHeight));
            if (buffer == null || buffer.W != width)
            {
                if (buffer != null) Destroy(buffer.Texture);
                buffer = new JumpBuffer(width); last = new Vector4(-1f, 0f, 0f, 0f);
                image.texture = buffer.Texture;
            }
            fx.Heading = heading;
            Covered = fx.Cover(p);
            image.raycastTarget = block;
            var shown = p > 0f;
            if (shown != image.enabled) image.enabled = shown;
            var key = new Vector4(p, arrive, strength, heading);
            if (!shown || key == last) return true;
            last = key;
            fx.Draw(buffer, p, arrive, strength);
            buffer.Upload();
            return true;
        }

        public void Hide()
        {
            image.enabled = false; Covered = false; last = new Vector4(-1f, 0f, 0f, 0f);
        }

        public void Dispose()
        {
            if (buffer != null) Destroy(buffer.Texture);
            buffer = null;
        }

        static void Destroy(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
