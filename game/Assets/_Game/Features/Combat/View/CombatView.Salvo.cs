using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The counted shots of the Tesk on screen (docs/design/04-combat-death.md → The Count): red circles one after another, each closing in on its middle until it bursts. A thin line in the ship's own light
    /// points from it to the circle as it lies down, so one sees whose it is.</summary>
    public sealed partial class CombatView
    {
        /// <summary>The share of the fuse the pointing line is there.</summary>
        const float Points = 0.25f;
        readonly List<DangerCircle> circles = new List<DangerCircle>();
        int circled;

        /// <summary>Circles on screen in the last frame (the tests).</summary>
        public int CirclesShown => circled;

        void Circles(int id, Transform model, in Fighter f)
        {
            if (f.Salvo == null || f.SalvoTick == 0) return;
            for (int i = 0; i < f.Salvo.Count; i++)
            {
                var left = f.Salvo.Left(i, f.SalvoTick);
                if (left < 0f) continue;
                left = Mathf.Max(0f, left - view.Driver.Alpha / (f.Salvo.Fuse * Simulation.TickRate));
                if (circled == circles.Count) circles.Add(new DangerCircle("Danger circle", transform, theirs));
                var at = OnPlane(f.Circle(i));
                circles[circled++].Draw(at, f.Salvo.Near, left, left < 0.2f ? 1f - left / 0.2f : 0f);
                var shown = (left - (1f - Points)) / Points;
                if (shown > 0f) effects.Line(Flat(model.position, at.y), at, SideOf(id), 0.7f, 0.3f, shown * 0.8f);
            }
        }

        /// <summary>That place at the height the player flies at.</summary>
        Vector3 OnPlane(Vec2 at)
        {
            var own = view.Bodies.Of(view.Player);
            return new Vector3(at.X, own ? own.position.y : 0f, at.Y);
        }

        void Burst(Simulation sim)
        {
            var fighters = sim.World.Find<Fighter>();
            foreach (var e in sim.Events.Items)
                if (e.Type == Sim.Combat.SalvoBursts && fighters.Has(e.Entity) && fighters.Get(e.Entity).Salvo is { } salvo) effects.Blast(OnPlane(e.Point), salvo.Near, sim.Tick / (float)Simulation.TickRate);
        }
    }
}
