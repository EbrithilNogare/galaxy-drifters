using GD.UI;
using UnityEngine;

namespace GD.Features.Trade.View
{
    /// <summary>The name card of a pedestal (card #337): a world-space canvas in the room, on the picture's layer, turned to the camera and over the model's small plate, larger than it: the name in the most the card is wide
    /// (one line, never cut), the price under it bigger. The model's plate face is a few pixels wide on a screen; the words need room to be read. The font is a distance field, so the words are sharp at the size the card has.</summary>
    sealed partial class TradeHall
    {
        /// <summary>The card's width in cells and in its own units, its height in units follows the words; how far under the plate's middle and toward the camera it lies (cells).</summary>
        const float CardCells = 2.5f, CardW = 120f, CardDrop = .3f, CardToward = 1.5f, Pad = 6f, NameMost = 1.2f, PriceMost = 1.9f;

        const float Edge = 1f;

        static void Bar(RectTransform parent, float x, float y, float w, float h, Color32 colour)
        {
            var img = Kit.Rect("Bar", parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = colour; img.raycastTarget = false;
        }

        /// <summary>The words on a pedestal's card: <paramref name="title"/> (null: no card) and the price, each in its colour.</summary>
        public void Plate(int slot, string title, string price, Color32 titleColour, Color32 priceColour)
        {
            if (slot < 0 || slot >= Slots) return;
            if (plates[slot]) Kill(plates[slot]);
            plates[slot] = null;
            dirty = 2;
            if (title == null || !plateNodes[slot] || plateNodes[slot].GetComponentInChildren<MeshFilter>() is not { } mf || !mf.sharedMesh) return;
            var cam = picture.Camera.transform;
            var cell = room.lossyScale.x;
            var centre = mf.transform.TransformPoint(mf.sharedMesh.bounds.center);   // the bounds, not the vertices: an imported mesh is not readable in a build
            var inner = CardW - 2f * Pad;
            var nameSize = Mathf.Min(NameMost, inner / Mathf.Max(1f, UiFont.Width(title, 1f)));
            var priceSize = Mathf.Min(PriceMost, inner / Mathf.Max(1f, UiFont.Width(price, 1f)));
            var nameH = UiFont.Cap * nameSize; var priceH = UiFont.Cap * priceSize;
            var height = Mathf.Ceil(Pad + nameH + 5f + priceH + Pad);
            var go = new GameObject("Plate " + slot, typeof(RectTransform));
            go.transform.SetParent(room, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(CardW, height);
            var at = centre - cam.up * (CardDrop * cell);
            var ray = (at - cam.position).normalized;   // toward the camera along the line of sight: the card stays on the same pixels, in front of what stands before it (the rope)
            go.transform.SetPositionAndRotation(at - ray * (CardToward * cell), cam.rotation);
            go.transform.localScale = Vector3.one * (CardCells / CardW);   // CardCells cells wide: a child's scale times the room's (one cell a unit)
            Bar(rt, 0, 0, CardW, height, Palette.Hex("#07131bf4"));   // a flat card with a 1 unit edge of its own (the sliced card sprite's edge is one texel, which a world-space canvas drops at some sizes)
            Bar(rt, 0, 0, CardW, Edge, Palette.Holo); Bar(rt, 0, height - Edge, CardW, Edge, Palette.Holo);
            Bar(rt, 0, 0, Edge, height, Palette.Holo); Bar(rt, CardW - Edge, 0, Edge, height, Palette.Holo);
            Kit.Text(rt, title, CardW / 2f, Pad, titleColour, nameSize, .5f);
            Kit.Text(rt, price, CardW / 2f, Pad + nameH + 5f, priceColour, priceSize, .5f);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            plates[slot] = go;
        }
    }
}
