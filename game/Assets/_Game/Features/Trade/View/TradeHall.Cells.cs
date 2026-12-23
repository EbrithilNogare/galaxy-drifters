using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>The hall on the Cells tab (card #394): the shop is cleared away and the camera stands close to the two middle pedestals of the front row. On the left one is the lab's own cell rack with a
    /// cradle for every cell it takes and a cell in each that is stored; on the right one the module parts, one model for each, up to <see cref="MostParts"/>, packed like a honeycomb.</summary>
    sealed partial class TradeHall
    {
        public const string LabModel = "lab", LabParts = "lab_parts", PartModel = "module_part";
        const int MostParts = 10;
        /// <summary>The most the rack takes of its pedestal, and the pitch of the parts (cells).</summary>
        const float RackWide = 2f, RackHigh = 1.7f, PartPitch = .22f, PartGrow = 1.12f;

        int cellSlot = -1, partSlot = -1;
        bool counter;
        GameObject rack, heap;
        Transform[] cells = Array.Empty<Transform>();
        int rackMax = -1, heaped = -1;

        /// <summary>The pedestals of the rack and of the module parts.</summary>
        public int CellSlot { get { FindMiddle(); return cellSlot; } }
        public int PartSlot { get { FindMiddle(); return partSlot; } }

        /// <summary>How many cells stand in the rack and how many it has room for; how many module parts lie beside it (the tests read them).</summary>
        public (int stored, int room, int parts) Counter
        {
            get { var n = 0; foreach (var c in cells) if (c.gameObject.activeSelf) n++; return (n, cells.Length, Mathf.Max(0, heaped)); }
        }

        /// <summary>The two pedestals of the front row nearest to the middle, left and right in the picture.</summary>
        void FindMiddle()
        {
            if (cellSlot >= 0) return;
            var back = Back(); var right = picture.Camera.transform.right;
            var middle = Vector3.zero;
            foreach (var a in anchors) if (a) middle += a.position / Slots;
            var front = new List<int>();
            for (var i = 0; i < Slots; i++) if (anchors[i] && Vector3.Dot(anchors[i].position - middle, back) < 0f) front.Add(i);
            front.Sort((a, b) => Mathf.Abs(Vector3.Dot(anchors[a].position - middle, right)).CompareTo(Mathf.Abs(Vector3.Dot(anchors[b].position - middle, right))));
            if (front.Count < 2) return;
            var first = Vector3.Dot(anchors[front[0]].position - anchors[front[1]].position, right) < 0f;
            cellSlot = first ? front[0] : front[1]; partSlot = first ? front[1] : front[0];
        }

        /// <summary>The camera close to the two pedestals of the Cells tab (<paramref name="on"/>), or on the whole shop.</summary>
        public void ShowCounter(bool on)
        {
            FindMiddle();
            if (counter == on || cellSlot < 0) return;
            counter = on;
            if (!on)
            {
                if (rack) Scrap.Kill(rack);
                if (heap) Scrap.Kill(heap);
                rack = heap = null; rackMax = heaped = -1; cells = Array.Empty<Transform>();
                Lit(cellSlot, false); Lit(partSlot, false);
            }
            for (var i = 0; i < Slots; i++) if (on || i == cellSlot || i == partSlot) { Stock(i, null); Plate(i, null, null, default, default); }
            Frame(on ? counterTop : top, on ? counterBottom : bottom);
            dirty = 2;
        }

        /// <summary>The rack with <paramref name="stored"/> cells in its <paramref name="max"/> cradles, and the module parts. Cheap when nothing changed.</summary>
        public void Counted(int stored, int max, int parts)
        {
            if (!counter) return;
            if (rackMax != max) Rack(max);
            for (var i = 0; i < cells.Length; i++)
                if (cells[i].gameObject.activeSelf != i < stored) { cells[i].gameObject.SetActive(i < stored); dirty = 2; }
            Heap(Mathf.Min(MostParts, parts));
        }

        void Rack(int max)
        {
            rackMax = max;
            if (rack) Scrap.Kill(rack);
            rack = null; cells = Array.Empty<Transform>();
            dirty = 2;
            Transform best = null;
            var lab = set.Find(LabModel); var library = set.Find(LabParts);
            if (!lab || !library) { Debug.LogError($"Trade: no {LabModel} or {LabParts} in {Models}: run TradeSetup"); return; }
            foreach (var t in lab.GetComponentsInChildren<Transform>(true))   // the smallest store that takes them all
                if (t.name.StartsWith("lab_store_", StringComparison.Ordinal) && CellsIn(t).Count is var n && n > 0 && (!best || (CellsIn(best).Count < max ? n > CellsIn(best).Count : n >= max && n < CellsIn(best).Count))) best = t;
            if (!best) return;
            rack = Stand(best.gameObject, "Cell rack", library, cellSlot, Quaternion.LookRotation(-Back(), Vector3.up), s => Mathf.Min(RackWide / Mathf.Max(.01f, Mathf.Max(s.x, s.z)), RackHigh / Mathf.Max(.01f, s.y)));
            var found = CellsIn(rack.transform);   // filled from the top left, as in the lab
            found.Sort((a, b) => Mathf.Abs(a.localPosition.y - b.localPosition.y) > .001f ? b.localPosition.y.CompareTo(a.localPosition.y) : b.localPosition.x.CompareTo(a.localPosition.x));
            cells = found.ToArray();
        }

        static List<Transform> CellsIn(Transform store)
        {
            var list = new List<Transform>();
            foreach (Transform child in store) if (child.name.StartsWith("part:lab_cell", StringComparison.Ordinal)) list.Add(child);
            return list;
        }

        /// <summary>The parts on their pedestal: rows of three, four and three.</summary>
        void Heap(int count)
        {
            if (heaped == count) return;
            heaped = count;
            if (heap) Scrap.Kill(heap);
            heap = null;
            dirty = 2;
            Lit(partSlot, true);   // an empty pedestal is lit too: something belongs there
            var model = set.Find(PartModel);
            if (!model) { Debug.LogError($"Trade: no {PartModel} in {Models}: run TradeSetup"); return; }
            if (count == 0) return;
            heap = new GameObject("Module parts");
            heap.transform.SetParent(room, false);
            var row = PartPitch * Mathf.Sqrt(3f); var across = Vector3.Cross(Vector3.up, Back()).normalized; var cell = room.lossyScale.x;
            for (var i = 0; i < count; i++)
            {
                var line = i < 4 ? 0 : i < 7 ? -1 : 1;   // the middle row first, then in front of it, then behind
                var place = i < 4 ? i - 1.5f : i < 7 ? i - 5f : i - 8f;
                var at = anchors[partSlot].position + (across * (place * row) + Back() * (line * PartPitch * 1.5f)) * (PartGrow * cell);
                var go = UnityEngine.Object.Instantiate(model, heap.transform, false);
                go.name = "Module part " + i;
                Dress(go, set.parts);
                go.transform.rotation = Quaternion.LookRotation(across, Vector3.up);   // the hexagon's flat sides meet along the row
                go.transform.localScale = Vector3.one * PartGrow;
                go.transform.position = at;
            }
        }

        /// <summary>A copy of a model on a pedestal, turned, grown by what <paramref name="grow"/> says of its size (cells), its foot on the pedestal's top.</summary>
        GameObject Stand(GameObject model, string name, GameObject library, int slot, Quaternion turn, Func<Vector3, float> grow)
        {
            var go = UnityEngine.Object.Instantiate(model, room, false);
            go.name = name;
            go.SetActive(true);
            Dress(go, library);
            var cell = room.lossyScale.x;
            go.transform.localScale = Vector3.one;
            go.transform.rotation = Quaternion.identity;
            var scale = grow(ModelParts.BoundsOf(go).size / cell);
            go.transform.rotation = turn;
            go.transform.localScale = Vector3.one * scale;
            var box = ModelParts.BoundsOf(go);
            go.transform.position += anchors[slot].position - new Vector3(box.center.x, box.min.y, box.center.z);
            Lit(slot, true);
            return go;
        }

        /// <summary>Fills a copied model's library parts, finishes its materials and puts it on the picture's layer.</summary>
        void Dress(GameObject go, GameObject library)
        {
            ModelParts.Fill(go, library);
            WorldLook.Finish(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The box of a pedestal's card in the picture (0..1 from the top left), or a zero rect: the key under it stands there.</summary>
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
