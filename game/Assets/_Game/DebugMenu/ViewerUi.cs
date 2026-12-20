using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>The viewer's screen, built from the UI kit: a transparent gesture surface over the whole screen, on the left a Back button, the tabs Models and Materials and a scrolling list (every model grouped by folder, or every material
    /// grouped by kind), a Reset view button and, under it, on the Models tab a row of Outside and one key per deck of the model (Floor 1, Floor 2...), on the Materials tab the Ship and Spin keys and the picked material's name.
    /// The gesture surface sits behind the art rect (first child of the canvas): a press on a button reaches the button, a press on the empty screen turns the model.</summary>
    public sealed class ViewerUi
    {
        const int Margin = 8, Inset = 12;

        /// <summary>What the screen's keys do (the viewer gives them).</summary>
        public sealed class Hooks
        {
            public Action<int> Model, Material, Deck;
            public Action<bool> Tab;               // true: the Materials tab
            public Action Back, Reset, NextShip, Spin;
        }

        public readonly ViewerGestures Gestures;
        readonly UiRoot root;
        readonly int size, th, panelW;
        readonly RectTransform card;
        readonly UiScroll modelList, materialList;
        readonly Action<int> deckPicked;
        readonly List<UiButton> tabs, materialItems = new();
        readonly List<UiButton> materialKeys = new();
        readonly UiButton shipKey, spinKey;
        readonly UiText caption, captionNote;
        readonly int listTop;
        bool materialsTab;
        int materialSelected = -1;
        readonly List<UiButton> deckKeys = new();
        int decksShown = -1;
        readonly List<UiButton> items = new();
        int selected = -1;

        public ViewerUi(ModelCatalog catalog, MaterialCatalog materials, Hooks hooks)
        {
            deckPicked = hooks.Deck;
            root = UiRoot.Create("ViewerCanvas", 0);
            size = root.Big ? 2 : 1; th = root.Big ? 40 : 24;
            var surface = Kit.Dim(root.Canvas.transform, 0f); // clear, but it catches the pointer
            surface.transform.SetAsFirstSibling();            // behind the art: made after it, it would sit on top and swallow every press meant for a button (the viewer's buttons did not answer)
            Gestures = surface.gameObject.AddComponent<ViewerGestures>();

            int Plate(string text) => Kit.KeyWidth(text, size);
            var itemW = Plate("Back");
            foreach (var e in catalog.entries) itemW = Mathf.Max(itemW, Plate(e.name));
            foreach (var e in materials.entries) itemW = Mathf.Max(itemW, Plate(e.name));
            itemW = Mathf.Max(itemW, Plate("Models") + Plate("Materials") + 4 + th);   // the tabs are as wide as their words and at least two key heights
            panelW = itemW + 2 * Inset;

            card = Kit.Card(root.Art, 0, 0, panelW, root.Height, 6, FrameStyle.Glass).rectTransform;
            Kit.Button(card, Inset, Margin, Plate("Back"), th, "Back", () => hooks.Back(), size);
            tabs = Kit.Tabs(card, Inset, Margin * 2 + th, th, new[] { "Models", "Materials" }, 0, i => { SetTab(i == 1); hooks.Tab(i == 1); }, size);
            listTop = Margin * 3 + th * 2;
            modelList = UiScroll.Make(card, Inset, listTop, itemW, 0);
            BuildList(modelList, catalog, hooks.Model, itemW);
            materialList = UiScroll.Make(card, Inset, listTop, itemW, 0);
            BuildMaterialList(materialList, materials, hooks.Material, itemW);
            materialList.gameObject.SetActive(false);

            Kit.Button(root.Art, Margin, Margin, Plate("Reset view"), th, "Reset view", () => hooks.Reset(), size, corner: Corner.TopRight);
            var longest = ""; foreach (var e in catalog.entries) if (e.group == "Ships" && e.name.Length > longest.Length) longest = e.name;
            var shipW = Plate("Ship: " + longest);
            shipKey = Kit.Button(root.Art, Margin + Plate("Spin") + 2, Margin * 2 + th, shipW, th, "Ship", () => hooks.NextShip(), size, corner: Corner.TopRight);
            spinKey = Kit.Button(root.Art, Margin, Margin * 2 + th, Plate("Spin"), th, "Spin", () => hooks.Spin(), size, corner: Corner.TopRight);
            materialKeys.Add(shipKey); materialKeys.Add(spinKey);
            caption = Kit.Text(root.Art, "", panelW + 10, Margin + 2, Palette.GoldText, size);
            captionNote = Kit.Text(root.Art, "", panelW + 10, Margin + 2, Palette.Dim, size);
            foreach (var k in materialKeys) k.gameObject.SetActive(false);

            root.Resized += Layout;
            Layout();
        }

        /// <summary>The part of the screen's width the list covers (0..1): the model is framed in the rest.</summary>
        public float CoveredFraction => root.Width > 0 ? panelW / (float)root.Width : 0f;

        /// <summary>What depends on the screen's height: the list runs the whole height.</summary>
        void Layout()
        {
            card.sizeDelta = new Vector2(panelW, root.Height);
            caption.MoveTo(panelW + 10, root.Height - Margin - 19 * size);   // two lines at the bottom edge of the free part
            captionNote.MoveTo(panelW + 10, root.Height - Margin - 7 * size);
            foreach (var list in new[] { modelList, materialList })
                list.Viewport.sizeDelta = new Vector2(list.Viewport.sizeDelta.x, Mathf.Max(0, root.Height - (listTop + Margin)));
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
            for (var i = 0; i < deckKeys.Count; i++) { deckKeys[i].SetOn(decks - 1 - i == shown); deckKeys[i].gameObject.SetActive(!materialsTab); }
        }

        /// <summary>The Models tab or the Materials tab: the other list and the other row of keys.</summary>
        public void SetTab(bool materials)
        {
            materialsTab = materials;
            for (var i = 0; i < tabs.Count; i++) tabs[i].SetOn((i == 1) == materials);
            modelList.gameObject.SetActive(!materials);
            materialList.gameObject.SetActive(materials);
            foreach (var k in deckKeys) k.gameObject.SetActive(!materials);
            foreach (var k in materialKeys) k.gameObject.SetActive(materials);
            caption.gameObject.SetActive(materials);
            captionNote.gameObject.SetActive(materials);
        }

        public void SelectMaterial(int index, string name, string note)
        {
            if (materialSelected >= 0) materialItems[materialSelected].SetOn(false);
            materialSelected = index;
            materialItems[index].SetOn(true);
            caption.Text = name;
            captionNote.Text = note;
        }

        public void SetShipName(string name) => shipKey.Label = "Ship: " + name;
        public void SetSpin(bool on) => spinKey.SetOn(on);

        int Plate(string text) => Kit.KeyWidth(text, size);

        void BuildMaterialList(UiScroll list, MaterialCatalog catalog, Action<int> pick, int itemW)
        {
            string group = null;
            var y = 0;
            for (var i = 0; i < catalog.entries.Length; i++)
            {
                var e = catalog.entries[i];
                if (e.group != group)
                {
                    group = e.group;
                    y += 6;
                    Kit.Text(list.Content, group, 0, y, Palette.GoldText, size);
                    y += 7 * size + 6;
                }
                var index = i;
                materialItems.Add(Kit.Button(list.Content, 0, y, itemW, th, e.name, () => pick(index), size));
                y += th + 2;
            }
            list.SetContentHeight(y);
        }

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
