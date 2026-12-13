using System;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>A press on a part of the map that is not a key of the kit (a star, a galaxy). The end of a drag of the Universe canvas that began on it is no press.</summary>
    sealed class MapClick : MonoBehaviour, IPointerClickHandler
    {
        public Action Do;

        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Do?.Invoke(); }
    }

    /// <summary>The little drawing helpers of the map screen: everything is placed by its middle, in GUI units from the top-left of its parent.</summary>
    public sealed partial class MapScreen
    {
        static RectTransform Centered(string name, Transform parent, float cx, float cy, float w, float h) => Kit.Rect(name, parent, cx - w / 2f, cy - h / 2f, w, h);

        static Image Dot(Transform parent, float cx, float cy, float size, Color32 colour)
        {
            var img = Centered("Dot", parent, cx, cy, size, size).gameObject.AddComponent<Image>();
            img.sprite = Frames.Disc(); img.color = colour; img.raycastTarget = false;
            return img;
        }

        static Image Halo(Transform parent, float cx, float cy, float size, Color32 colour)
        {
            var img = Centered("Halo", parent, cx, cy, size, size).gameObject.AddComponent<Image>();
            img.sprite = MapArt.Soft(); img.color = colour; img.raycastTarget = false;
            return img;
        }

        /// <summary>A ring <paramref name="w"/> by <paramref name="h"/> (an ellipse when they differ), its line <paramref name="line"/> of the radius thick.</summary>
        static Image Ring(Transform parent, float cx, float cy, float w, float h, float line, Color32 colour)
        {
            var img = Centered("Ring", parent, cx, cy, w, h).gameObject.AddComponent<Image>();
            img.sprite = Frames.Ring(line); img.color = colour; img.raycastTarget = false;
            return img;
        }

        /// <summary>Makes a ring beat: it grows and shrinks round its middle (<see cref="Tick"/>).</summary>
        void Pulse(Image ring, float size)
        {
            var rt = ring.rectTransform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition += new Vector2(size / 2f, -size / 2f);
            pulses.Add((rt, size));
        }

        /// <summary>An invisible square that catches a press; at least <see cref="tapMin"/> units across on a phone.</summary>
        Image Hit(Transform parent, float cx, float cy, float size, Action press)
        {
            size = Mathf.Max(size, big ? tapMin : 24);
            var img = Centered("Hit", parent, cx, cy, size, size).gameObject.AddComponent<Image>();
            img.color = new Color32(0, 0, 0, 0); img.raycastTarget = true;
            img.gameObject.AddComponent<MapClick>().Do = press;
            return img;
        }

        UiText Say(Transform parent, string text, float x, float y, Color32 colour, float size = 0f, float align = 0f) => Kit.Text(parent, text, x, y, colour, size <= 0f ? ts : size, align);

        /// <summary>The words of a text in lines no wider than <paramref name="width"/> units at <paramref name="size"/>.</summary>
        static System.Collections.Generic.List<string> Wrap(string text, float width, float size)
        {
            var lines = new System.Collections.Generic.List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && UiFont.Width(next, size) > width) { lines.Add(line); next = word; }
                line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>Writes a wrapped paragraph; returns the y under it.</summary>
        float Paragraph(Transform parent, string text, float x, float y, float width, Color32 colour, float size = 0f)
        {
            size = size <= 0f ? ts : size;
            foreach (var line in Wrap(text, width, size))
            {
                Kit.Text(parent, line, x, y, colour, size);
                y += UiFont.Cap * size + 5f * size;
            }
            return y;
        }
    }
}
