using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The System level's column of facts (the ores that can be mined here, the zone, the rule) and its disc of what is round you, with the count of ships in the system (MapSystem.cs draws the orbits).</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The words beside the orbits: the ores that can be mined here and how rich the rocks are, the zone, what the zone means, the rule of the system.</summary>
        void Facts(float x, StarNode node, float w)
        {
            w = Mathf.Min(w, W - 2 * DiscRadius - (big ? 84 : 48) - x - 12);   // the disc of ships is at the bottom of this column's right side
            float y = big ? 190 : 120;
            var ores = new List<string>();
            foreach (var f in view.Hud.Fields) if (f.System == view.Hud.Here.Id) foreach (var o in f.Ores) if (!ores.Contains(o)) ores.Add(o);
            Say(clip, ores.Count > 0 ? "Ore here" : "No ore to mine here", x, y, Palette.Label);
            y += UiFont.Cap * ts + 8;
            foreach (var o in ores)
            {
                OreIcon(clip, x + 8 * ts, y + UiFont.Cap * ts / 2f, o);
                Say(clip, OreName(o), x + 21 * ts, y, Palette.White);
                y += UiFont.Cap * ts + 8;
            }
            if (ores.Count > 0) { Say(clip, "Rocks pay x" + node.Rich.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), x, y + 2, Palette.GoldText); y += UiFont.Cap * ts + 14; }
            if (view.Hud.TryZone(node.Zone, out var zone))
            {
                Say(clip, zone.Name, x, y, zone.Color);
                y += UiFont.Cap * ts + 6;
                y = Paragraph(clip, FirstSentence(zone.Rule), x, y, w, Palette.Dim, ts * .9f) + 6;
            }
            if (node.Rule.Length > 0) Paragraph(clip, MapText.Rule(node.Rule), x, y, w, Palette.Bad, ts * .9f);
        }

        /// <summary>The disc of what is round you: the HUD's marks (ships, angry ships, friendly ships, the station) at this scale, you in the middle. Its dots follow the Sim five times a second.</summary>
        void Around()
        {
            discRadius = DiscRadius;
            float x = W - discRadius - (big ? 84 : 48), y = H - discRadius - (big ? 66 : 44);   // clear of the web page's fullscreen key in the corner
            Halo(clip, x, y, discRadius * 2.6f, Palette.A(Palette.Holo, .12f));
            var glass = Centered("Around", clip, x, y, discRadius * 2, discRadius * 2).gameObject.AddComponent<Image>();
            glass.sprite = Frames.Disc(); glass.color = Palette.A(Palette.Glass, .9f); glass.raycastTarget = false;
            disc = Centered("Marks", clip, x, y, discRadius * 2, discRadius * 2).gameObject.AddComponent<MapDots>();
            disc.raycastTarget = false;
            Dot(clip, x, y, 6 * (big ? 1.4f : 1f), Palette.Holo);
            Say(clip, "Around you", x, y + discRadius + 6, Palette.Label, ts, .5f);
            Say(clip, tune.AroundCells.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " cells", x, y + discRadius + 6 + UiFont.Cap * ts + 4, Palette.Dim, ts * .9f, .5f);
            nextAround = 0f;
            Marks(0f);
        }

        /// <summary>Puts the marks on the disc and counts the ships in the system (every 0.2 s).</summary>
        void Marks(float dt)
        {
            if (disc == null) return;
            nextAround -= dt;
            if (nextAround > 0f) return;
            nextAround = .2f;
            var sim = view.Driver.Sim;
            marks.Clear();
            var me = Vec2.Zero;
            var ships = 0;
            if (sim != null)
            {
                view.Hud.CollectMarks(sim, view.Player, marks);   // the station
                if (sim.World.Bodies.Has(view.Player)) me = sim.World.Bodies.Get(view.Player).Pos;
                for (var id = 1; id < sim.World.NextId; id++)   // the ships, as the HUD's small map takes them
                {
                    if (!sim.World.Bodies.Has(id)) continue;
                    if (sim.World.Ships.Has(id)) ships++;
                    if (!sim.World.Npcs.Has(id)) continue;
                    ships++;
                    marks.Add(new MapMark { Pos = sim.World.Bodies.Get(id).Pos, Kind = view.Hud.IsAngry(sim, id) ? MapKind.Angry : sim.World.Npcs.Get(id).Friendly ? MapKind.Ally : MapKind.Ship });
                }
            }
            ShipsHere = ships;
            if (shipCount) shipCount.Text = ships == 1 ? "1 ship in the system" : ships + " ships in the system";
            disc.Clear();
            foreach (var m in marks)
            {
                var d = new Vector2(m.Pos.X - me.X, -(m.Pos.Y - me.Y)) * (discRadius / tune.AroundCells);
                if (d.magnitude > discRadius) continue;
                var size = m.Kind == MapKind.Station ? Mathf.Max(9f, m.Radius * discRadius / tune.AroundCells * 2f) : 4f * (big ? 1.5f : 1f);
                disc.Add(discRadius + d.x, discRadius + d.y, size, m.Kind == MapKind.Station ? Palette.Hex("#6b7686") : m.Kind == MapKind.Angry ? Palette.Chosen : m.Kind == MapKind.Ally ? Palette.Ally : Palette.Hex("#c8d0dc"));
            }
        }
    }
}
