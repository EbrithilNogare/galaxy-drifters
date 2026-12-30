using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Lairs.View
{
    /// <summary>The long threads of Lissa's spinners: from each one to the silk round her (the silk itself is Combat's, <see cref="Npc.Shell"/>), with a bead of light that runs along it to her. A thread is gone with its spinner. When the lair begins to fight, the line says what to hunt.</summary>
    public sealed partial class LairsView
    {
        const int ThreadPoints = 14;
        const float BeadSeconds = 1.6f, ShellShare = .3f;   // where on its way a thread meets the silk, a share of her length
        static readonly Color Lilac = new Color(.85f, .69f, .94f, .85f), Gel = new Color(.62f, .72f, .3f, .7f);

        readonly List<LineRenderer> threads = new List<LineRenderer>(), beads = new List<LineRenderer>();
        readonly HashSet<int> warned = new HashSet<int>();

        /// <summary>Threads drawn now (the tests).</summary>
        public int Tied { get; private set; }

        void DrawSilk(Simulation sim, Store<Lair> lairs, float now)
        {
            var world = sim.World;
            Tied = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!lairs.Has(id)) continue;
                ref var l = ref lairs.Get(id);
                if (!plans.TryGetValue(l.Id, out var plan)) continue;
                if (plan.Pieces != null) { DrawPieces(id, l, now); continue; }
                if (plan.Maw == null && plan.Drones is { Circle: > 0f })   // the Auditor's clerks
                {
                    if (!l.Alarmed) warned.Remove(id);
                    else if (l.DronesOut > 0 && warned.Add(id)) line.Say(LairLine.ClerkText, Palette.Amber, now + look.LineSeconds * Simulation.TickRate);
                    continue;
                }
                if (plan.Spires == null || plan.Spires.OpenTicks == 0) continue;
                if (!l.Alarmed) warned.Remove(id);
                else if (l.SpiresUp > 0 && warned.Add(id)) line.Say(LairLine.SilkText, Palette.Amber, now + look.LineSeconds * Simulation.TickRate);
                if (l.Boss == 0 || view.Bodies.Of(l.Boss) is not { } boss || !boss) continue;
                foreach (var s in l.Spires) if (s != 0 && view.Bodies.Of(s) is { } spinner && spinner) Tie(spinner.position + Vector3.up * 2.2f, boss.position + Vector3.up, s, now / Simulation.TickRate, Lilac);
            }
            for (int i = Tied; i < threads.Count; i++) threads[i].enabled = beads[i].enabled = false;
        }

        /// <summary>A strand of gel from every torn-off piece to the boss it swims back to, and what to do about it when the first comes off.</summary>
        void DrawPieces(int lair, in Lair l, float now)
        {
            if (!l.Alarmed && l.DronesOut == 0) warned.Remove(lair);
            else if (l.DronesOut > 0 && warned.Add(lair)) line.Say(LairLine.GelText, Palette.Amber, now + look.LineSeconds * Simulation.TickRate);
            if (l.Boss == 0 || view.Bodies.Of(l.Boss) is not { } boss || !boss) return;
            foreach (var d in l.Drones) if (d != 0 && view.Bodies.Of(d) is { } piece && piece) Tie(piece.position + Vector3.up, boss.position + Vector3.up, d, now / Simulation.TickRate, Gel);
        }

        /// <summary>One thread: taut, with a slow swing across; its bead is a short bright piece of the same way.</summary>
        void Tie(Vector3 from, Vector3 to, int id, float seconds, Color colour)
        {
            var way = to - from;
            var length = way.magnitude;
            if (length < 1f) return;
            to -= way * Mathf.Min(.5f, ShellShare * 22f / length);
            var swing = Vector3.Cross(Vector3.up, way).normalized * (length * .03f * Mathf.Sin(seconds * 1.3f + id));
            Vector3 At(float t) => Vector3.Lerp(from, to, t) + swing * (4f * t * (1f - t));
            if (threads.Count == Tied) { threads.Add(Strand(ThreadPoints, .22f, Lilac)); beads.Add(Strand(4, .55f, new Color(1f, .93f, 1f, 1f))); }
            LineRenderer thread = threads[Tied], bead = beads[Tied++];
            thread.enabled = bead.enabled = true;
            thread.startColor = thread.endColor = colour; bead.startColor = bead.endColor = Color.Lerp(colour, Color.white, .6f);
            for (int k = 0; k < ThreadPoints; k++) thread.SetPosition(k, At(k / (ThreadPoints - 1f)));
            var run = Mathf.Repeat(seconds / BeadSeconds + id * .37f, 1f);
            for (int k = 0; k < 4; k++) bead.SetPosition(k, At(Mathf.Clamp01(run + k * .7f / length)));
        }

        LineRenderer Strand(int points, float width, Color colour)
        {
            var go = new GameObject("Silk thread");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Threads.Material;
            l.positionCount = points; l.widthMultiplier = width; l.useWorldSpace = true;
            l.startColor = l.endColor = colour;
            l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        void Untie()
        {
            foreach (var l in threads) if (l) l.enabled = false;
            foreach (var l in beads) if (l) l.enabled = false;
            warned.Clear(); Tied = 0;
        }
    }
}
