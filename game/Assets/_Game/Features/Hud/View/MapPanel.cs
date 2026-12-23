using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The map in the top right corner and the place name under it: a hexagon of glass standing on a point (decisions 2026-12-13: the HUD keeps hexagons) with a line of light in the zone's colour, the ships round you as grey (calm) or orange
    /// (angry) dots (in a dark system only those you see), you in the middle in cyan, the station as a large grey disc, and no resources. The side of the rim that faces the station is coloured while you are away from it (over it the amber keys
    /// of the menu say so). On a phone the place has no name here: the rim's colour is its zone. Pressing it opens the Map screen; it never flies the ship.</summary>
    sealed class MapPanel
    {
        static readonly Color32 Me = Palette.Holo, StationGrey = Palette.Hex("#5d6676");   // a dot's colour: Palette.DotOf

        readonly List<MapMark> marks = new List<MapMark>();
        readonly List<Image> dots = new List<Image>();
        RectTransform inside;
        Image station, toward, me;
        int d, w, side = -1;
        float range, line;
        static float Line(bool big) => big ? 2.5f : 2f;

        /// <summary>The side of the rim that is lit (0 to 5, clockwise from the top point), -1 when none is (the tests).</summary>
        public int Side => toward.enabled ? side : -1;

        /// <summary>True when the player is inside the station's circle (the menu then offers Trade and Garage).</summary>
        public bool OverStation { get; private set; }

        public static MapPanel Build(UiRoot root, HudSlots slots, float range, System.Action open)
        {
            var big = root.Big;
            var self = new MapPanel { range = range, d = MenuRow.MapSize(big), w = MenuRow.MapWidth(big) };
            int x = MenuRow.MapX(root.Width, big), y = MenuRow.Margin, d = self.d, w = self.w;
            var zone = slots.PlaceName != null ? slots.PlaceColor : Palette.Holo;
            var rt = Kit.Rect("Map", root.Art, x, y, w, d);
            var glass = rt.gameObject.AddComponent<Image>();
            glass.sprite = Frames.Hex(d, new FrameStyle(Palette.A(Palette.Glass, .85f), Palette.A(Palette.Glass, .85f)));
            glass.alphaHitTestMinimumThreshold = .1f;
            rt.gameObject.AddComponent<Button>().onClick.AddListener(() => open());   // the Map opens from here
            var mask = rt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            self.inside = Kit.Rect("Inside", rt, 0, 0, w, d);
            self.station = self.Disc(StationGrey, 10);
            for (var r = 1; r < 3; r++)   // range lines, faint hexagons
            {
                var hh = Mathf.RoundToInt(d * (1 - r / 3f));
                var ring = Kit.Rect("Range", self.inside, (w - Frames.HexWidth(hh)) / 2f, (d - hh) / 2f, Frames.HexWidth(hh), hh).gameObject.AddComponent<Image>();
                ring.sprite = Frames.HexRing(hh, 1f); ring.color = Palette.A(Palette.Holo, .14f); ring.raycastTarget = false;
            }
            self.me = self.Disc(Me, big ? 7 : 5);
            self.me.name = "You";
            self.Place(self.me, 0f, 0f, big ? 7 : 5);   // always the middle
            var rim = Kit.Rect("Rim", root.Art, x, y, w, d).gameObject.AddComponent<Image>();
            rim.sprite = Frames.HexRing(d, Line(big)); rim.color = Palette.A(zone, .85f); rim.raycastTarget = false;
            self.toward = Kit.Rect("Toward", root.Art, x, y, w, d).gameObject.AddComponent<Image>();   // the rim itself, one side of it in another colour
            self.toward.color = Palette.Hex("#d4f5ff"); self.toward.raycastTarget = false; self.toward.enabled = false;
            self.line = Line(big);
            if (slots.PlaceName != null && !big)
            {
                var pill = Kit.Banner(root.Art, slots.PlaceName, Mathf.Min(x + w / 2f, root.Width - MenuRow.Margin - UiFont.Width(slots.PlaceName, 1f) / 2f - 8), y + d + 5, zone, 1f);   // on glass, like the currencies: it reads over the station
                pill.name = "Place"; pill.raycastTarget = false;
            }
            return self;
        }

        Image Disc(Color32 colour, float size)
        {
            var img = Kit.Rect("Dot", inside, 0, 0, size, size).gameObject.AddComponent<Image>();
            img.sprite = Frames.Disc(); img.color = colour; img.raycastTarget = false;
            img.rectTransform.pivot = new Vector2(.5f, .5f);
            return img;
        }

        void Place(Image img, float x, float y, float size)
        {
            var rt = img.rectTransform;
            rt.anchoredPosition = new Vector2(w / 2f + x, -(d / 2f + y));
            rt.sizeDelta = new Vector2(size, size);
        }

        /// <summary>The ships drawn now, without yours (the tests).</summary>
        public int Ships { get; private set; }

        public void Draw(Simulation sim, HudSlots slots, int player, GameCamera camera)
        {
            var world = sim.World;
            if (!world.Bodies.Has(player)) return;
            var here = world.Bodies.Get(player).Pos;
            float k = d / 2f - 4;
            marks.Clear();
            slots.CollectMarks(sim, player, marks);
            Vec2 at = default; float radius = 0;
            var haveStation = false;
            foreach (var m in marks)
                if (m.Kind == MapKind.Station && (!haveStation || (m.Pos - here).Length < at.Length)) { at = m.Pos - here; radius = m.Radius; haveStation = true; }   // the nearest one
            OverStation = haveStation && at.Length <= radius;
            station.enabled = haveStation;
            if (haveStation) Place(station, at.X / range * k, -at.Y / range * k, 2 * radius / range * k);
            var n = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id) || world.Npcs.Get(id).Silent || Cloaked.Is(world, id)) continue;   // a silent or a hidden one shows on no map
                if (camera && !camera.Sees(world, player, world.Bodies.Get(id).Pos)) continue;
                var p = world.Bodies.Get(id).Pos - here;
                float x = p.X / range * k, y = -p.Y / range * k;
                if (Shapes.Hexagon(x + w / 2f, y + d / 2f, w, d) > -3f) continue;   // inside the hexagon only
                if (n == dots.Count) dots.Add(Disc(Palette.Neutral, 4));
                var dot = dots[n++];
                dot.enabled = true;
                dot.color = Palette.DotOf(slots.IsAngry(sim, id), world.Npcs.Get(id).Friendly);
                Place(dot, x, y, d > 100 ? 6 : 4);
            }
            for (var i = n; i < dots.Count; i++) dots[i].enabled = false;
            Ships = n;
            me.transform.SetAsLastSibling();
            toward.enabled = haveStation && !OverStation;
            if (toward.enabled)   // the side the station's direction crosses (clockwise from the top point)
            {
                var now = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(at.X, at.Y) * Mathf.Rad2Deg, 360f) / 60f) % 6;
                if (now != side) toward.sprite = Frames.HexSide(d, line, side = now);
            }
        }
    }
}
