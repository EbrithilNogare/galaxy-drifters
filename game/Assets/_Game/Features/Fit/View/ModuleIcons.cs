using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Fit.View
{
    /// <summary>The 3D pictures of the modules on the Fit screen's list (decisions 2026-12-14: the list shows the modules as 3D items, not flat icons): every module model (data/modules.json <c>model</c>;
    /// Resources/FitModels.asset) rendered once into one sheet from above and the side at the angle of a part on a workbench, lit as the game lights its models. A tile shows a piece of the sheet on a RawImage
    /// (<see cref="TryGet"/>). Each model has a square cell of its own and fills it, and a cell has at least as many pixels as the biggest tile takes on the screen, so no picture is ever shown larger than it was drawn.
    /// Made when a Fit screen opens (again when one needs bigger cells) and released when the last one closes: one camera, one layer of Core.View's picture pool, let go a frame later (a camera's Render only asks for the picture).</summary>
    static class ModuleIcons
    {
        public const string Resource = "FitModels";
        public const int MaxSide = 4096;
        const int Slot = 4, MinColumns = 4;
        /// <summary>The share of its cell a model's longer side takes, and the empty rim round it on the tile (a share of that side).</summary>
        const float Fill = .8f, Margin = .06f;
        /// <summary>How the sheet's camera looks at the models: down by this much, turned this much round them (degrees).</summary>
        const float Pitch = 48f, Yaw = -30f;

        static RenderTexture sheet;
        static readonly Dictionary<string, Rect> Uv = new Dictionary<string, Rect>();
        static ShipPicture pending;
        static int madeFrame, cell;
        /// <summary>The pictures the sheet was made for.</summary>
        static readonly HashSet<string> Asked = new HashSet<string>();
        /// <summary>The screens that show the sheet now.</summary>
        static readonly List<Object> Holders = new List<Object>();

        /// <summary>The pixels a cell needs to be shown <paramref name="tilePixels"/> wide or high without being enlarged, at most what keeps the sheet's longer side inside <see cref="MaxSide"/>.</summary>
        static int CellFor(float tilePixels, int columns, int rows) => Mathf.Min(Mathf.CeilToInt(tilePixels / (Fill * (1f + 2f * Margin))), MaxSide / Mathf.Max(columns, rows));

        /// <summary>Renders the sheet when there is none, or its cells are too small for a tile <paramref name="tilePixels"/> (real pixels of the screen) large. <paramref name="holder"/> shows it until it calls <see cref="Release"/>.</summary>
        public static void Ensure(ViewContext view, Object holder, IReadOnlyList<string> wanted, float tilePixels)
        {
            if (!Holders.Contains(holder)) Holders.Add(holder);
            int columns = Mathf.Max(MinColumns, Mathf.CeilToInt(Mathf.Sqrt(wanted.Count))), rows = Mathf.Max(1, (wanted.Count + columns - 1) / columns);
            var need = CellFor(tilePixels, columns, rows);
            if ((sheet || pending != null) && need <= cell && Asked.IsSupersetOf(wanted)) return;
            var set = Resources.Load<ModelSet>(Resource);
            if (!set) { Debug.LogError($"Fit: Resources/{Resource}.asset is missing: run ProjectSetup (Editor/FitSetup)"); return; }
            Drop();
            Asked.UnionWith(wanted);
            var root = new GameObject("Module sheet");
            var placed = new List<string>();
            foreach (var id in wanted)
            {
                var name = LevelLamps.Model(id, out _);
                var model = set.Find(name);
                if (!model) { Debug.LogError($"Fit: no model \"{name}\" in {Resource}"); continue; }
                var copy = Object.Instantiate(model, root.transform, false);
                copy.name = id;
                placed.Add(id);
            }
            pending = ShipPicture.OfModel(view, root, set.parts, "Module sheet", columns * need, rows * need, .96f, null, MaxSide);
            Object.DestroyImmediate(root);
            if (pending == null) return;
            cell = need;
            var cam = pending.Camera;
            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            cam.transform.SetPositionAndRotation(pending.Copy.transform.position - rotation * Vector3.forward * 100f, rotation);
            float hw = columns * Slot / 2f, hh = rows * Slot / 2f;
            cam.orthographicSize = hh;
            for (var i = 0; i < placed.Count; i++)   // each model into its cell, as large as the cell allows: the camera's plane is the sheet
            {
                var node = pending.Copy.transform.Find(placed[i]);
                if (!node) continue;
                LevelLamps.Model(placed[i], out var level);
                LevelLamps.Show(node.gameObject, level);
                var box = BoxOf(cam, node);
                node.localScale *= Slot * Fill / Mathf.Max(.01f, Mathf.Max(box.width, box.height));
                box = BoxOf(cam, node);
                var at = new Vector2((i % columns - (columns - 1) / 2f) * Slot, ((rows - 1) / 2f - i / columns) * Slot);
                node.position += cam.transform.right * (at.x - box.center.x) + cam.transform.up * (at.y - box.center.y);
                var rim = Margin * Mathf.Max(box.width, box.height);
                float x = box.width / 2f + rim, y = box.height / 2f + rim;   // camera space to the sheet: RawImage's uv counts from the bottom left
                Uv[placed[i]] = Rect.MinMaxRect((at.x - x + hw) / (2f * hw), (at.y - y + hh) / (2f * hh), (at.x + x + hw) / (2f * hw), (at.y + y + hh) / (2f * hh));
            }
            if (ShipPicture.CanDraw) cam.Render();
            sheet = pending.Texture;
            madeFrame = Time.frameCount;
            if (!Application.isPlaying) Settle(true);   // the editor's pictures draw at once
        }

        /// <summary>The box a model takes in the camera's plane, round the camera's axis.</summary>
        static Rect BoxOf(Camera cam, Transform node)
        {
            var box = new Bounds(node.position, Vector3.zero);
            var any = false;
            foreach (var r in node.GetComponentsInChildren<Renderer>())
            {
                if (any) box.Encapsulate(r.bounds); else box = r.bounds;
                any = true;
            }
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            for (var k = 0; k < 8; k++)
            {
                var c = cam.transform.InverseTransformPoint(box.center + Vector3.Scale(box.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary><paramref name="holder"/> shows the sheet no more: with the last one gone its texture is released.</summary>
        public static void Release(Object holder)
        {
            Holders.Remove(holder);
            Holders.RemoveAll(h => !h);   // a screen destroyed in edit mode never called
            if (Holders.Count == 0) Drop();
        }

        /// <summary>Lets go of the sheet there is, to make a bigger one or for good.</summary>
        static void Drop()
        {
            Settle(true);
            Uv.Clear();
            Asked.Clear();
            cell = 0;
            if (!sheet) return;
            sheet.Release();
            Scrap.Kill(sheet);
            sheet = null;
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
