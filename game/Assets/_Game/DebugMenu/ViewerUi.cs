using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The viewer's screen: a transparent gesture surface over the whole screen, a scrolling list of every model on the left
    /// (grouped by folder), a Back button, an Outside / Inside switch, and a line with the model's name and size. Plain stand-in for the UI kit (task ui-kit).</summary>
    public sealed class ViewerUi
    {
        const int PanelWidth = 112, Margin = 6, ItemWidth = 96, SideWidth = 56;

        public readonly ViewerGestures Gestures;
        Button outside, inside;
        readonly Canvas canvas;
        readonly RectTransform panel;
        readonly Text info;
        readonly List<Button> items = new();
        int selected = -1;

        public ViewerUi(ModelCatalog catalog, Action<int> pick, Action back, Action<Side> side)
        {
            canvas = DebugUi.NewCanvas("ViewerCanvas", 0);
            var surface = DebugUi.Rect("Gestures", canvas.transform).gameObject.AddComponent<Image>(); // clear, but it catches the pointer
            DebugUi.Stretch(surface.rectTransform);
            surface.color = Color.clear;
            Gestures = surface.gameObject.AddComponent<ViewerGestures>();

            var box = DebugUi.Panel(canvas.transform, "List panel");
            panel = box.rectTransform;
            DebugUi.Anchor(panel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(PanelWidth, 0), Vector2.zero);
            panel.anchorMax = new Vector2(0, 1); panel.sizeDelta = new Vector2(PanelWidth, 0); // full height, fixed width

            var backButton = DebugUi.Plate(panel, "Back", 48, () => back());
            DebugUi.Anchor((RectTransform)backButton.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, DebugUi.Touch), new Vector2(Margin, -Margin));
            BuildList(catalog, pick);
            BuildSide(side);

            info = DebugUi.Label(canvas.transform, "", DebugUi.White, TextAnchor.LowerCenter, 10);
            var rt = info.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(PanelWidth, Margin); rt.offsetMax = new Vector2(0, Margin + 14);
        }

        /// <summary>How much of the screen's width the list covers (0..1): the model is framed in the rest.</summary>
        public float CoveredFraction => Screen.width > 0 ? panel.rect.width * canvas.scaleFactor / Screen.width : 0f;

        public void SetInfo(string text) => info.text = text.ToUpperInvariant();

        public void Select(int index)
        {
            if (selected >= 0) Paint(selected, false);
            selected = index;
            Paint(index, true);
        }

        void Paint(int index, bool on) => Paint(items[index], ItemWidth, on);

        static void Paint(Button button, int width, bool on)
        {
            button.GetComponent<Image>().sprite = PixelFrames.Plate(width, DebugUi.Touch, on);
            button.GetComponentInChildren<Text>().color = on ? DebugUi.Accent : DebugUi.Text;
        }

        /// <summary>Outside / Inside, top right of the free part of the screen; the one on show is lit.</summary>
        void BuildSide(Action<Side> pick)
        {
            var row = DebugUi.Rect("Side", canvas.transform);
            DebugUi.Anchor(row, Vector2.one, Vector2.one, new Vector2(0, DebugUi.Touch), new Vector2(-Margin, -Margin));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperRight; layout.spacing = 2;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            outside = DebugUi.Plate(row, "Outside", SideWidth, () => pick(Side.Outside));
            inside = DebugUi.Plate(row, "Inside", SideWidth, () => pick(Side.Inside));
            SetSide(Side.Outside);
        }

        public void SetSide(Side side)
        {
            Paint(outside, SideWidth, side == Side.Outside);
            Paint(inside, SideWidth, side == Side.Inside);
        }

        /// <summary>A model with no decks (a station, an alien) has no inside to show: the Inside button is off.</summary>
        public void SetInside(bool available) => inside.interactable = available;

        void BuildList(ModelCatalog catalog, Action<int> pick)
        {
            var viewport = DebugUi.Rect("Viewport", panel);
            DebugUi.Anchor(viewport, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, Vector2.zero);
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(Margin, Margin);
            viewport.offsetMax = new Vector2(-Margin, -(Margin * 2 + DebugUi.Touch));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear; // lets a drag on the gaps scroll

            var content = DebugUi.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2; layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.scrollSensitivity = 12; scroll.movementType = ScrollRect.MovementType.Clamped;

            string group = null;
            var entries = catalog.entries;
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].group != group)
                {
                    group = entries[i].group;
                    var head = DebugUi.Label(content, group, DebugUi.Title, TextAnchor.LowerLeft);
                    var le = head.gameObject.AddComponent<LayoutElement>();
                    le.preferredHeight = 14; le.preferredWidth = ItemWidth;
                }
                var index = i;
                items.Add(DebugUi.Plate(content, entries[i].name, ItemWidth, () => pick(index)));
            }
        }
    }
}
