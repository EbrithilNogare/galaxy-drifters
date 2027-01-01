using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The heavy shot of an enemy on screen (docs/design/04-combat-death.md → The Lance). While it aims, a thin line follows the ship. When the line stands still, the lane that will burn is there at once, two edges as wide as the
    /// danger, and they close on the middle: when they meet, it burns. So one look says where not to be and how long there is.</summary>
    public sealed partial class CombatView
    {
        const float BurnTicks = 0.4f * Simulation.TickRate;
        struct Burnt { public Vector3 From, To; public float Since; public Color Colour; public bool Snapped; }
        /// <summary>The pieces a torn thread falls into.</summary>
        const int ThreadPieces = 9;
        readonly List<Burnt> burns = new List<Burnt>();

        /// <summary>Lances burning on screen now (the tests).</summary>
        public int LancesLit => burns.Count;

        /// <summary>The line of its lance in this frame, from the enemy's middle along its way, at the height the player flies at (the lane is a place on the plane).</summary>
        void Aim(int id, Transform model, in Fighter f)
        {
            if (!f.LanceAiming || !view.Bodies.Of(f.Target)) return;
            var (from, to) = Lane(f);
            if (f.Ramming) { Wake(id, model, f, to); return; }
            if (!f.LanceLocked) from = Flat(model.position, from.y);   // it follows the ship as it is drawn
            if (!f.LanceLocked) { effects.Line(from, to, f.Lance.OnSilk ? Silk.Torn : theirs, 0.9f, 0.25f, 0.55f); return; }
            var charge = f.LanceCharge;
            var way = (to - from).normalized;
            var aside = new Vector3(-way.z, 0f, way.x) * (f.Lance.Near * (1f - charge));
            effects.Line(from, to, theirs, f.Lance.Near * 2f, 0f, 0.35f + 0.35f * charge);   // the lane itself
            effects.Line(from + aside, to + aside, theirs, 0.9f, 0.3f, 0.6f + 0.4f * charge);
            effects.Line(from - aside, to - aside, theirs, 0.9f, 0.3f, 0.6f + 0.4f * charge);
            if (f.Lance.OnSilk) effects.Line(from, to, Silk.Torn, 0.7f, 0.3f, 0.9f);   // her thread through the lane: tear the silk and it is gone
            effects.Line(from, from + way * (2f + 3f * charge), theirs, 2f + 3f * charge, 0.4f, charge);   // the gun glows up
        }

        (Vector3 from, Vector3 to) Lane(in Fighter f)
        {
            var from = OnPlane(f.LanceFrom);
            return (from, from + new Vector3(f.LanceWay.X, 0f, f.LanceWay.Y) * f.LanceTo);
        }

        /// <summary>A ship that rams: a trail and a bow wave in its own light, and before it the rest of the lane, still red.</summary>
        void Wake(int id, Transform model, in Fighter f, Vector3 end)
        {
            var start = OnPlane(f.LanceFrom);
            var nose = Flat(model.position, start.y);
            var way = (end - start).normalized;
            var aside = new Vector3(-way.z, 0f, way.x) * f.Lance.Near;
            var flown = Vector3.Distance(start, nose);
            var tail = nose - way * 2f;
            effects.Line(nose - way * Mathf.Min(flown, 18f), tail, SideOf(id), 1.6f, 0.3f, 0.55f);
            effects.Line(nose - way * Mathf.Min(flown, 7f), tail, SideOf(id), 2.6f, 0.35f, 0.7f);
            var bow = nose + way * (f.Lance.Near + 0.6f);   // a bow wave as wide as the danger, open at the back so the ship is seen
            effects.Line(bow, nose - way * 1.5f + aside, SideOf(id), 1f, 0.35f, 0.9f);
            effects.Line(bow, nose - way * 1.5f - aside, SideOf(id), 1f, 0.35f, 0.9f);
            if (Vector3.Dot(end - bow, way) > 1f) effects.Line(bow, end, theirs, f.Lance.Near * 2f, 0f, 0.7f);
        }

        void LanceBurnt(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
            {
                var snapped = e.Type == Sim.Combat.LanceSnaps;
                if (!snapped && e.Type != Sim.Combat.LanceBurns || !view.Bodies.Of(e.Entity)) continue;
                var fighters = sim.World.Find<Fighter>();
                if (!fighters.Has(e.Entity)) continue;
                ref readonly var f = ref fighters.Get(e.Entity);
                if (f.Lance.Ram > 0f)   // no beam: the ship itself, and a burst where it hit
                {
                    if (view.Bodies.Of(e.Other) is { } struck && struck) effects.Pop(struck.position, 5f, sim.Tick / (float)Simulation.TickRate);
                    continue;
                }
                var (from, to) = Lane(f);
                burns.Add(new Burnt { From = from, To = to, Since = sim.Tick, Colour = snapped ? Silk.Torn : theirs, Snapped = snapped });
            }
        }

        /// <summary>A torn thread: short pieces that shrink and drift off the line to both sides.</summary>
        void Unravel(in Burnt b, float left)
        {
            var step = (b.To - b.From) / ThreadPieces;
            var way = step.normalized;
            var aside = new Vector3(-way.z, 0f, way.x);
            for (int i = 0; i < ThreadPieces; i++)
            {
                var off = aside * ((i % 2 == 0 ? 1f : -1f) * (1f - left) * (0.8f + 0.35f * (i * 5 % 4)));
                var middle = b.From + step * (i + 0.5f) + off;
                var half = step * (0.42f * left) + off * 0.5f;
                effects.Line(middle - half, middle + half, b.Colour, 0.8f, 0.3f, left);
            }
        }

        void DrawBurns(float now)
        {
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                var b = burns[i];
                var age = (now - b.Since) / BurnTicks;
                if (age >= 1f || age < -0.1f) { burns.RemoveAt(i); continue; }
                var left = 1f - Mathf.Max(0f, age);
                if (b.Snapped) { Unravel(b, left); continue; }
                effects.Line(b.From, b.To, b.Colour, 7f * left + 1f, 0.45f, 0.4f + 0.6f * left);
                effects.Line(b.From, b.To, b.Colour, 2.4f * left + 0.4f, 0.8f, left);
            }
        }
    }
}
