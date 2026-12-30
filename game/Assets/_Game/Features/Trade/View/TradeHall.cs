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
    /// <summary>The 3D picture of the Trade screen (card #441, the user's pick "Crane line"): place_trade.glb (art/specs/place_trade.md) from <see cref="ModelSet"/> Resources/TradeModels.asset (Features/Trade/Editor/TradeSetup),
    /// finished like every model (Core.View's <see cref="ShipPicture.OfModel"/>), lit by its own lamps (Core.View's <see cref="Lamps"/>: light_hall_&lt;n&gt;, light_cool_&lt;n&gt;), seen by a perspective camera from the front and above,
    /// framed on the platforms. On platform n (anchor item_n) stands a module's real model, the one the Fit screen draws (<see cref="Stock"/>); over the plate face trade_plate_n lies a world-space canvas on the picture's layer
    /// with the module's name, mark and price (<see cref="Plate"/>, TradeHall.Plates.cs). What moves (the sway, a platform pulled up) is in TradeHall.Crane.cs, the Earth and the stars in TradeHall.Sky.cs, the lamps and the marks in TradeHall.Stage.cs.
    /// It says which platform a press hits (<see cref="Hit"/>), every target at least as large as asked, always where the platform rests.</summary>
    sealed partial class TradeHall : IDisposable
    {
        public const string Models = "TradeModels", Model = "place_trade";
        /// <summary>Platforms: the first <see cref="BuySlots"/> are the station's shop (two rows of four, the model's own), the rest the hold on the Sell side (two rows of five, TradeHall.Sides.cs).</summary>
        public const int BuySlots = 8, SellSlots = 10, Slots = BuySlots + SellSlots;
        /// <summary>The camera's tilt from the floor and field of view (degrees); the most a model is grown; the most it may take of a platform across and in depth, and stand high (cells).</summary>
        const float Tilt = 36f, Fov = 34f, MostGrow = 2f, MostWide = 2.6f, MostDeep = 2.15f, MostHigh = 1.6f;
        /// <summary>The model's metres in one cell (design/gdd-data.js art.scale.cell), and a platform's size in metres: across, in depth, and how far over it the framing keeps room for the goods.</summary>
        const float CellMetres = 7.27f, PlatformWide = 24f, PlatformDeep = 18f, GoodsHigh = 7f;

        readonly ShipPicture picture;
        readonly GD.Data.DataSet data;
        readonly ModelSet set;
        readonly Transform room;
        readonly Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
        readonly Transform[] anchors = new Transform[Slots], plateNodes = new Transform[Slots];
        readonly GameObject[] items = new GameObject[Slots], plates = new GameObject[Slots];
        readonly string[] stocked = new string[Slots];
        readonly Lamps lamps;
        readonly float unitsWide;
        readonly bool big;
        int dirty = 2;

        public RenderTexture Texture => picture.Texture;

        /// <summary>Null when the model list or the hall's model is missing from the build (TradeSetup not run) or no picture layer is free. <paramref name="top"/>, <paramref name="buyFoot"/> and <paramref name="sellFoot"/>: the shares of the
        /// picture's height the GUI keeps for itself, where no platform goes. <paramref name="unitsWide"/>: how many of the GUI's units the picture is wide (the plates' words are sized by it); <paramref name="big"/>: on a phone.</summary>
        public static TradeHall Make(ViewContext view, int pixelsW, int pixelsH, float top, float buyFoot, float sellFoot, float unitsWide, bool big)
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
            return picture == null ? null : new TradeHall(view, picture, set, top, buyFoot, sellFoot, unitsWide, big);
        }

        TradeHall(ViewContext view, ShipPicture picture, ModelSet set, float top, float buyFoot, float sellFoot, float unitsWide, bool big)
        {
            this.picture = picture; this.set = set; this.unitsWide = unitsWide; this.big = big;
            data = view.Data;
            room = picture.Copy.transform;
            room.rotation = ShipPicture.RoomTurn;
            Extend();
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            for (var i = 0; i < Slots; i++) { anchors[i] = Node("item_" + i); plateNodes[i] = Node("trade_plate_" + i); }
            lamps = Lamps.Of(view.Data, room, room.lossyScale.x, picture.Layer);
            lampTuning = LampTuning.Of(view.Data);
            Frame(Buying, top, buyFoot);
            Frame(Selling, top, sellFoot);
            Face(Buying);
            var glow = FindMaterial("trim_glow");
            Hang();
            BuildSky();
            BuildStage(glow);
            for (var i = 0; i < Slots; i++) Lit(i, false);
        }

        /// <summary>A metre of the model in the world.</summary>
        float Metre => room.lossyScale.x / CellMetres;

        Transform Node(string name) => nodes.TryGetValue(name, out var t) ? t : null;

        /// <summary>Which way the back row is from the front row (platforms 4 to 7 behind 0 to 3), flat.</summary>
        Vector3 Back()
        {
            var back = Vector3.zero;
            for (var i = 0; i < BuySlots / 2; i++) if (anchors[i] && anchors[i + BuySlots / 2]) back += anchors[i + BuySlots / 2].position - anchors[i].position;
            back.y = 0f;
            return back.sqrMagnitude > 1e-6f ? back.normalized : room.rotation * Vector3.back;
        }

        /// <summary>The camera in front of one side of the hall, tilted down, at the distance and aim that make its platforms with their goods and plates fill the picture but for the GUI's bands. A few rounds of measuring and correcting.</summary>
        void Frame(int side, float top, float bottom)
        {
            var cam = picture.Camera;
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            cam.backgroundColor = Palette.Space;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f;
            if (WorldLook.Grades) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var corners = new List<Vector3>();
            for (var i = 0; i < Slots; i++) { if (SideOf(i) != side) continue; if (anchors[i]) corners.AddRange(Corners(PlatformBox(i))); if (PlateFace(i) is { } r) corners.AddRange(Corners(r.bounds)); }
            var all = Corners(ModelParts.BoundsOf(picture.Copy));
            if (corners.Count == 0) corners.AddRange(all);
            var box = new Bounds(corners[0], Vector3.zero);
            foreach (var c in corners) box.Encapsulate(c);
            var forward = Vector3.down * Mathf.Sin(Tilt * Mathf.Deg2Rad) + Back() * Mathf.Cos(Tilt * Mathf.Deg2Rad);
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            float x0 = .02f, x1 = 1f - x0, y0 = bottom, y1 = 1f - top;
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
            var deep = distance;   // the stars are far behind the platforms
            foreach (var c in all) deep = Mathf.Max(deep, Vector3.Dot(c - cam.transform.position, forward));
            eyes[side] = cam.transform.position;
            nearest = Mathf.Min(nearest, distance * .3f); farthest = Mathf.Max(farthest, deep * 1.1f);
            cam.nearClipPlane = nearest; cam.farClipPlane = farthest;
        }

        static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (var i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            return c;
        }

        /// <summary>The platform and the room over it that goods take, in the world.</summary>
        Bounds PlatformBox(int slot)
        {
            var side = Mathf.Abs(Back().x) > .5f;   // the hall stands in quarter turns
            return new Bounds(anchors[slot].position + Vector3.up * (GoodsHigh * .5f * Metre), new Vector3(side ? PlatformDeep : PlatformWide, GoodsHigh, side ? PlatformWide : PlatformDeep) * Metre);
        }

        /// <summary>The yellow face of a platform's freight plate, or null.</summary>
        Renderer PlateFace(int slot) => plateNodes[slot] ? plateNodes[slot].GetComponentInChildren<Renderer>() : null;

        // ---- what stands on the platforms

        /// <summary>Whether that model at that level (null: nothing) stands on a platform now.</summary>
        public bool Has(int slot, string id, int level) => stocked[slot] == LevelLamps.Key(id, level);

        /// <summary>Puts the model <paramref name="id"/> on platform <paramref name="slot"/> (null: nothing), its foot on the deck, turned a little toward the camera, grown or shrunk to fit. Cheap when it stands there already.</summary>
        public void Stock(int slot, string id, int level = 0)
        {
            if (slot < 0 || slot >= Slots || stocked[slot] == LevelLamps.Key(id, level) && (id == null || items[slot])) return;
            stocked[slot] = LevelLamps.Key(id, level);
            if (items[slot]) Drop(items[slot]);
            items[slot] = null;
            dirty = 2;
            Lit(slot, id != null && anchors[slot]);
            if (id == null || !anchors[slot]) return;
            var model = set ? set.Find(id) : null;
            if (!model) { Debug.LogError($"Trade: no model \"{id}\" in {Models}: run TradeSetup"); return; }
            var go = UnityEngine.Object.Instantiate(model, pivots[slot], false);
            go.name = "Item " + slot + " " + id;
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            LevelLamps.Show(go, level);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var cell = room.lossyScale.x;
            go.transform.rotation = room.rotation * Quaternion.Euler(0f, slot % 2 == 0 ? 25f : -25f, 0f);
            var size = ModelParts.BoundsOf(go).size / cell;
            var side = Mathf.Abs(Back().x) > .5f;
            float wide = Mathf.Max(side ? size.z : size.x, .01f), deep = Mathf.Max(side ? size.x : size.z, .01f);
            go.transform.localScale = Vector3.one * Mathf.Min(MostGrow, MostWide / wide, MostDeep / deep, MostHigh / Mathf.Max(size.y, .01f));
            var box = ModelParts.BoundsOf(go);
            go.transform.position += anchors[slot].position - new Vector3(box.center.x, box.min.y, box.center.z);
            items[slot] = go;
        }

        // ---- where things are

        /// <summary>The box a platform with what stands on it and its plate takes in the picture while it rests: x 0..1 from the left, y 0..1 from the top; a zero rect when the hall has no such platform.</summary>
        public Rect Box(int slot)
        {
            Rest();
            var r = BoxNow(slot);
            Place();
            return r;
        }

        Rect BoxNow(int slot)
        {
            if (slot < 0 || slot >= Slots || !anchors[slot]) return Rect.zero;
            Face(SideOf(slot));
            var b = PlatformBox(slot);
            if (items[slot]) b.Encapsulate(ModelParts.BoundsOf(items[slot]));
            if (PlateFace(slot) is { } r) b.Encapsulate(r.bounds);
            var box = InPicture(Corners(b));
            var card = CardNow(slot);
            return card == Rect.zero ? box : Rect.MinMaxRect(Mathf.Min(box.xMin, card.xMin), Mathf.Min(box.yMin, card.yMin), Mathf.Max(box.xMax, card.xMax), Mathf.Max(box.yMax, card.yMax));
        }

        /// <summary>The smallest box round these points of the world in the picture (0..1 from the top left).</summary>
        Rect InPicture(Vector3[] points)
        {
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            foreach (var p in points)
            {
                var v = picture.Where(p);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>Which platform a press at (x, y) of the picture (0..1 from the top left) hits: the one whose plate is under it (plates never overlap); else the nearest whose box, grown to at least <paramref name="minW"/> × <paramref name="minH"/> (shares of the picture) round its middle,
        /// holds the press; only platforms <paramref name="open"/> says yes to; -1 when none. Measured where the platforms rest: neither the sway nor one pulled up moves a target.</summary>
        public int Hit(float x, float y, float minW, float minH, Func<int, bool> open)
        {
            Rest();
            var hit = HitNow(new Vector2(x, y), minW, minH, open);
            Place();
            return hit;
        }

        int HitNow(Vector2 at, float minW, float minH, Func<int, bool> open)
        {
            var best = -1;
            var near = float.MaxValue;
            for (var i = 0; i < Slots; i++) if (open(i) && CardNow(i).Contains(at)) return i;
            for (var i = 0; i < Slots; i++)
            {
                if (!open(i)) continue;
                var r = Grown(BoxNow(i), minW, minH);
                if (!r.Contains(at)) continue;
                var d = (r.center - at).sqrMagnitude;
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
            if (dirty > 0) Canvas.ForceUpdateCanvases();
            dirty = Mathf.Max(0, dirty - 1);
            sinceDrawn = 0f;
            if (ShipPicture.CanDraw) picture.Camera.Render();
        }

        public void Dispose()
        {
            for (var i = 0; i < Slots; i++) { if (items[i]) Scrap.Kill(items[i]); if (plates[i]) Scrap.Kill(plates[i]); }
            lamps.Dispose();
            DisposeStage();
            DisposeSky();
            DisposeHeaps();
            picture.Dispose();
        }
    }
}
