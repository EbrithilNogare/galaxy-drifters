using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The viewer's screen, built from the UI kit: a transparent gesture surface over the whole screen, a scrolling list of every model on the left
    /// (grouped by folder), a Back button, an Outside / Inside switch, and a line with the model's name and size.</summary>
    public sealed class ViewerUi
    {
        const int Margin = 8, Inset = 12;

        public readonly ViewerGestures Gestures;
        readonly UiRoot root;
        readonly int size, th, panelW;
        readonly RectTransform card, viewport;
        readonly PixelText info;
        readonly UiButton outside, inside;
        readonly List<UiButton> items = new();
        int selected = -1;

        public ViewerUi(ModelCatalog catalog, Action<int> pick, Action back, Action<Side> side)
        {
            root = UiRoot.Create("ViewerCanvas", 0);
            size = root.Big ? 2 : 1; th = root.Big ? 40 : 24;
            var surface = Kit.Dim(root.Canvas.transform, 0f); // clear, but it catches the pointer
            Gestures = surface.gameObject.AddComponent<ViewerGestures>();

            int Plate(string text) => PixelFont.Width(text, size) + 2 * (Shapes.Tip(0, th) + 8);
            var itemW = Plate("Back");
            foreach (var e in catalog.entries) itemW = Mathf.Max(itemW, Plate(e.name));
            panelW = itemW + 2 * Inset;

            card = Kit.Card(root.Art, 0, 0, panelW, root.Height, 12).rectTransform;
            Kit.Button(card, Inset, Margin, Plate("Back"), th, "Back", () => back(), size);
            var list = UiScroll.Make(card, Inset, Margin * 2 + th, itemW, 0);
            viewport = list.Viewport;
            BuildList(list, catalog, pick, itemW);

            var wInside = Plate("Inside");
            inside = Kit.Button(root.Art, Margin, Margin, wInside, th, "Inside", () => side(Side.Inside), size, corner: Corner.TopRight);
            outside = Kit.Button(root.Art, Margin + wInside + 2, Margin, Plate("Outside"), th, "Outside", () => side(Side.Outside), size, corner: Corner.TopRight);
            SetSide(Side.Outside);

            info = Kit.Text(root.Art, "", 0, 0, Palette.White, 2, .5f, true);
            root.Resized += Layout;
            Layout();
        }

        /// <summary>The part of the screen's width the list covers (0..1): the model is framed in the rest.</summary>
        public float CoveredFraction => Screen.width > 0 ? panelW * root.Scale / (float)Screen.width : 0f;

        /// <summary>What depends on the screen's height and width: the list runs the whole height, the name sits in the middle of the free part at the bottom.</summary>
        void Layout()
        {
            card.sizeDelta = new Vector2(panelW, root.Height);
            viewport.sizeDelta = new Vector2(viewport.sizeDelta.x, Mathf.Max(0, root.Height - (Margin * 3 + th)));
            info.MoveTo(panelW + (root.Width - panelW) / 2f, root.Height - Margin - 14);
        }

        public void SetInfo(string text) => info.Text = text;

        public void Select(int index)
        {
            if (selected >= 0) items[selected].SetOn(false);
            selected = index;
            items[index].SetOn(true);
        }

        public void SetSide(Side side)
        {
            outside.SetOn(side == Side.Outside);
            inside.SetOn(side == Side.Inside);
        }

        /// <summary>A model with no decks (a station, an alien) has no inside to show: the Inside button is off.</summary>
        public void SetInside(bool available) => inside.Interactable = available;

        void BuildList(UiScroll list, ModelCatalog catalog, Action<int> pick, int itemW)
        {
            string group = null;
            var y = 0;
            var entries = catalog.entries;
            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].group != group)
                {
                    group = entries[i].group;
                    y += 6;
                    Kit.Text(list.Content, group, 0, y, Palette.CoinText, size);
                    y += 7 * size + 6;
                }
                var index = i;
                items.Add(Kit.Button(list.Content, 0, y, itemW, th, entries[i].name, () => pick(index), size));
                y += th + 2;
            }
            list.SetContentHeight(y);
        }
    }
}
