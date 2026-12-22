using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Core.View
{
    /// <summary>The hold as a honeycomb of 61 cells (a hexagon five cells to a side): which cell shows which ore. The hold fills from the bottom row up, the ore there is most of lowest, as if it were poured in.
    /// The cargo window and Trade draw it with <see cref="Draw"/>.</summary>
    public static class HoldGrid
    {
        public const int Side = 5, Cells = 61;

        /// <summary>The cells from the bottom row up, left to right: the place of the middle, in cell widths across and row steps down from the middle of the grid.</summary>
        public static (float x, int row)[] Places()
        {
            var at = new List<(float, int)>(Cells);
            for (int row = Side - 1; row >= 1 - Side; row--)
            {
                int n = 2 * Side - 1 - Math.Abs(row);
                for (int i = 0; i < n; i++) at.Add((i - (n - 1) / 2f, row));
            }
            return at.ToArray();
        }

        /// <summary>The ore of every cell (a place in <paramref name="items"/>; -1 empty). Every ore aboard has at least one cell, a hold with room left at least one empty one, and only a full hold is full.</summary>
        public static int[] Fill(Stock items, int capacity)
        {
            var cells = new int[Cells];
            for (int i = 0; i < Cells; i++) cells[i] = -1;
            if (items.Total <= 0 || capacity <= 0) return cells;
            var order = new List<int>();
            for (int i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0) order.Add(i);
            order.Sort((a, b) => items.AmountAt(a) != items.AmountAt(b) ? items.AmountAt(b).CompareTo(items.AmountAt(a)) : a.CompareTo(b));
            var full = items.Total >= capacity;
            var filled = full ? Cells : Math.Min(Cells - 1, Math.Max(order.Count, (int)Math.Round((double)items.Total * Cells / capacity)));
            int at = 0, left = items.Total;
            for (int k = 0; k < order.Count; k++)
            {
                var amount = items.AmountAt(order[k]);
                var after = order.Count - 1 - k;
                var n = after == 0 ? filled - at : Math.Max(1, Math.Min(filled - at - after, (int)Math.Round((double)amount * (filled - at) / left)));
                for (int i = 0; i < n; i++) cells[at++] = order[k];
                left -= amount;
            }
            return cells;
        }

        /// <summary>How wide and high the honeycomb is when one cell is that high.</summary>
        public static Vector2 Size(int cell) => new Vector2(Frames.HexWidth(cell) * (2 * Side - 1), cell * (.75f * (2 * Side - 2) + 1f));

        sealed class Press : MonoBehaviour, IPointerClickHandler
        {
            public Action Do;
            public void OnPointerClick(PointerEventData e) => Do();
        }

        /// <summary>Draws the hold with its top-left corner there, every ore in its own colour; with an ore <paramref name="chosen"/> the others keep only that share of their light (<paramref name="others"/>), and with <paramref name="rim"/> its own cells have a white edge. A press on a cell with ore says which one.</summary>
        public static void Draw(Transform parent, DataSet data, in Hold hold, float left, float top, int cell, string chosen, Action<string> press, float others = .28f, bool rim = false)
        {
            var fill = Fill(hold.Items, hold.Capacity);
            var places = Places();
            var across = Frames.HexWidth(cell);
            int size = Mathf.Max(6, cell - 2);
            var width = Frames.HexWidth(size);
            var dark = Frames.Hex(size, new FrameStyle(Palette.A(Palette.Holo, .2f), Palette.Hex("#081a22ff")));
            for (int i = 0; i < places.Length; i++)
            {
                float cx = left + across * (Side - .5f + places[i].x), cy = top + cell / 2f + cell * .75f * (places[i].row + Side - 1);
                var img = Kit.Rect("Cell", parent, cx - width / 2f, cy - size / 2f, width, size).gameObject.AddComponent<Image>();
                if (fill[i] < 0) { img.sprite = dark; img.raycastTarget = false; continue; }
                var ore = hold.Items.IdAt(fill[i]);
                Color32 colour = Palette.Hex(Resource.Find(data, ore).Color);
                var dim = chosen != null && chosen != ore;
                img.sprite = Frames.Hex(size, new FrameStyle(rim && chosen == ore ? Palette.White : Shade(colour, dim ? 1.15f * others : 1.15f), Shade(colour, dim ? .62f * others : .62f)));
                img.alphaHitTestMinimumThreshold = .1f;
                img.gameObject.AddComponent<Press>().Do = () => press(ore);
            }
        }

        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);
    }
}
