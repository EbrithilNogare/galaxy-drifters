using System;
using System.Collections.Generic;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The icons of the three map levels, drawn like the GUI's own (docs/design-system.md → Icon: 24-unit grid, 2-unit lines with round ends, at most one filled detail, white and tinted by the Image; <see cref="Icons"/>):
    /// System, a star with one orbit and its planet; Galaxy, two arms curling out of a bright middle; Universe, four small galaxies. They belong to the Map, so they live in its folder.</summary>
    static class MapIcons
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static VectorLayer[] Source(string id)
        {
            var w = new Color32(255, 255, 255, 255);
            VectorLayer S(string d) => new VectorLayer(d, w, 2f);
            VectorLayer F(string d) => new VectorLayer(d, w);
            return id switch
            {
                "System" => new[] { S("M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0"), F("M14.6 12a2.6 2.6 0 1 1-5.2 0a2.6 2.6 0 1 1 5.2 0M20.6 6.4a2 2 0 1 1-4 0a2 2 0 1 1 4 0") },
                "Galaxy" => new[] { S("M12 12C14.2 10.4 17 11.6 17 14.4C17 17.2 13.4 19.6 9.8 18.8C6.2 18 3.6 13.4 5.6 8.8C7.6 4.2 12.6 3.2 17.6 5.4M12 12C9.8 13.6 7 12.4 7 9.6C7 6.8 10.6 4.4 14.2 5.2C17.8 6 20.4 10.6 18.4 15.2C16.4 19.8 11.4 20.8 6.4 18.6"), F("M13.8 12a1.8 1.8 0 1 1-3.6 0a1.8 1.8 0 1 1 3.6 0") },
                "Universe" => new[] { S("M2.5 7.5a4 2.2-20 1 0 8 0a4 2.2-20 1 0-8 0M13.5 6a4 2.2 20 1 0 8 0a4 2.2 20 1 0-8 0M2.5 17.5a4 2.2 20 1 0 8 0a4 2.2 20 1 0-8 0M13.5 16.5a4 2.2-20 1 0 8 0a4 2.2-20 1 0-8 0") },
                _ => throw new ArgumentException($"no map icon {id}"),
            };
        }

        public static Sprite Sprite(string id)
        {
            if (Cache.TryGetValue(id, out var cached) && cached) return cached;
            return Cache[id] = Frames.Make(VectorArt.Render(Icons.Texels, Source(id)), Icons.Texels, Icons.Texels, Vector4.zero);
        }

        /// <summary>The icon centred on (<paramref name="cx"/>, <paramref name="cy"/>), <paramref name="k"/> × 24 units across.</summary>
        public static Image Image(Transform parent, string id, float cx, float cy, float k)
        {
            var size = Icons.Size * k;
            var img = Kit.Rect("Icon " + id, parent, cx - size / 2f, cy - size / 2f, size, size).gameObject.AddComponent<Image>();
            img.sprite = Sprite(id); img.raycastTarget = false;
            return img;
        }
    }

    /// <summary>The name of an icon key: it shows beside the key while the pointer is over it (desktop) or after a long press (a phone, where a long press only names and does not press). A short press does the key's job.</summary>
    sealed class MapKeyName : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        const float LongPress = .45f;

        Transform parent;
        string words;
        Vector2 rightMiddle;
        float size, downAt = -1f;
        bool named;
        Action press;
        Image label;

        /// <param name="rightMiddle">Where the name's right edge and middle go, in units of <paramref name="parent"/> (left of the key).</param>
        public void Init(Transform parent, string words, Vector2 rightMiddle, float size, Action press)
        {
            this.parent = parent; this.words = words; this.rightMiddle = rightMiddle; this.size = size; this.press = press;
        }

        /// <summary>Shows or hides the name.</summary>
        public void Name(bool show)
        {
            if (show && !label)
            {
                var w = UiFont.WidthUnits(words, size) + Mathf.RoundToInt(14 * size);
                var h = UiFont.Cap * size + 8 * size;
                label = Kit.Banner(parent, words, rightMiddle.x - w / 2f, rightMiddle.y - h / 2f, Palette.Ink, size);
                label.raycastTarget = false;
                label.name = "Name " + words;
            }
            if (label) label.gameObject.SetActive(show);
        }

        public bool Named => label && label.gameObject.activeSelf;

        public void OnPointerEnter(PointerEventData e) => Name(true);

        public void OnPointerExit(PointerEventData e) { Name(false); downAt = -1f; }

        public void OnPointerDown(PointerEventData e) { downAt = Time.unscaledTime; named = false; }

        public void OnPointerUp(PointerEventData e) => downAt = -1f;

        public void OnPointerClick(PointerEventData e)
        {
            if (named) { named = false; return; }   // the long press named the key: it does not press it
            press?.Invoke();
        }

        void Update()
        {
            if (downAt < 0f || Time.unscaledTime - downAt < LongPress) return;
            downAt = -1f; named = true;
            Name(true);
        }
    }
}
