using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>The name card of a pedestal (card #337): a world-space canvas in the room, on the picture's layer, turned to the camera and over the model's small plate, larger than it: the name in the most the card is wide
    /// (one line, never cut), the price under it bigger. The model's plate face is a few pixels wide on a screen; the words need room to be read. The font is a distance field, so the words are sharp at the size the card has.
    /// On a phone a card of the shop has a size on the screen instead of in the room (card #335): its units are the GUI's, its words as large as the GUI's own, a long name on two lines, never wider than its place in the row. So that no two cards meet and none hides
    /// behind the row in front, a back pedestal's card stands over its module and a front one's hangs from its plate.</summary>
    sealed partial class TradeHall
    {
        /// <summary>The card's width in cells and in its own units, its height in units follows the words; how far under the plate's middle and toward the camera it lies (cells).</summary>
        const float CardCells = 2.5f, CardW = 120f, CardDrop = .3f, CardToward = 1.5f, Pad = 6f, NameMost = 1.2f, PriceMost = 1.9f;
        /// <summary>A phone's card, in the GUI's units: the most its words are wide, their sizes, and how far over the plate's middle its top is.</summary>
        const float PhoneWords = 110f, PhoneName = 1.5f, PhonePrice = 2f, PhoneLift = 14f, PhoneGap = 3f, PhonePad = 4f;

        /// <summary>The words on a pedestal's card: <paramref name="title"/> (null: no card) and the price, each in its colour.</summary>
        public void Plate(int slot, string title, string price, Color32 titleColour, Color32 priceColour)
        {
            if (slot < 0 || slot >= Slots) return;
            if (plates[slot]) Scrap.Kill(plates[slot]);
            plates[slot] = null;
            dirty = 2;
            if (title == null || !plateNodes[slot] || plateNodes[slot].GetComponentInChildren<MeshFilter>() is not { } mf || !mf.sharedMesh) return;
            var cam = picture.Camera.transform;
            var cell = room.lossyScale.x;
            var centre = mf.transform.TransformPoint(mf.sharedMesh.bounds.center);   // the bounds, not the vertices: an imported mesh is not readable in a build
            var roomy = phoneUnits > 0f;
            var pad = roomy ? PhonePad : Pad;
            var inner = roomy ? Mathf.Min(PhoneWords, RowRoom(slot) - 2f * PhonePad - PhoneGap) : CardW - 2f * Pad;
            var names = roomy ? Lines(title, PhoneName, inner) : new List<string> { title };
            var wordsWide = 1f;
            foreach (var l in names) wordsWide = Mathf.Max(wordsWide, UiFont.Width(l, 1f));
            var nameSize = Mathf.Min(roomy ? PhoneName : NameMost, inner / wordsWide);
            var priceSize = Mathf.Min(roomy ? PhonePrice : PriceMost, inner / Mathf.Max(1f, UiFont.Width(price, 1f)));
            var line = UiFont.Cap * nameSize + 3f; var priceH = UiFont.Cap * priceSize;
            var height = Mathf.Ceil(pad + names.Count * line + 2f + priceH + pad);
            var width = roomy ? Mathf.Ceil(Mathf.Max(UiFont.Width(price, priceSize), wordsWide * nameSize) + 2f * pad) : CardW;
            var go = new GameObject("Plate " + slot, typeof(RectTransform));
            go.transform.SetParent(room, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(width, height);
            var at = centre - cam.up * (CardDrop * cell);
            var ray = (at - cam.position).normalized;   // toward the camera along the line of sight: the card stays on the same pixels, in front of what stands before it (the rope)
            var place = at - ray * (CardToward * cell);
            var unit = CardCells / CardW;   // CardCells cells wide: a child's scale times the room's (one cell a unit)
            if (roomy)
            {
                var units = Mathf.Max(1f, (picture.Where(place + cam.right * cell).x - picture.Where(place).x) * phoneUnits);   // the GUI's units one cell takes there
                unit = 1f / units;
                var from = centre - ray * (CardToward * cell);
                var up = PhoneLift - height / 2f;   // how far over the plate's middle the card's middle is, in units
                if (Behind(slot) && items[slot]) up = (picture.Where(from).y - TopOf(items[slot])) * phoneUnits / picture.Aspect + PhoneGap + height / 2f;
                place = from + cam.up * (up * unit * cell);
            }
            go.transform.SetPositionAndRotation(place, cam.rotation);
            go.transform.localScale = Vector3.one * unit;
            Kit.Cut(rt, 0, 0, width, height, 7, new FrameStyle(Palette.Holo, Palette.Hex("#07131bf4"), Palette.Holo));
            var y = pad;
            foreach (var l in names) { Kit.Text(rt, l, width / 2f, y, titleColour, nameSize, .5f); y += line; }
            Kit.Text(rt, price, width / 2f, y + 2f, priceColour, priceSize, .5f);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            plates[slot] = go;
        }

        /// <summary>A name on one line when it is no wider than <paramref name="most"/>, else on two, split at the space that makes the wider line narrowest.</summary>
        static List<string> Lines(string title, float size, float most)
        {
            var best = new List<string> { title };
            var widest = UiFont.Width(title, size);
            if (widest <= most) return best;
            for (var i = title.IndexOf(' '); i > 0; i = title.IndexOf(' ', i + 1))
            {
                string first = title.Substring(0, i), rest = title.Substring(i + 1);
                var wide = Mathf.Max(UiFont.Width(first, size), UiFont.Width(rest, size));
                if (wide >= widest) continue;
                widest = wide;
                best = new List<string> { first, rest };
            }
            return best;
        }

        /// <summary>How far a pedestal's card is from the next one in its row on the screen, in the GUI's units: no card may be wider.</summary>
        float RowRoom(int slot)
        {
            var room = PhoneWords + 2f * PhonePad + PhoneGap;
            for (var i = 0; i < Slots; i++)
                if (i != slot && anchors[i] && Behind(i) == Behind(slot))
                    room = Mathf.Min(room, Mathf.Abs(picture.Where(anchors[i].position).x - picture.Where(anchors[slot].position).x) * phoneUnits);
            return room;
        }

        /// <summary>Whether a pedestal is in the back row.</summary>
        bool Behind(int slot)
        {
            var middle = Vector3.zero;
            foreach (var a in anchors) if (a) middle += a.position / Slots;
            return anchors[slot] && Vector3.Dot(anchors[slot].position - middle, Back()) > 0f;
        }

        /// <summary>The highest point of a model in the picture (0..1 from the top).</summary>
        float TopOf(GameObject item)
        {
            var top = 1f;
            foreach (var c in Corners(ModelParts.BoundsOf(item))) top = Mathf.Min(top, picture.Where(c).y);
            return top;
        }

        /// <summary>The box of a pedestal's card in the picture (0..1 from the top left), or a zero rect.</summary>
        public Rect CardBox(int slot)
        {
            if (slot < 0 || slot >= Slots || !plates[slot]) return Rect.zero;
            var c = new Vector3[4];
            ((RectTransform)plates[slot].transform).GetWorldCorners(c);
            Vector2 a = picture.Where(c[0]), b = picture.Where(c[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }
}
