using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lairs.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lairs.View
{
    /// <summary>The Listener's moments: while he listens every sound runs toward him, ring by ring, and a line closes in on him as the time runs out; his shout bursts outward. Words at the top say what to do.</summary>
    public sealed partial class LairsView
    {
        const float BurstSeconds = 1.1f;
        static readonly Color Cold = new Color(.8f, .86f, 1f, 1f), Hot = new Color(1f, .5f, .3f, 1f);

        sealed class Voice { public SoundWaves In, Out; public float Burst = float.MinValue; public bool Heard; public Vector3 At; }

        readonly Dictionary<int, Voice> voices = new Dictionary<int, Voice>();   // by lair

        /// <summary>The rings drawn for that lair now: those that run to the boss, those of its shout (the tests).</summary>
        public (bool In, bool Out) VoiceOf(int lair) => voices.TryGetValue(lair, out var v) ? (v.In.Shown, v.Out.Shown) : (false, false);

        void DrawShouts(Simulation sim, Store<Lair> lairs, float now)
        {
            var seconds = now / Simulation.TickRate;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!lairs.Has(id) || !plans.TryGetValue(lairs.Get(id).Id, out var plan) || plan.Shout == null) continue;
                ref readonly var l = ref lairs.Get(id);
                if (!voices.TryGetValue(id, out var v)) { if (l.Listening == 0) continue; voices[id] = v = new Voice { In = new SoundWaves("Listening", transform), Out = new SoundWaves("Shout", transform) }; }
                var body = l.Boss != 0 ? view.Bodies.Of(l.Boss) : null;
                if (body) v.At = body.position + Vector3.down * 1.5f;
                if (l.Listening > 0 && body)
                {
                    var left = (l.Listening - view.Driver.Alpha) / (plan.Shout.ListenSeconds * Simulation.TickRate);
                    v.In.Draw(v.At, Mathf.Lerp(8f, plan.Shout.Reach, Mathf.Clamp01(left)), Cold * 1.25f, seconds, 6f, -26f, 1.6f);
                }
                else v.In.Hide();
                var age = (now - v.Burst) / Simulation.TickRate;
                if (age < BurstSeconds && age >= 0f) v.Out.Draw(v.At, Mathf.Max(6f, plan.Shout.Reach * Mathf.Sqrt(age / BurstSeconds)), (v.Heard ? Hot : Cold) * (2f * (1f - age / BurstSeconds)), seconds, 2f, 60f, 2.5f);
                else v.Out.Hide();
            }
        }

        /// <summary>The events of a boss that listens.</summary>
        void Cried(Simulation sim, in GD.Core.Sim.Event e)
        {
            var until = sim.Tick + look.LineSeconds * Simulation.TickRate;
            if (e.Type == LairsFeature.Listens) { line.Say(LairLine.ListenText, Palette.Amber, until); return; }
            if (e.Type != LairsFeature.Shouted) return;
            var lairs = sim.World.Find<Lair>();
            foreach (var p in voices) if (lairs.Has(p.Key) && lairs.Get(p.Key).Boss == e.Entity) { p.Value.Burst = sim.Tick; p.Value.Heard = e.Value > 0f; }
            line.Say(e.Value > 0f ? LairLine.HeardText : LairLine.LostText, e.Value > 0f ? Palette.Bad : Palette.Good, until);
        }

        void ClearVoices()
        {
            foreach (var v in voices.Values) { v.In.Destroy(); v.Out.Destroy(); }
            voices.Clear();
        }
    }
}
