using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Enemies that hide in the dark (the Oolm; docs/design/04-combat-death.md → Damage): no model, no name, no bars, no mark. Only from near does their outline glimmer, so who looks closely finds them before the first shot.</summary>
    public sealed partial class CombatView
    {
        /// <summary>From this far (cells) nothing is seen, and how much of the outline shows when they are beside you.</summary>
        const float GlimmerFrom = 26f, Glimmer = .28f;
        static readonly Color HiddenColour = new Color(.72f, .95f, .55f);

        readonly Dictionary<int, Veil> veils = new Dictionary<int, Veil>();
        readonly Stack<Veil> bare = new Stack<Veil>();
        readonly List<int> seen = new List<int>();
        readonly HashSet<int> hiding = new HashSet<int>();

        /// <summary>How many ships are drawn as hidden now (the tests).</summary>
        public int HiddenShips => veils.Count;

        void Hidden(Simulation sim, int id, Transform model, Ship ship)
        {
            ship.Since = -1f;
            hiding.Add(id);
            if (!veils.TryGetValue(id, out var veil)) veils[id] = veil = bare.Count > 0 ? bare.Pop() : new Veil(HiddenColour);
            var me = view.Bodies.Of(view.Player);
            var away = me ? Vector3.Distance(me.position, model.position) - ship.Radius : GlimmerFrom;
            veil.Wear(model, Time.deltaTime, Glimmer * Mathf.Pow(Mathf.Clamp01(1f - away / GlimmerFrom), 1.5f));
        }

        /// <summary>The frame's end: who came out of hiding this frame has its own look again.</summary>
        void Unveil()
        {
            foreach (var p in veils) if (!hiding.Contains(p.Key)) seen.Add(p.Key);
            foreach (var id in seen) { veils[id].Wear(null, 0f); bare.Push(veils[id]); veils.Remove(id); }
            seen.Clear();
            hiding.Clear();
        }
    }
}
