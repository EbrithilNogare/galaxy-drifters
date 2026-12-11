using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The map in the top right corner (design/hud.js radar) and the place name under it: a hexagon plate with the zone's colour as its border, the ships round you as
    /// grey (calm) or orange (angry) dots, you in the middle in cyan, the station as a large grey circle, and no resources. The side of the plate that faces the station is light
    /// blue, not while you are over the station. Pressing it does nothing yet (the galaxy map comes later) but never flies the ship.</summary>
    sealed class MapPanel
    {
        static readonly Color32 Black = Palette.Outline, Neutral = Palette.Hex("#aab4c4"), Angry = Palette.Hex("#ff9f3a"), Me = Palette.Hex("#5fe0ff"),
            StationGrey = Palette.Hex("#5d6676"), Lit = Palette.Hex("#d4f5ff");

        readonly List<MapMark> marks = new List<MapMark>();
        readonly List<(int x, int y, int w, int h, Color32 c)> staged = new List<(int, int, int, int, Color32)>();
        PixelRects layer;
        int w, h, z;
        float range;
        int shown = int.MinValue;

        /// <summary>True when the player is inside the station's circle (the menu then offers Trade and Garage).</summary>
        public bool OverStation { get; private set; }

        public static MapPanel Build(UiRoot root, HudSlots slots, float range)
        {
            var self = new MapPanel { range = range, z = root.Big ? 2 : 1, w = MenuRow.MapWidth(root.Big), h = MenuRow.MapHeight(root.Big) };
            int x = MenuRow.MapX(root.Width, root.Big), y = MenuRow.Margin;
            var zone = slots.PlaceName != null ? slots.PlaceColor : Palette.Hex("#8793a8");
            var plate = Kit.Plate(root.Art, x, y, self.w, self.h, new FrameStyle(zone, zone, Palette.Hex("#07131ee8")));
            plate.raycastTarget = true;   // the galaxy map will open from here
            var layerRect = Kit.Rect("Map", plate.transform, 0, 0, self.w, self.h);
            self.layer = layerRect.gameObject.AddComponent<PixelRects>();
            self.layer.raycastTarget = false;
            if (slots.PlaceName != null)
            {
                int lw = PixelFont.Width(PixelFont.Normalize(slots.PlaceName), self.z) + (root.Big ? 39 : 24);
                Kit.Banner(root.Art, slots.PlaceName, Mathf.Min(x + self.w / 2, root.Width - MenuRow.Margin - lw / 2f), y + self.h + 1, zone, root.Big ? 2 : 1).name = "Place";
            }
            return self;
        }

        public void Draw(Simulation sim, HudSlots slots, int player)
        {
            var world = sim.World;
            if (!world.Bodies.Has(player)) return;
            var me = world.Bodies.Get(player).Pos;
            float k = h / 2f - 4;
            staged.Clear();
            marks.Clear();
            slots.CollectMarks(sim, player, marks);
            Vec2 station = default; float stationR = 0;
            var haveStation = false;
            foreach (var m in marks)
                if (m.Kind == MapKind.Station) { station = m.Pos - me; stationR = m.Radius; haveStation = true; break; }
            OverStation = haveStation && station.Length <= stationR;
            if (haveStation) Disc(station.X / range * k, -station.Y / range * k, stationR / range * k);
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                var d = world.Bodies.Get(id).Pos - me;
                Dot(d.X / range * k, -d.Y / range * k, slots.IsAngry(sim, id) ? Angry : Neutral);
            }
            Dot(0, 0, Me);
            if (haveStation && !OverStation) Highlight(station.X / range, -station.Y / range);
            Apply();
        }

        /// <summary>The station's circle clipped to the plate (hud.js: one row at a time).</summary>
        void Disc(float a, float b, float r)
        {
            for (float j = -h / 2f + 3; j < h / 2f - 3; j++)
            {
                float q = r * r - (j - b) * (j - b), side = Side(j);
                int l = Pixel.Round(Mathf.Max(a - Mathf.Sqrt(Mathf.Max(q, 0)), -side)), e = Pixel.Round(Mathf.Min(a + Mathf.Sqrt(Mathf.Max(q, 0)), side));
                if (q > 0 && e > l) staged.Add((w / 2 + l, h / 2 + (int)j, e - l, 1, StationGrey));
            }
        }

        float Side(float j) => w / 2f - 4 - Mathf.Abs(j) / 2f;

        /// <summary>A ship: a black 5 × 5 with its colour 3 × 3 inside, left out when it is outside the hexagon.</summary>
        void Dot(float a, float b, Color32 c)
        {
            int px = Pixel.Round(a), py = Pixel.Round(b);
            if (Mathf.Abs(py) > h / 2f - 6 || Mathf.Abs(px) > Side(py) - 2) return;
            staged.Add((w / 2 + px - 2, h / 2 + py - 2, 5, 5, Black));
            staged.Add((w / 2 + px - 1, h / 2 + py - 1, 3, 3, c));
        }

        /// <summary>The side of the hexagon the station lies toward, light blue (hud.js): the six sides counted clockwise from the top.</summary>
        void Highlight(float sx, float sy)
        {
            int n = Pixel.Round((Mathf.Atan2(sy, sx) * Mathf.Rad2Deg + 450f) / 60f) % 6, t2 = 2 + z;
            for (int j = 1; j < h - 1; j++)
            {
                int t = Shapes.Tip(j, h);
                var up = j < h / 2;
                if (n == 0 ? j <= t2 : n == 3 && j >= h - 1 - t2) staged.Add((t + 1, j, w - 2 * t - 2, 1, Lit));
                else if (n == (up ? 1 : 2)) staged.Add((w - t - 1 - t2, j, t2, 1, Lit));
                else if (n == (up ? 5 : 4)) staged.Add((t + 1, j, t2, 1, Lit));
            }
        }

        /// <summary>Redraws the layer only when something moved by a pixel.</summary>
        void Apply()
        {
            var hash = 17;
            foreach (var r in staged) hash = hash * 31 + (r.x * 1009 + r.y) * 31 + r.w * 7 + r.h + r.c.r * 3 + r.c.g;
            if (hash == shown) return;
            shown = hash;
            layer.Clear();
            foreach (var r in staged) layer.Add(r.x, r.y, r.w, r.h, r.c);
        }
    }
}
