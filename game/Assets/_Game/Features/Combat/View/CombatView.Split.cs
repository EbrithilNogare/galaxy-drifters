using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    public sealed partial class CombatView
    {
        /// <summary>The beam of a Shard Laser goes on from the enemy it hit to the two next to it (docs/design/04-combat-death.md → Weapons); <paramref name="nth"/>: 0 or 1, each has its own light and sparks.</summary>
        void Jump(int shooter, Ship ship, Transform from, int fromId, int toId, int nth, float now)
        {
            var fighters = view.Driver.Sim.World.Find<Fighter>();
            var to = toId != 0 && fighters.Has(toId) ? view.Bodies.Of(toId) : null;
            if (!to) return;
            var onShield = fighters.Get(toId).HitShield;
            var start = from.position + Vector3.up * (ships.TryGetValue(fromId, out var f) ? f.MidY : .5f);
            var radius = ships.TryGetValue(toId, out var t) ? t.Radius : 2f;
            var away = Vector3.ProjectOnPlane(start - to.position, Vector3.up).normalized;
            if (away.sqrMagnitude < 0.5f) away = Vector3.right;
            var hit = to.position + away * radius + Vector3.up * 0.5f;
            if (!onShield && t != null && t.Hull != null && t.Hull.Cast(Flat(start, to.position.y + t.MidY), Flat(to.position, to.position.y + t.MidY), out var onHull)) hit = onHull;
            var mine = shooter == view.Player;
            var color = mine ? yours : theirs;
            var wide = Boost(shooter, ref color);
            effects.Beam(start, hit, color, now, (now - ship.Since) / Simulation.TickRate, shooter * 7 + 91 + nth * 3, mine, false, wide, ShapeOf(shooter, ship, 0));
            effects.Impact(-shooter - nth * 1000000, toId, hit, away, radius, onShield, now);   // its own trail of sparks beside the first beam's
        }

        readonly System.Collections.Generic.Dictionary<string, Color> sides = new System.Collections.Generic.Dictionary<string, Color>();

        /// <summary>The colour of the beam of a ship that fights another side: its species' light.</summary>
        Color SideOf(int shooter)
        {
            var npcs = view.Driver.Sim.World.Npcs;
            var id = npcs.Has(shooter) ? npcs.Get(shooter).FoeId : null;
            if (id == null || !foes.TryGetValue(id, out var foe)) return theirs;
            if (!sides.TryGetValue(id, out var c)) { ColorUtility.TryParseHtmlString(foe.Color, out c); sides[id] = c = Color.Lerp(c, theirs, .15f); }
            return c;
        }
    }
}
