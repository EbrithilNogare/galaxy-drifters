using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The 3D pictures of the modules on the Fit screen's list (decisions 2026-12-14: the list shows the modules as 3D items, not flat icons): every module model (data/modules.json <c>model</c>;
    /// Resources/FitModels.asset) rendered once into one sheet from above and the side at the angle of a part on a workbench, lit as the game lights its models. A tile shows a piece of the sheet on a RawImage
    /// (<see cref="TryGet"/>). Made the first time a Fit screen opens and kept for the session: one camera, one layer of Core.View's picture pool, let go a frame later (a camera's Render only asks for the picture).</summary>
    static class ModuleIcons
    {
        public const string Resource = "FitModels";
        const int Slot = 4, PixelsPerCell = 44, Columns = 4;
        /// <summary>How the sheet's camera looks at the models: down by this much, turned this much round them (degrees).</summary>
        const float Pitch = 48f, Yaw = -30f;

        static RenderTexture sheet;
        static readonly Dictionary<string, Rect> Uv = new Dictionary<string, Rect>();
        static ShipPicture pending;
        static int madeFrame;

        /// <summary>Renders the sheet when there is none.</summary>
        public static void Ensure(ViewContext view, IReadOnlyList<string> wanted)
        {
            if (sheet || pending != null) return;
            var set = Resources.Load<ModelSet>(Resource);
            if (!set) { Debug.LogError($"Fit: Resources/{Resource}.asset is missing: run ProjectSetup (Editor/FitSetup)"); return; }
            var root = new GameObject("Module sheet");
            var placed = new List<string>();
            int rows = Mathf.Max(1, (wanted.Count + Columns - 1) / Columns);
            for (var i = 0; i < wanted.Count; i++)
            {
                var model = set.Find(wanted[i]);
                if (!model) { Debug.LogError($"Fit: no model \"{wanted[i]}\" in {Resource}"); continue; }
                var copy = Object.Instantiate(model, root.transform, false);
                copy.name = wanted[i];
                copy.transform.localPosition = new Vector3((i % Columns - (Columns - 1) / 2f) * Slot, 0f, ((rows - 1) / 2f - i / Columns) * Slot);
                placed.Add(wanted[i]);
            }
            pending = ShipPicture.OfModel(view, root, set.parts, "Module sheet", Columns * Slot * PixelsPerCell, rows * Slot * PixelsPerCell, .96f);
            Object.DestroyImmediate(root);
            if (pending == null) return;
            var cam = pending.Camera;
            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            var all = ModelParts.BoundsOf(pending.Copy);
            cam.transform.SetPositionAndRotation(all.center - rotation * Vector3.forward * 100f, rotation);
            var boxes = new Dictionary<string, Rect>();
            float size = .01f;
            foreach (var id in placed)
            {
                var node = pending.Copy.transform.Find(id);
                if (!node) continue;
                var box = new Bounds(node.position, Vector3.zero);
                foreach (var r in node.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                for (var k = 0; k < 8; k++)
                {
                    var c = cam.transform.InverseTransformPoint(box.center + Vector3.Scale(box.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
                }
                boxes[id] = Rect.MinMaxRect(x0, y0, x1, y1);
                size = Mathf.Max(size, Mathf.Abs(y0), Mathf.Abs(y1), Mathf.Abs(x0) / pending.Aspect, Mathf.Abs(x1) / pending.Aspect);
            }
            cam.orthographicSize = size * 1.02f;
            foreach (var pair in boxes)   // camera space to the sheet: RawImage's uv counts from the bottom left
            {
                float hh = cam.orthographicSize, hw = hh * pending.Aspect, m = .04f;
                var r = pair.Value;
                Uv[pair.Key] = Rect.MinMaxRect((r.xMin + hw) / (2f * hw) - m / Columns, (r.yMin + hh) / (2f * hh) - m / rows, (r.xMax + hw) / (2f * hw) + m / Columns, (r.yMax + hh) / (2f * hh) + m / rows);
            }
            if (ShipPicture.CanDraw) cam.Render();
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
