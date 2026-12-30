using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The Hive's breath (<see cref="Maw"/>): its glow is nearly out while the mouth is shut and grows as it opens; streaks of dust bend toward it while it breathes in, faster the nearer they are, as the ships do; a broken circle on the plane shows how far it bites, and closes on the bite.
    /// Words at the top say what to do. Nothing flashes: every change takes a moment.</summary>
    public sealed partial class LairsView
    {
        const int Streaks = 60, StreakPoints = 8;
        const float ShutGlow = .22f, OpenGlow = 1.7f, StreakLong = .16f, StreakWide = .34f, StreakSpin = .8f, SnapSeconds = .5f, OpensSeconds = 2f, WordSeconds = 3f, GlowPerSecond = 1.4f;
        static readonly Color Rose = new Color(.93f, .42f, .82f, 1f), Teeth = new Color(1f, .42f, .5f, 1f), Safe = new Color(.72f, .5f, .95f, 1f);

        sealed class Breath { public SoundWaves Ring; public LineRenderer[] Dust; public float Strength, Snapped = float.MinValue, Drawn = float.MinValue; public Vector3 At; }

        readonly Dictionary<int, Breath> breaths = new Dictionary<int, Breath>();   // by lair

        /// <summary>What is drawn of that lair's breath now (the tests): how strong the streaks are, 0 to 1, and how far the circle of the bite reaches (0: none).</summary>
        public (float Dust, float Ring) BreathOf(int lair) => breaths.TryGetValue(lair, out var b) ? (b.Strength, b.Ring.Shown ? b.Ring.Radius : 0f) : (0f, 0f);

        void DrawBreaths(Simulation sim, Store<Lair> lairs, float now)
        {
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!lairs.Has(id) || !plans.TryGetValue(lairs.Get(id).Id, out var plan) || plan.Maw == null) continue;
                ref readonly var l = ref lairs.Get(id);
                if (!breaths.TryGetValue(id, out var b)) breaths[id] = b = new Breath { Ring = new SoundWaves("Bite", transform), Dust = Dusts() };   // all of it before the fight: nothing is made in the moment the mouth opens
                var body = l.Boss != 0 ? view.Bodies.Of(l.Boss) : null;
                if (body) b.At = body.position;
                Hint(l, now);
                var want = body && l.Mouth == MawPhase.Breathes ? 1f : body && l.Mouth == MawPhase.Opens ? .25f : 0f;
                var passed = b.Drawn == float.MinValue ? 0f : Mathf.Max(0f, (now - b.Drawn) / Simulation.TickRate);
                b.Drawn = now;
                b.Strength = view.Driver.Frozen ? want : Mathf.MoveTowards(b.Strength, want, passed * 2.5f);
                Dust(b, plan.Maw, now / Simulation.TickRate);
                Ring(b, l, plan.Maw, sim, now);
            }
        }

        /// <summary>The circle it bites in, on the plane under the ships: red while your ship is in it; on the bite it closes.</summary>
        void Ring(Breath b, in Lair l, Maw plan, Simulation sim, float now)
        {
            var under = new Vector3(b.At.x, b.At.y - 1.5f, b.At.z);
            var age = (now - b.Snapped) / Simulation.TickRate;
            if (l.Mouth != MawPhase.Shut)
            {
                var inside = sim.World.Bodies.Has(view.Player) && l.Boss != 0 && sim.World.Bodies.Has(l.Boss) && (sim.World.Bodies.Get(view.Player).Pos - sim.World.Bodies.Get(l.Boss).Pos).Length <= plan.Bite;
                b.Ring.Draw(under, plan.Bite, (inside ? Teeth : Safe) * (l.Mouth == MawPhase.Breathes ? 1.5f : .9f), now / Simulation.TickRate, plan.Bite, 0f, 1.6f);
            }
            else if (age >= 0f && age < SnapSeconds) { var x = age / SnapSeconds; b.Ring.Draw(under, Mathf.Lerp(plan.Bite, plan.Lips * .6f, x * x), Teeth * (1.5f * (1f - x)), now / Simulation.TickRate, plan.Bite, 0f, 1.6f); }
            else b.Ring.Hide();
        }

        LineRenderer[] Dusts()
        {
            var all = new LineRenderer[Streaks];
            for (int i = 0; i < Streaks; i++) { all[i] = Strand(StreakPoints, StreakWide, Rose); all[i].enabled = false; }
            return all;
        }

        /// <summary>The streaks: each runs its own bent way in, again and again; where it is follows from the Sim's time alone.</summary>
        void Dust(Breath b, Maw plan, float seconds)
        {
            if (b.Strength <= 0f) { if (b.Dust[0].enabled) foreach (var s in b.Dust) s.enabled = false; return; }
            var once = 1.9f * plan.Reach / plan.Pull * .5f;   // about how long the breath takes to carry something in
            for (int i = 0; i < Streaks; i++)
            {
                float a = i * 2.39996f, own = Mathf.Repeat(i * .75488f, 1f), u = Mathf.Repeat(seconds / once + own, 1f);
                var line = b.Dust[i];
                line.enabled = true;
                for (int k = 0; k < StreakPoints; k++)
                {
                    var x = Mathf.Clamp01(u - StreakLong * (1f - k / (StreakPoints - 1f)));
                    var r = Mathf.Lerp(plan.Reach * (.62f + .38f * own), plan.Lips * .55f, Mathf.Pow(x, 1.5f));   // slow far out, faster at the mouth
                    var turn = a + StreakSpin * x * x;
                    line.SetPosition(k, new Vector3(b.At.x + Mathf.Cos(turn) * r, b.At.y - 1f + own, b.At.z + Mathf.Sin(turn) * r));
                }
                var lit = b.Strength * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) * (.45f + .55f * own);
                line.startColor = new Color(Rose.r, Rose.g, Rose.b, 0f);
                line.endColor = new Color(Rose.r, Rose.g, Rose.b, lit);
            }
        }

        /// <summary>The first thing to know, once a fight: shut, it cannot be hurt.</summary>
        void Hint(in Lair l, float now)
        {
            if (!l.Alarmed) { hinted.Remove(l.Plan); return; }
            if (l.Mouth == MawPhase.Shut && hinted.Add(l.Plan)) line.Say(LairLine.ShutText, Palette.Amber, now + WordSeconds * Simulation.TickRate);
        }

        readonly HashSet<int> hinted = new HashSet<int>();

        /// <summary>How bright the growth of a boss that breathes in burns: nearly out while it is shut, brighter and brighter as the mouth opens, full while it breathes in.</summary>
        void MouthLight(ShipLook ship, in Lair l, LairPlan plan)
        {
            var open = l.Mouth == MawPhase.Breathes ? 1f : l.Mouth == MawPhase.Opens ? 1f - Mathf.Clamp01((l.MouthLeft - view.Driver.Alpha) / (plan.Maw.OpenSeconds * Simulation.TickRate)) : 0f;
            var want = Mathf.Lerp(ShutGlow, OpenGlow, open);
            Light(ship, ship.Lit < 0f || view.Driver.Frozen ? want : Mathf.MoveTowards(ship.Lit, want, Time.deltaTime * GlowPerSecond));
        }

        /// <summary>The events of a boss that breathes in.</summary>
        void Breathed(Simulation sim, in GD.Core.Sim.Event e)
        {
            var until = sim.Tick + WordSeconds * Simulation.TickRate;
            if (e.Type == LairsFeature.Opens) line.Say(LairLine.OpensText, Palette.Good, sim.Tick + OpensSeconds * Simulation.TickRate);   // gone before the pull: on a phone it may lie over the mouth
            else if (e.Type == LairsFeature.Bit)
            {
                var lairs = sim.World.Find<Lair>();
                foreach (var p in breaths) if (lairs.Has(p.Key) && lairs.Get(p.Key).Boss == e.Entity) p.Value.Snapped = sim.Tick;
                line.Say(e.Other == view.Player && e.Value > 0f ? LairLine.BitText : LairLine.MissedText, e.Value > 0f ? Palette.Bad : Palette.Amber, until);
            }
        }

        void ClearBreaths()
        {
            foreach (var b in breaths.Values) { b.Ring.Destroy(); foreach (var s in b.Dust) if (s) ModelTint.Remove(s.gameObject); }
            breaths.Clear(); hinted.Clear();
        }
    }
}
