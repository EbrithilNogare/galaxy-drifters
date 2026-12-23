using GD.Core.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    public sealed partial class CombatView
    {
        /// <summary>The beam of a Shard Laser goes on from the enemy it hit to a second one (docs/design/04-combat-death.md → Weapons).</summary>
        void Jump(int shooter, Ship ship, Transform from, int fromId, Transform to, int toId, bool onShield, float now)
        {
            var start = from.position + Vector3.up * (ships.TryGetValue(fromId, out var f) ? f.MidY : .5f);
            var radius = ships.TryGetValue(toId, out var t) ? t.Radius : 2f;
            var away = Vector3.ProjectOnPlane(start - to.position, Vector3.up).normalized;
            if (away.sqrMagnitude < 0.5f) away = Vector3.right;
            var hit = to.position + away * radius + Vector3.up * 0.5f;
            if (!onShield && t != null && t.Hull != null && t.Hull.Cast(Flat(start, to.position.y + t.MidY), Flat(to.position, to.position.y + t.MidY), out var onHull)) hit = onHull;
            var mine = shooter == view.Player;
            effects.Beam(start, hit, mine ? yours : theirs, now, (now - ship.Since) / Simulation.TickRate, shooter * 7 + 91, mine);
            effects.Impact(-shooter, toId, hit, away, radius, onShield, now);   // its own trail of sparks beside the first beam's
        }
    }
}
