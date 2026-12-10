using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The viewer's screen: a transparent gesture surface over the whole screen, a scrolling list of every model on the left
    /// (grouped by folder), a Back button, and a line with the model's name and size. Plain stand-in for the UI kit (task ui-kit).</summary>
    public sealed class ViewerUi
    {
        const int PanelWidth = 112, Margin = 6, ItemWidth = 96;

        public readonly ViewerGestures Gestures;
        readonly Canvas canvas;
        readonly RectTransform panel;
        readonly Text info;
        readonly List<Button> items = new();
        int selected = -1;

        public ViewerUi(ModelCatalog catalog, Action<int> pick, Action back)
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

        void Paint(int index, bool on)
        {
            var img = items[index].GetComponent<Image>();
            img.sprite = PixelFrames.Plate(ItemWidth, DebugUi.Touch, on);
            items[index].GetComponentInChildren<Text>().color = on ? DebugUi.Accent : DebugUi.Text;
        }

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
