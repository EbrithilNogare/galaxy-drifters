using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Mining.View
{
    /// <summary>The hold as a honeycomb of 61 cells (a hexagon five cells to a side): which cell shows which ore. The hold fills from the bottom row up, the ore there is most of lowest, as if it were poured in.</summary>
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
    }
}
