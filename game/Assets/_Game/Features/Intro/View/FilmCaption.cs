using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Intro.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Intro.View
{
    /// <summary>What lies over the film, in the look of a safety film: the picture above a dark strip with a hazard stripe, Earth's Mining Office and the shot's number, the shot's one sentence, "Tap to skip" in the corner,
    /// and the stamp. The whole screen catches presses, so none reaches the game under it. The words stand in the safe area.</summary>
    sealed class FilmCaption
    {
        public const string Office = "Earth's Mining Office", Kind = "Safety film", Hint = "Tap to skip";
        const int Stripe = 4, Pad = 8, Gap = 9, Row = 22, Edge = 16, StampSize = 4;
        static readonly Color32 Black = new Color32(4, 6, 11, 255), Strip = new Color32(10, 15, 24, 255), Ink = new Color32(255, 92, 60, 255);

        readonly UiRoot root;
        readonly List<Object> textures = new List<Object>();
        RectTransform words, stamp;
        CanvasGroup stampFade;

        public FilmCaption(UiRoot root) => this.root = root;

        /// <summary>The size of a small word: larger on a phone.</summary>
        int Small => root.Big ? 2 : 1;

        /// <summary>How many letters of the sentence fit a row.</summary>
        int Letters => Mathf.Max(16, (root.Width - 2 * Edge) / (UiFont.Advance * 2));

        /// <summary>The height of the strip under the picture (the safe area's inset with it): as tall as the longest sentence needs, so the picture never moves between shots.</summary>
        public int StripHeight(IReadOnlyList<FilmShot> shots)
        {
            var rows = 1;
            foreach (var shot in shots) rows = Mathf.Max(rows, UiWords.WrapChars(shot.Line, Letters).Count);
            return root.InsetBottom + Stripe + Pad + UiFont.Cap * Small + Gap + rows * Row;
        }

        /// <summary>Makes the parts that stay through the film (again after the screen changed shape).</summary>
        public void Layout(Texture picture, int stripHeight)
        {
            Clear();
            var full = root.Full;
            var high = root.FullHeight - stripHeight;
            var back = Fill(full, "Backdrop", 0, 0, root.FullWidth + 1, root.FullHeight + 1, Black);
            back.raycastTarget = true;
            Raw(full, "Picture", root.FullWidth, high, picture);
            Raw(full, "Vignette", root.FullWidth, high, Vignette());
            Fill(full, "Strip", 0, high, root.FullWidth + 1, stripHeight + 1, Strip);
            var hazard = Fill(full, "Hazard", 0, high, root.FullWidth + 1, Stripe, Color.white);
            hazard.sprite = Hazard();
            hazard.type = Image.Type.Tiled;

            words = Kit.Rect("Words", root.Art, 0, 0, 0, 0);
            var s = Small;
            int w = UiFont.WidthUnits(Hint, s) + 16 * s, h = UiFont.Cap * s + 6 * s;
            var pill = Kit.Card(root.Art, root.Width - w - Pad, Pad, w, h, 4, FrameStyle.Glass);
            pill.name = "Skip hint";
            Kit.Text(pill.transform, Hint, w / 2f, (h - UiFont.Cap * s) / 2f, Palette.Text, s, .5f);
        }

        /// <summary>The words of a shot: the office and the number over its sentence; a stamp waits its moment.</summary>
        public void Words(FilmShot shot, int index, int count, int stripHeight)
        {
            Empty(words);
            var s = Small;
            var top = root.FullHeight - stripHeight - root.InsetTop;   // the strip's top, in the safe area
            var head = top + Stripe + Pad;
            Kit.Text(words, Office, Edge, head, Palette.Amber, s);
            var number = index + 1 + " / " + count;
            var kindAt = Edge + UiFont.WidthUnits(Office, s) + 8 * s;
            if (kindAt + UiFont.WidthUnits(Kind, s) + 8 * s < root.Width - Edge - UiFont.WidthUnits(number, s)) Kit.Text(words, Kind, kindAt, head, Palette.Dim, s);   // a small screen says the office alone
            Kit.Text(words, number, root.Width - Edge, head, Palette.White, s, 1f);
            var rows = UiWords.WrapChars(shot.Line, Letters);
            for (var i = 0; i < rows.Count; i++) Kit.Text(words, rows[i], root.Width / 2f, head + UiFont.Cap * s + Gap + i * Row, Palette.White, 2, .5f);
            stamp = null;
            if (shot.Stamp != null) MakeStamp(shot.Stamp, root.Width * .24f, top * .3f);
        }

        /// <summary>The stamp comes down on the picture at its time: from big to its place in a blink, then a small give.</summary>
        public void Stamp(float since)
        {
            if (!stamp) return;
            var on = since >= 0f;
            stamp.gameObject.SetActive(on);
            if (!on) return;
            var fall = Mathf.Clamp01(since / .16f);
            var give = .05f * Mathf.Sin(Mathf.Clamp01((since - .16f) / .14f) * Mathf.PI);
            stamp.localScale = Vector3.one * (Mathf.Lerp(2.2f, 1f, fall * fall) - give);
            stampFade.alpha = fall;
        }

        void MakeStamp(string text, float cx, float cy)
        {
            int w = UiFont.WidthUnits(text, StampSize) + 36, h = UiFont.Cap * StampSize + 24;
            stamp = Kit.Rect("Stamp", words, 0, 0, w, h);
            stamp.pivot = new Vector2(.5f, .5f);
            stamp.anchoredPosition = new Vector2(Mathf.Max(cx, w / 2f + Pad), -cy);
            stamp.localRotation = Quaternion.Euler(0f, 0f, 9f);
            stampFade = stamp.gameObject.AddComponent<CanvasGroup>();
            Fill(stamp, "Ink bed", 0, 0, w, h, new Color32(4, 6, 11, 150));
            Frame(stamp, 0, w, h, 3);
            Frame(stamp, 5, w, h, 1);
            Kit.Text(stamp, text, w / 2f, (h - UiFont.Cap * StampSize) / 2f, Ink, StampSize, .5f);
            stamp.gameObject.SetActive(false);
        }

        static void Frame(RectTransform into, int inset, int w, int h, int thick)
        {
            Fill(into, "Edge", inset, inset, w - 2 * inset, thick, Ink);
            Fill(into, "Edge", inset, h - inset - thick, w - 2 * inset, thick, Ink);
            Fill(into, "Edge", inset, inset, thick, h - 2 * inset, Ink);
            Fill(into, "Edge", w - inset - thick, inset, thick, h - 2 * inset, Ink);
        }

        static Image Fill(Transform into, string name, float x, float y, float w, float h, Color32 colour)
        {
            var image = Kit.Rect(name, into, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        static void Raw(Transform into, string name, float w, float h, Texture texture)
        {
            var raw = Kit.Rect(name, into, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
        }

        /// <summary>Amber and black slanted stripes, 8 units a pair, 4 texels a unit like the kit's sprites.</summary>
        Sprite Hazard()
        {
            const int n = 32;
            var texture = Keep(new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear });
            var pixels = new Color32[n * n];
            Color32 amber = Palette.Amber, dark = new Color32(20, 16, 10, 255);
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++) pixels[y * n + x] = (x + y) % n < n / 2 ? amber : dark;
            texture.SetPixels32(pixels);
            texture.Apply();
            return Keep(Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 400f, 0, SpriteMeshType.FullRect));
        }

        /// <summary>A soft darkening toward the picture's corners, so the eye stays in the middle and the hint reads.</summary>
        Texture2D Vignette()
        {
            const int w = 64, h = 36;
            var texture = Keep(new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear });
            var pixels = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w * 2f - 1f, v = (y + .5f) / h * 2f - 1f;
                    var dark = Mathf.Clamp01((Mathf.Sqrt(u * u + v * v) - .7f) / .7f);
                    pixels[y * w + x] = new Color32(2, 3, 6, (byte)(200 * dark * dark));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        T Keep<T>(T o) where T : Object { textures.Add(o); return o; }

        static void Empty(RectTransform holder)
        {
            for (var i = holder.childCount - 1; i >= 0; i--)
            {
                var child = holder.GetChild(i).gameObject;
                child.SetActive(false);
                ModelTint.Remove(child);
            }
        }

        /// <summary>Lets go of the textures made here (the parts go with their canvas).</summary>
        public void Release()
        {
            foreach (var o in textures) ModelTint.Remove(o);
            textures.Clear();
            words = stamp = null;
        }

        void Clear()
        {
            Empty(root.Full);
            Empty(root.Art);
            Release();
        }
    }
}
