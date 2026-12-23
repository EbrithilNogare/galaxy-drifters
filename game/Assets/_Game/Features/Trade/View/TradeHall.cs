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
    sealed partial class TradeHall : IDisposable
    {
        public const string Models = "TradeModels", Model = "place_trade";
        public const int Slots = 8;
        /// <summary>The camera's tilt from the floor and field of view (degrees); the most a model is grown and the widest it may stand on a pedestal (cells).</summary>
        const float Tilt = 36f, Fov = 34f, MostGrow = 1.8f, MostWide = 1.9f, Pedestal = 1.1f;

        readonly ShipPicture picture;
        readonly ModelSet set;
        readonly Transform room;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly Transform[] anchors = new Transform[Slots], plateNodes = new Transform[Slots];
        readonly GameObject[] items = new GameObject[Slots], plates = new GameObject[Slots];
        readonly string[] stocked = new string[Slots];
        readonly Lamps lamps;
        readonly float top, bottom, counterTop, counterBottom, phoneUnits;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;

        /// <summary>Null when the model list or the hall's model is missing from the build (TradeSetup not run) or no picture layer is free. <paramref name="top"/> and <paramref name="bottom"/>: the shares of the
        /// picture's height the GUI keeps for itself, where no pedestal goes (the counter's: on the Cells tab). <paramref name="phoneUnits"/>: on a phone, how many of the GUI's units the picture is wide (the cards are sized by it); 0 elsewhere.</summary>
        public static TradeHall Make(ViewContext view, int pixelsW, int pixelsH, float top, float bottom, float counterTop, float counterBottom, float phoneUnits)
        {
            var set = TradeScreen.HallModels();
            var model = set ? set.Find(Model) : null;
            if (!model)
            {
                if (!TradeScreen.HallReported) Debug.LogError($"Trade: Resources/{Models}.asset has no {Model}: run TradeSetup (Features/Trade/Editor)");
                TradeScreen.HallReported = true;
                return null;
            }
            var picture = ShipPicture.OfModel(view, model, set.parts, "Trade picture", pixelsW, pixelsH);
            return picture == null ? null : new TradeHall(view, picture, set, top, bottom, counterTop, counterBottom, phoneUnits);
        }

        TradeHall(ViewContext view, ShipPicture picture, ModelSet set, float top, float bottom, float counterTop, float counterBottom, float phoneUnits)
        {
            this.picture = picture; this.set = set; this.top = top; this.bottom = bottom; this.counterTop = counterTop; this.counterBottom = counterBottom; this.phoneUnits = phoneUnits;
            room = picture.Copy.transform;
            room.rotation = Facing(LightTuning.Of(view.Data));
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            for (var i = 0; i < Slots; i++) { anchors[i] = Node("item_" + i); plateNodes[i] = Node("trade_plate_" + i); }
            lamps = Lamps.Of(view.Data, room, room.lossyScale.x, picture.Layer);
            lampTuning = LampTuning.Of(view.Data);
            Frame(top, bottom);
            BuildStage();
            for (var i = 0; i < Slots; i++) Lit(i, false);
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
            for (var i = 0; i < Slots; i++) { if (counter && i != cellSlot && i != partSlot) continue; if (anchors[i]) Add(PedestalBox(i)); if (plateNodes[i] && plateNodes[i].GetComponentInChildren<Renderer>() is { } r) Add(r.bounds); }
            if (!counter && phoneUnits <= 0f && Node("sell_ore") is { } ore) Add(new Bounds(ore.position, Vector3.one * room.lossyScale.x));   // the scanner's tray: its ring may run up behind the GUI; a phone frames the goods alone, closer
            if (first) box = ModelParts.BoundsOf(picture.Copy);
            var forward = Vector3.down * Mathf.Sin(Tilt * Mathf.Deg2Rad) + Back() * Mathf.Cos(Tilt * Mathf.Deg2Rad);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var corners = Corners(box);
            float x0 = counter ? .11f : .02f, x1 = 1f - x0, y0 = bottom, y1 = 1f - top;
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
            cam.nearClipPlane = distance * .3f; cam.farClipPlane = distance * 3f;   // the hall is all within: a thin lit line on the floor (a ring, a rim) then stays on its surface, not dashed by depth noise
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
            Lit(slot, id != null && anchors[slot]);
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

        // ---- where things are

        /// <summary>The box a pedestal with what stands on it, its plate and its card takes in the picture: x 0..1 from the left, y 0..1 from the top; a zero rect when the hall has no such pedestal.</summary>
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
            var card = CardBox(slot);
            if (card != Rect.zero) { x0 = Mathf.Min(x0, card.xMin); x1 = Mathf.Max(x1, card.xMax); y0 = Mathf.Min(y0, card.yMin); y1 = Mathf.Max(y1, card.yMax); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>Which pedestal a press at (x, y) of the picture (0..1 from the top left) hits: the one whose card is under it (cards never overlap); else the nearest whose box, grown to at least <paramref name="minW"/> × <paramref name="minH"/> (shares of the picture) round its middle,
        /// holds the press; only pedestals <paramref name="open"/> says yes to; -1 when none.</summary>
        public int Hit(float x, float y, float minW, float minH, Func<int, bool> open)
        {
            var best = -1;
            var near = float.MaxValue;
            for (var i = 0; i < Slots; i++) if (open(i) && CardBox(i).Contains(new Vector2(x, y))) return i;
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
            if (rack) Kill(rack);
            if (heap) Kill(heap);
            lamps.Dispose();
            DisposeStage();
            picture.Dispose();
        }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}
