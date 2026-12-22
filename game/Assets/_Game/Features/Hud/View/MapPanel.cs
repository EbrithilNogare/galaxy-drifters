using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The map in the top right corner and the place name under it: a hexagon of glass standing on a point (decisions 2026-12-13: the HUD keeps hexagons) with a line of light in the zone's colour, the ships round you as grey (calm) or orange
    /// (angry) dots (in a dark system only those you see), you in the middle in cyan, the station as a large grey disc, and no resources. The side of the rim that faces the station lights while you are away from it;
    /// over it, "Docked" shows under the place name in amber. Pressing it opens the Map screen (a placeholder until the galaxy map is built); it never flies the ship.</summary>
    sealed class MapPanel
    {
        static readonly Color32 Me = Palette.Holo, StationGrey = Palette.Hex("#5d6676");   // a dot's colour: Palette.DotOf

        readonly List<MapMark> marks = new List<MapMark>();
        readonly List<Image> dots = new List<Image>();
        RectTransform inside;
        Image station, toward, me;
        GameObject docked;
        int d, w;
        float range;

        /// <summary>True when the player is inside the station's circle (the menu then offers Trade and Garage).</summary>
        public bool OverStation { get; private set; }

        public static MapPanel Build(UiRoot root, HudSlots slots, float range, System.Action open)
        {
            var big = root.Big;
            var self = new MapPanel { range = range, d = MenuRow.MapSize(big), w = MenuRow.MapWidth(big) };
            int x = MenuRow.MapX(root.Width, big), y = MenuRow.Margin, d = self.d, w = self.w;
            float zf = big ? 1.6f : 1f;
            var zone = slots.PlaceName != null ? slots.PlaceColor : Palette.Holo;
            var rt = Kit.Rect("Map", root.Art, x, y, w, d);
            var glass = rt.gameObject.AddComponent<Image>();
            glass.sprite = Frames.Hex(d, new FrameStyle(Palette.A(Palette.Glass, .85f), Palette.A(Palette.Glass, .85f)));
            glass.alphaHitTestMinimumThreshold = .1f;
            rt.gameObject.AddComponent<Button>().onClick.AddListener(() => open());   // the galaxy map opens from here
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
            rim.sprite = Frames.HexRing(d, big ? 2.5f : 2f); rim.color = Palette.A(zone, .85f); rim.raycastTarget = false;
            int td = d + 6;
            self.toward = Kit.Rect("Toward", root.Art, x + w / 2f - Frames.HexWidth(td) / 2f, y - 3, Frames.HexWidth(td), td).gameObject.AddComponent<Image>();
            self.toward.sprite = Frames.HexRing(td, big ? 4f : 3f); self.toward.color = Palette.Hex("#d4f5ff"); self.toward.raycastTarget = false;
            self.toward.type = Image.Type.Filled; self.toward.fillMethod = Image.FillMethod.Radial360; self.toward.fillAmount = 1f / 6f; self.toward.fillClockwise = true;
            self.toward.fillOrigin = (int)Image.Origin360.Top;   // one side: from the top point to the next
            self.toward.rectTransform.pivot = new Vector2(.5f, .5f);
            self.toward.rectTransform.anchoredPosition += new Vector2(Frames.HexWidth(td) / 2f, -td / 2f);   // turns round its middle, by sixths
            float ty = y + d + 5 * zf;
            if (slots.PlaceName != null)
            {
                var pill = Kit.Banner(root.Art, slots.PlaceName, Mathf.Min(x + w / 2f, root.Width - MenuRow.Margin - UiFont.Width(slots.PlaceName, zf) / 2f - 8 * zf), ty, zone, zf);   // on glass, like the currencies: it reads over the station
                pill.name = "Place"; pill.raycastTarget = false;
                ty += 16 * zf;
            }
            self.docked = Kit.Text(root.Art, "Docked", x + w / 2f, ty, Palette.Amber, .9f * zf, .5f, TextLook.Rim).gameObject;
            self.docked.SetActive(false);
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
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id) || world.Npcs.Get(id).Silent) continue;   // a silent one shows on no map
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
                var angle = Mathf.Repeat(Mathf.Atan2(at.X, at.Y) * Mathf.Rad2Deg, 360f);
                toward.rectTransform.localEulerAngles = new Vector3(0, 0, -60f * Mathf.Floor(angle / 60f));
            }
            if (docked.activeSelf != OverStation) docked.SetActive(OverStation);
        }
    }
}
