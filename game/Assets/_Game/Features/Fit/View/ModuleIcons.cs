using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The pictures of the modules on the Fit screen: every module model (data/modules.json <c>model</c>; Resources/FitModels.asset) rendered once from straight above into one sheet, at the same
    /// cells as the ship (a 2 × 2 module is exactly four grid cells; the user's round 3 pick), lit as the game lights its models. A screen shows a piece of the sheet on a RawImage (<see cref="TryGet"/>).
    /// Made the first time a Fit screen opens and kept for the session: one camera, one layer of Core.View's picture pool, let go a frame later (a camera's Render only asks for the picture).</summary>
    static class ModuleIcons
    {
        public const string Resource = "FitModels";
        const int Slot = 3, PixelsPerCell = 48, Columns = 4;

        static RenderTexture sheet;
        static readonly Dictionary<string, Rect> Uv = new Dictionary<string, Rect>();
        static ShipPicture pending;
        static int madeFrame;

        /// <summary>Renders the sheet when there is none: each model with its footprint in cells (w × h; 0 × 0: as large as it is drawn).</summary>
        public static void Ensure(ViewContext view, IReadOnlyList<(string model, int w, int h)> wanted)
        {
            if (sheet || pending != null) return;
            var set = Resources.Load<ModelSet>(Resource);
            if (!set) { Debug.LogError($"Fit: Resources/{Resource}.asset is missing: run ProjectSetup (Editor/FitSetup)"); return; }
            var root = new GameObject("Module sheet");
            var placed = new List<(string id, Transform node, int w, int h)>();
            int rows = Mathf.Max(1, (wanted.Count + Columns - 1) / Columns);
            for (var i = 0; i < wanted.Count; i++)
            {
                var model = set.Find(wanted[i].model);
                if (!model) { Debug.LogError($"Fit: no model \"{wanted[i].model}\" in {Resource}"); continue; }
                var copy = Object.Instantiate(model, root.transform, false);
                copy.name = wanted[i].model;
                float bx = (i % Columns - (Columns - 1) / 2f) * Slot, by = ((rows - 1) / 2f - i / Columns) * Slot;   // Blender: x right, y front
                copy.transform.localPosition = new Vector3(-bx, 0f, -by);
                placed.Add((wanted[i].model, copy.transform, wanted[i].w, wanted[i].h));
            }
            pending = ShipPicture.OfModel(view, root, set.parts, "Module sheet", Columns * Slot * PixelsPerCell, rows * Slot * PixelsPerCell, .96f);
            Object.DestroyImmediate(root);
            if (pending == null) return;
            var copies = pending.Copy.transform;
            foreach (var (id, _, w, h) in placed)
            {
                var node = copies.Find(id);
                if (!node) continue;
                Vector3 a, b;
                if (w > 0 && h > 0) { a = node.TransformPoint(new Vector3(w / 2f, 0f, h / 2f)); b = node.TransformPoint(new Vector3(-w / 2f, 0f, -h / 2f)); }
                else
                {
                    var box = new Bounds(node.position, Vector3.zero);
                    foreach (var r in node.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
                    a = box.min; b = box.max;
                }
                Vector2 p = pending.Where(a), q = pending.Where(b);
                float x0 = Mathf.Min(p.x, q.x), x1 = Mathf.Max(p.x, q.x), top = Mathf.Min(p.y, q.y), bottom = Mathf.Max(p.y, q.y);
                Uv[id] = new Rect(x0, 1f - bottom, x1 - x0, bottom - top);   // RawImage's uv counts from the bottom
            }
            sheet = pending.Texture;
            madeFrame = Time.frameCount;
            if (!Application.isPlaying) Settle(true);   // the editor's pictures draw at once
        }

        /// <summary>Lets go of the camera and the copies once the sheet is drawn (a frame after it was asked for). Call every frame while a Fit screen is open.</summary>
        public static void Settle(bool now = false)
        {
            if (pending == null || !now && Time.frameCount <= madeFrame) return;
            pending.Keep();
            pending = null;
        }

        /// <summary>The sheet and the piece of it that shows <paramref name="model"/>; false while there is none.</summary>
        public static bool TryGet(string model, out Texture texture, out Rect uv)
        {
            texture = sheet;
            uv = default;
            return sheet && model != null && Uv.TryGetValue(model, out uv);
        }
    }
}
