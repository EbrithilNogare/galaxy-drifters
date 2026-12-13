using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The viewer's screen, built from the UI kit: a transparent gesture surface over the whole screen, a scrolling list of every model on the left
    /// (grouped by folder), a Back button, a Reset view button and a row of Outside and one key per deck of the model (Floor 1, Floor 2...). The gesture surface sits behind the art
    /// rect (first child of the canvas): a press on a button reaches the button, a press on the empty screen turns the model.</summary>
    public sealed class ViewerUi
    {
        const int Margin = 8, Inset = 12;

        public readonly ViewerGestures Gestures;
        readonly UiRoot root;
        readonly int size, th, panelW;
        readonly RectTransform card, viewport;
        readonly Action<int> deckPicked;
        readonly List<UiButton> deckKeys = new();
        int decksShown = -1;
        readonly List<UiButton> items = new();
        int selected = -1;

        public ViewerUi(ModelCatalog catalog, Action<int> pick, Action back, Action<int> deck, Action reset)
        {
            deckPicked = deck;
            root = UiRoot.Create("ViewerCanvas", 0);
            size = root.Big ? 2 : 1; th = root.Big ? 40 : 24;
            var surface = Kit.Dim(root.Canvas.transform, 0f); // clear, but it catches the pointer
            surface.transform.SetAsFirstSibling();            // behind the art: made after it, it would sit on top and swallow every press meant for a button (the viewer's buttons did not answer)
            Gestures = surface.gameObject.AddComponent<ViewerGestures>();

            int Plate(string text) => Kit.KeyWidth(text, size);
            var itemW = Plate("Back");
            foreach (var e in catalog.entries) itemW = Mathf.Max(itemW, Plate(e.name));
            panelW = itemW + 2 * Inset;

            card = Kit.Card(root.Art, 0, 0, panelW, root.Height, 6, FrameStyle.Glass).rectTransform;
            Kit.Button(card, Inset, Margin, Plate("Back"), th, "Back", () => back(), size);
            var list = UiScroll.Make(card, Inset, Margin * 2 + th, itemW, 0);
            viewport = list.Viewport;
            BuildList(list, catalog, pick, itemW);

            Kit.Button(root.Art, Margin, Margin, Plate("Reset view"), th, "Reset view", () => reset(), size, corner: Corner.TopRight);

            root.Resized += Layout;
            Layout();
        }

        /// <summary>The part of the screen's width the list covers (0..1): the model is framed in the rest.</summary>
        public float CoveredFraction => Screen.width > 0 ? panelW * root.Scale / (float)Screen.width : 0f;

        /// <summary>What depends on the screen's height: the list runs the whole height.</summary>
        void Layout()
        {
            card.sizeDelta = new Vector2(panelW, root.Height);
            viewport.sizeDelta = new Vector2(viewport.sizeDelta.x, Mathf.Max(0, root.Height - (Margin * 3 + th)));
        }

        public void Select(int index)
        {
            if (selected >= 0) items[selected].SetOn(false);
            selected = index;
            items[index].SetOn(true);
        }

        /// <summary>The keys Outside, Floor 1 ... Floor <paramref name="decks"/> under Reset view, right to left from the screen's right edge; <paramref name="shown"/> is lit (-1 Outside).
        /// A model with no decks (a station, an alien) has Outside only.</summary>
        public void SetDecks(int decks, int shown)
        {
            if (decks != decksShown)
            {
                decksShown = decks;
                foreach (var k in deckKeys) UnityEngine.Object.Destroy(k.gameObject);
                deckKeys.Clear();
                var x = Margin;
                for (var d = decks - 1; d >= -1; d--)
                {
                    var name = d < 0 ? "Outside" : "Floor " + (d + 1);
                    var index = d;
                    var key = Kit.Button(root.Art, x, Margin * 2 + th, Plate(name), th, name, () => deckPicked(index), size, corner: Corner.TopRight);
                    key.name = "Deck " + d;
                    deckKeys.Add(key);
                    x += Plate(name) + 2;
                }
            }
            for (var i = 0; i < deckKeys.Count; i++) deckKeys[i].SetOn(decks - 1 - i == shown);
        }

        int Plate(string text) => Kit.KeyWidth(text, size);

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
                    Kit.Text(list.Content, group, 0, y, Palette.GoldText, size);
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
