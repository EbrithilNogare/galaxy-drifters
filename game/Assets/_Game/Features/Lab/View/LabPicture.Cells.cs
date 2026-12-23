using System;
using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The cell store in the Lab screen's picture (LabPicture.cs): a cradle for each cell it holds is in the model, and as many cells stand in them as are stored.</summary>
    sealed partial class LabPicture
    {
        /// <summary>The fuel cells in the store's look of each level, in the order they fill it: from the top left.</summary>
        readonly Transform[][] cells = new Transform[MachineStacks][];
        int shownCells = -1;

        /// <summary>The cells of every level's look (part:lab_cell), sorted the way the store fills up.</summary>
        void FindCells()
        {
            for (var l = 0; l < MachineStacks; l++)
            {
                var list = new List<Transform>();
                if (Node($"lab_store_{l + 1}") is { } store) foreach (Transform child in store) if (child.name.StartsWith("part:lab_cell", StringComparison.Ordinal)) list.Add(child);
                list.Sort((a, b) => Mathf.Abs(a.localPosition.y - b.localPosition.y) > .001f ? b.localPosition.y.CompareTo(a.localPosition.y) : Across(a).CompareTo(Across(b)));
                cells[l] = list.ToArray();
            }
        }

        /// <summary>How far to the right of the picture a node of the model stands (its x runs the other way once imported).</summary>
        static float Across(Transform t) => -t.localPosition.x;

        /// <summary>As many cells in the store as are stored: the rest of its cradles stay empty.</summary>
        void ShowCells(int stored)
        {
            var level = ShownMachine("store");
            var key = level * 100000 + stored;
            if (key == shownCells) return;
            shownCells = key;
            var all = cells[level - 1];
            for (var i = 0; i < all.Length; i++) all[i].gameObject.SetActive(i < stored);
            dirty = 2;
        }

        /// <summary>How many cells stand in the store now and how many it has room for (the tests read them).</summary>
        public (int stored, int room) Cells { get { var all = cells[ShownMachine("store") - 1]; var n = 0; foreach (var c in all) if (c.gameObject.activeSelf) n++; return (n, all.Length); } }
    }
}
