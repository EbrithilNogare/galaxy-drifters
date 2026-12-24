using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>What stands in the Lab screen's picture (LabPicture.cs): the store has a cradle for each cell it holds and as many cells in them as are stored; the queue's conveyor carries what each waiting job makes.</summary>
    sealed partial class LabPicture
    {
        /// <summary>The fuel cells in the store's look of each level, in the order they fill it: from the top left.</summary>
        readonly Transform[][] cells = new Transform[MachineStacks][];
        int shownCells = -1;
        long shownJobs = -1;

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

        /// <summary>Each waiting job on a slot of the conveyor, the next one first: what it makes (the one crafting is in the crafter, not here). The model's slots hold both kinds
        /// (job_&lt;level&gt;_&lt;slot&gt;, a part:lab_cell and a part:lab_board).</summary>
        void ShowJobs(LabRoom room)
        {
            var level = ShownMachine("rack");
            var key = level * 100L + room.QueueCount;
            for (var i = 1; i < room.QueueCount; i++) key = key * 31 + room.Queue[i] + 1;
            if (key == shownJobs) return;
            shownJobs = key;
            var parts = room.Plan.RecipeOf(LabPlan.PartsId);
            for (var slot = 0; Node($"job_{level}_{slot}") is { } place; slot++)
            {
                var job = slot + 1 < room.QueueCount ? room.Queue[slot + 1] : -1;
                foreach (Transform thing in place)
                    thing.gameObject.SetActive(job >= 0 && thing.name.StartsWith("part:lab_board", StringComparison.Ordinal) == (job == parts));
            }
            dirty = 2;
        }

        /// <summary>The things standing on the conveyor now, slot by slot from the left (the tests read them).</summary>
        public List<string> Jobs
        {
            get
            {
                var found = new List<string>();
                var level = ShownMachine("rack");
                for (var slot = 0; Node($"job_{level}_{slot}") is { } place; slot++)
                    foreach (Transform thing in place) if (thing.gameObject.activeSelf) found.Add(thing.name.StartsWith("part:lab_board", StringComparison.Ordinal) ? LabPlan.PartsId : LabPlan.CellId);
                return found;
            }
        }

        /// <summary>How many cells stand in the store now and how many it has room for (the tests read them).</summary>
        public (int stored, int room) Cells { get { var all = cells[ShownMachine("store") - 1]; var n = 0; foreach (var c in all) if (c.gameObject.activeSelf) n++; return (n, all.Length); } }
    }
}
