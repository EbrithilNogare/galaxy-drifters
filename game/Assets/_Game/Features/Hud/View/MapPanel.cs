using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The map in the top right corner and the place name under it: a round glass with a ring of light in the zone's colour, the ships round you as grey (calm) or orange
    /// (angry) dots, you in the middle in cyan, the station as a large grey disc, and no resources. An arc of the ring lights toward the station while you are away from it;
    /// over it, "Docked" shows under the place name in amber. Pressing it opens the Map screen (a placeholder until the galaxy map is built); it never flies the ship.</summary>
    sealed class MapPanel
    {
        static readonly Color32 Neutral = Palette.Hex("#aab4c4"), Angry = Palette.Hex("#ff9f3a"), Me = Palette.Holo, StationGrey = Palette.Hex("#5d6676");

        readonly List<MapMark> marks = new List<MapMark>();
        readonly List<Image> dots = new List<Image>();
        RectTransform inside;
        Image station, toward, me;
        GameObject docked;
        int d;
        float range;

        /// <summary>True when the player is inside the station's circle (the menu then offers Trade and Garage).</summary>
        public bool OverStation { get; private set; }

        public static MapPanel Build(UiRoot root, HudSlots slots, float range, System.Action open)
        {
            var big = root.Big;
            var self = new MapPanel { range = range, d = MenuRow.MapSize(big) };
            int x = MenuRow.MapX(root.Width, big), y = MenuRow.Margin, d = self.d;
            float zf = big ? 1.6f : 1f;
            var zone = slots.PlaceName != null ? slots.PlaceColor : Palette.Holo;
            var rt = Kit.Rect("Map", root.Art, x, y, d, d);
            var glass = rt.gameObject.AddComponent<Image>();
            glass.sprite = Frames.Disc(); glass.color = Palette.A(Palette.Glass, .85f);
            rt.gameObject.AddComponent<Button>().onClick.AddListener(() => open());   // the galaxy map opens from here
            var mask = rt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            self.inside = Kit.Rect("Inside", rt, 0, 0, d, d);
            self.station = self.Disc(StationGrey, 10);
            for (var r = 1; r < 4; r++)   // range rings, faint
            {
                var ring = Kit.Rect("Range", self.inside, d * r / 8f, d * r / 8f, d * (1 - r / 4f), d * (1 - r / 4f)).gameObject.AddComponent<Image>();
                ring.sprite = Frames.Ring(.02f + .01f * r); ring.color = Palette.A(Palette.Holo, .1f); ring.raycastTarget = false;
            }
            self.me = self.Disc(Me, big ? 7 : 5);
            var rim = Kit.Rect("Rim", root.Art, x, y, d, d).gameObject.AddComponent<Image>();
            rim.sprite = Frames.Ring(.035f); rim.color = Palette.A(zone, .85f); rim.raycastTarget = false;
            self.toward = Kit.Rect("Toward", root.Art, x - 3, y - 3, d + 6, d + 6).gameObject.AddComponent<Image>();
            self.toward.sprite = Frames.Ring(.06f); self.toward.color = Palette.Hex("#d4f5ff"); self.toward.raycastTarget = false;
            self.toward.type = Image.Type.Filled; self.toward.fillMethod = Image.FillMethod.Radial360; self.toward.fillAmount = 1f / 8f; self.toward.fillClockwise = true;
            self.toward.fillOrigin = (int)Image.Origin360.Top;
            self.toward.rectTransform.pivot = new Vector2(.5f, .5f);
            self.toward.rectTransform.anchoredPosition += new Vector2((d + 6) / 2f, -(d + 6) / 2f);   // turns round its middle
            float ty = y + d + 5 * zf;
            if (slots.PlaceName != null)
            {
                Kit.Text(root.Art, slots.PlaceName, Mathf.Min(x + d / 2f, root.Width - MenuRow.Margin - UiFont.Width(slots.PlaceName, zf) / 2f), ty, zone, zf, .5f, TextLook.Rim).name = "Place";
                ty += 12 * zf;
            }
            self.docked = Kit.Text(root.Art, "Docked", x + d / 2f, ty, Palette.Amber, .9f * zf, .5f, TextLook.Rim).gameObject;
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
            rt.anchoredPosition = new Vector2(d / 2f + x, -(d / 2f + y));
            rt.sizeDelta = new Vector2(size, size);
        }

        public void Draw(Simulation sim, HudSlots slots, int player)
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
                if (m.Kind == MapKind.Station) { at = m.Pos - here; radius = m.Radius; haveStation = true; break; }
            OverStation = haveStation && at.Length <= radius;
            station.enabled = haveStation;
            if (haveStation) Place(station, at.X / range * k, -at.Y / range * k, 2 * radius / range * k);
            var n = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                var p = world.Bodies.Get(id).Pos - here;
                float x = p.X / range * k, y = -p.Y / range * k;
                if (x * x + y * y > (k - 2) * (k - 2)) continue;
                if (n == dots.Count) dots.Add(Disc(Neutral, 4));
                var dot = dots[n++];
                dot.enabled = true;
                dot.color = slots.IsAngry(sim, id) ? Angry : Neutral;
                Place(dot, x, y, d > 100 ? 6 : 4);
            }
            for (var i = n; i < dots.Count; i++) dots[i].enabled = false;
            me.transform.SetAsLastSibling();
            toward.enabled = haveStation && !OverStation;
            if (toward.enabled)   // the arc is centred on the station's direction (clockwise from the top)
            {
                var angle = Mathf.Atan2(at.X, at.Y) * Mathf.Rad2Deg;
                toward.rectTransform.localEulerAngles = new Vector3(0, 0, -(angle - 22.5f));
            }
            if (docked.activeSelf != OverStation) docked.SetActive(OverStation);
        }
    }
}
