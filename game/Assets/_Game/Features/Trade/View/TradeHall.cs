using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Trade.View
{
    /// <summary>The 3D picture of the Trade screen (card trade-3d, the user's pick "Pedestal hall"): place_trade.glb (art/specs/place_trade.md) from <see cref="ModelSet"/> Resources/TradeModels.asset (Features/Trade/Editor/TradeSetup),
    /// finished like every model (Core.View's <see cref="ShipPicture.OfModel"/>), lit by its own lamps (Core.View's <see cref="Lamps"/>: light_hall_&lt;n&gt;, light_cool_&lt;n&gt;), seen by a perspective camera from the front and above,
    /// framed on the pedestals and the scanner's tray. On pedestal n (anchor item_n) stands a module's real model, the one the Fit screen draws (<see cref="Stock"/>); over the plate face trade_plate_n lies a world-space canvas, parented in
    /// the room, on the picture's layer, with the module's name, mark and price (<see cref="Plate"/>). It says which pedestal a press hits (<see cref="Hit"/>), every target at least as large as asked.</summary>
    sealed class TradeHall : IDisposable
    {
        public const string Models = "TradeModels", Model = "place_trade";
        public const int Slots = 8;
        /// <summary>The camera's tilt from the floor and field of view (degrees); a plate canvas's width in its own units; the most a model is grown and the widest it may stand on a pedestal (cells).</summary>
        const float Tilt = 36f, Fov = 34f, PlateW = 100f, MostGrow = 1.25f, MostWide = 1.9f, Pedestal = 1.1f;

        readonly ShipPicture picture;
        readonly ModelSet set;
        readonly Transform room;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly Transform[] anchors = new Transform[Slots], plateNodes = new Transform[Slots];
        readonly GameObject[] items = new GameObject[Slots], plates = new GameObject[Slots];
        readonly string[] stocked = new string[Slots];
        readonly Lamps lamps;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;

        /// <summary>Null when the model list or the hall's model is missing from the build (TradeSetup not run) or no picture layer is free. <paramref name="top"/> and <paramref name="bottom"/>: the shares of the
        /// picture's height the GUI keeps for itself, where no pedestal goes.</summary>
        public static TradeHall Make(ViewContext view, int pixelsW, int pixelsH, float top, float bottom)
        {
            var set = Resources.Load<ModelSet>(Models);
            var model = set ? set.Find(Model) : null;
            if (!model) { Debug.LogError($"Trade: Resources/{Models}.asset has no {Model}: run TradeSetup (Features/Trade/Editor)"); return null; }
            var picture = ShipPicture.OfModel(view, model, set.parts, "Trade picture", pixelsW, pixelsH);
            return picture == null ? null : new TradeHall(view, picture, set, top, bottom);
        }

        TradeHall(ViewContext view, ShipPicture picture, ModelSet set, float top, float bottom)
        {
            this.picture = picture; this.set = set;
            room = picture.Copy.transform;
            room.rotation = Facing(LightTuning.Of(view.Data));
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            for (var i = 0; i < Slots; i++) { anchors[i] = Node("item_" + i); plateNodes[i] = Node("trade_plate_" + i); }
            lamps = Lamps.Of(view.Data, room, room.lossyScale.x, picture.Layer);
            Frame(top, bottom);
        }

        Transform Node(string name) => nodes.TryGetValue(name, out var t) ? t : null;

        /// <summary>A quarter turn of the hall so the game's sun (data/light.json) shines from behind the camera, as the Lab's room is turned: facing into it the floors mirror a broad glare.</summary>
        static Quaternion Facing(LightTuning light)
        {
            var travel = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f) * Vector3.forward;
            var yaw = Mathf.Atan2(-travel.x, -travel.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f);
        }

        /// <summary>Where the back of the hall is (from the pedestals toward the scanner), flat on the floor.</summary>
        Vector3 Back()
        {
            var middle = Vector3.zero; var n = 0;
            foreach (var a in anchors) if (a) { middle += a.position; n++; }
            var scanner = Node("trade_scanner");
            var back = n > 0 && scanner ? scanner.position - middle / n : room.rotation * Vector3.back;
            back.y = 0f;
            return back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.forward;
        }

        /// <summary>The camera in front of the hall, tilted down, at the distance and aim that make the pedestals, their plates and the scanner's tray fill the picture but for the GUI's bands. A few rounds of measuring and correcting.</summary>
        void Frame(float top, float bottom)
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            var dark = FrameStyle.Screen.Fill;
            cam.backgroundColor = new Color32(dark.r, dark.g, dark.b, 255);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var box = new Bounds(room.position, Vector3.zero);
            var first = true;
            void Add(Bounds b) { if (first) { box = b; first = false; } else box.Encapsulate(b); }
            for (var i = 0; i < Slots; i++) { if (anchors[i]) Add(PedestalBox(i)); if (plateNodes[i] && plateNodes[i].GetComponentInChildren<Renderer>() is { } r) Add(r.bounds); }
            if (Node("sell_ore") is { } ore) Add(new Bounds(ore.position, Vector3.one * room.lossyScale.x));   // the scanner's tray: its ring may run up behind the GUI
            if (first) box = ModelParts.BoundsOf(picture.Copy);
            var forward = Vector3.down * Mathf.Sin(Tilt * Mathf.Deg2Rad) + Back() * Mathf.Cos(Tilt * Mathf.Deg2Rad);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var corners = Corners(box);
            float x0 = .02f, x1 = .98f, y0 = bottom, y1 = 1f - top;
            var target = box.center;
            var distance = box.size.magnitude * 1.5f;
            var tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            for (var round = 0; round < 24; round++)
            {
                cam.transform.position = target - forward * distance;
                float lx = 1f, hx = 0f, ly = 1f, hy = 0f;
                foreach (var c in corners)
                {
                    var v = picture.Where(c);   // y from the top
                    lx = Mathf.Min(lx, v.x); hx = Mathf.Max(hx, v.x); ly = Mathf.Min(ly, 1f - v.y); hy = Mathf.Max(hy, 1f - v.y);
                }
                var grow = Mathf.Max((hx - lx) / (x1 - x0), (hy - ly) / (y1 - y0));
                var across = 2f * distance * tan;
                target -= cam.transform.right * (((x0 + x1) - (lx + hx)) * 0.5f * across * cam.aspect) + cam.transform.up * (((y0 + y1) - (ly + hy)) * 0.5f * across);
                distance *= Mathf.Lerp(1f, grow, 0.8f);
            }
            cam.transform.position = target - forward * distance;
        }

        static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (var i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            return c;
        }

        /// <summary>The pedestal's top and the room over it a module may take, in the world.</summary>
        Bounds PedestalBox(int slot)
        {
            var cell = room.lossyScale.x;
            var a = anchors[slot].position;
            var b = new Bounds(a + Vector3.up * (.5f * cell), new Vector3(2f * Pedestal * cell, 2f * cell, 2f * Pedestal * cell));
            b.Encapsulate(a + Vector3.down * a.y);   // down to the floor: the pedestal's body
            return b;
        }

        // ---- what stands on the pedestals

        /// <summary>Puts the model <paramref name="id"/> on pedestal <paramref name="slot"/> (null: nothing), its foot on the pedestal's top, turned a little toward the camera, grown or shrunk to fit. Cheap when it stands there already.</summary>
        public void Stock(int slot, string id)
        {
            if (slot < 0 || slot >= Slots || stocked[slot] == id && (id == null || items[slot])) return;
            stocked[slot] = id;
            if (items[slot]) Kill(items[slot]);
            items[slot] = null;
            dirty = 2;
            if (id == null || !anchors[slot]) return;
            var model = set ? set.Find(id) : null;
            if (!model) { Debug.LogError($"Trade: no model \"{id}\" in {Models}: run TradeSetup"); return; }
            var go = UnityEngine.Object.Instantiate(model, room, false);
            go.name = "Item " + slot + " " + id;
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var cell = room.lossyScale.x;
            go.transform.rotation = room.rotation * Quaternion.Euler(0f, slot % 2 == 0 ? 25f : -25f, 0f);
            var size = ModelParts.BoundsOf(go).size / cell;
            var wide = Mathf.Max(size.x, size.z, .01f);
            go.transform.localScale = Vector3.one * Mathf.Min(MostGrow, MostWide / wide);
            var box = ModelParts.BoundsOf(go);
            go.transform.position += anchors[slot].position - new Vector3(box.center.x, box.min.y, box.center.z);
            items[slot] = go;
        }

        /// <summary>The words on a pedestal's plate: <paramref name="title"/> (null: a dark plate with no words) and the price, each in its colour. The canvas lies over the plate's face, a hair in front of it, facing the camera.</summary>
        public void Plate(int slot, string title, string price, Color32 titleColour, Color32 priceColour)
        {
            if (slot < 0 || slot >= Slots) return;
            if (plates[slot]) Kill(plates[slot]);
            plates[slot] = null;
            dirty = 2;
            if (title == null || !plateNodes[slot] || plateNodes[slot].GetComponentInChildren<MeshFilter>() is not { } mf || !mf.sharedMesh) return;
            var local = mf.sharedMesh.bounds;   // the bounds, not the vertices: an imported mesh is not readable in a build
            var world = Corners(local);
            for (var i = 0; i < world.Length; i++) world[i] = mf.transform.TransformPoint(world[i]);
            var centre = mf.transform.TransformPoint(local.center);
            var e = local.extents;
            var thin = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;   // the quad is flat across its thinnest axis
            var normal = mf.transform.TransformDirection(thin).normalized;
            if (Vector3.Dot(normal, picture.Camera.transform.position - centre) < 0f) normal = -normal;
            var up = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (up.sqrMagnitude < 1e-6f) up = picture.Camera.transform.up;
            var rotation = Quaternion.LookRotation(-normal, up.normalized);
            Vector3 right = rotation * Vector3.right, top = rotation * Vector3.up;
            float w0 = float.MaxValue, w1 = float.MinValue, h0 = float.MaxValue, h1 = float.MinValue;
            foreach (var p in world) { var d = p - centre; w0 = Mathf.Min(w0, Vector3.Dot(d, right)); w1 = Mathf.Max(w1, Vector3.Dot(d, right)); h0 = Mathf.Min(h0, Vector3.Dot(d, top)); h1 = Mathf.Max(h1, Vector3.Dot(d, top)); }
            float width = w1 - w0, height = h1 - h0;
            if (width <= 0f || height <= 0f) return;
            var go = new GameObject("Plate " + slot, typeof(RectTransform));
            go.transform.SetParent(room, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            float ph = Mathf.Round(PlateW * height / width);
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(PlateW, ph);
            go.transform.SetPositionAndRotation(centre + right * ((w0 + w1) / 2f) + top * ((h0 + h1) / 2f) + normal * (.01f * room.lossyScale.x), rotation);
            go.transform.localScale = Vector3.one * (width / PlateW / room.lossyScale.x);
            var size = Mathf.Min(1.3f, (PlateW - 8f) / Mathf.Max(1f, UiFont.Width(title, 1f)));
            Kit.Text(rt, title, PlateW / 2f, ph * .3f - UiFont.Cap * size / 2f, titleColour, size, .5f);
            var big = Mathf.Min(1.6f, (PlateW - 8f) / Mathf.Max(1f, UiFont.Width(price, 1f)));
            Kit.Text(rt, price, PlateW / 2f, ph * .7f - UiFont.Cap * big / 2f, priceColour, big, .5f);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            plates[slot] = go;
        }

        // ---- where things are

        /// <summary>The box a pedestal with what stands on it and its plate takes in the picture: x 0..1 from the left, y 0..1 from the top; a zero rect when the hall has no such pedestal.</summary>
        public Rect Box(int slot)
        {
            if (slot < 0 || slot >= Slots || !anchors[slot]) return Rect.zero;
            var b = PedestalBox(slot);
            if (items[slot]) b.Encapsulate(ModelParts.BoundsOf(items[slot]));
            if (plateNodes[slot] && plateNodes[slot].GetComponentInChildren<Renderer>() is { } r) b.Encapsulate(r.bounds);
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            foreach (var c in Corners(b))
            {
                var v = picture.Where(c);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>Which pedestal a press at (x, y) of the picture (0..1 from the top left) hits: the nearest whose box, grown to at least <paramref name="minW"/> × <paramref name="minH"/> (shares of the picture) round its middle,
        /// holds the press; only pedestals <paramref name="open"/> says yes to; -1 when none.</summary>
        public int Hit(float x, float y, float minW, float minH, Func<int, bool> open)
        {
            var best = -1;
            var near = float.MaxValue;
            for (var i = 0; i < Slots; i++)
            {
                if (!open(i)) continue;
                var r = Grown(Box(i), minW, minH);
                if (!r.Contains(new Vector2(x, y))) continue;
                var d = (r.center - new Vector2(x, y)).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        public static Rect Grown(Rect r, float minW, float minH)
        {
            float w = Mathf.Max(r.width, minW), h = Mathf.Max(r.height, minH);
            return new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h);
        }

        /// <summary>Renders the picture when something changed (twice: a canvas made this frame builds its words late), or always (<paramref name="force"/>).</summary>
        public void Draw(bool force = false)
        {
            if (dirty <= 0 && !force) return;
            dirty = Mathf.Max(0, dirty - 1);
            Canvas.ForceUpdateCanvases();
            if (ShipPicture.CanDraw) picture.Camera.Render();
        }

        public void Dispose()
        {
            for (var i = 0; i < Slots; i++) { if (items[i]) Kill(items[i]); if (plates[i]) Kill(plates[i]); }
            lamps.Dispose();
            picture.Dispose();
        }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}
