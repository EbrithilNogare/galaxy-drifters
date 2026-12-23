using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>A number of the pilot's record (ships owned, time played): a short label and what reads it, as the player sees it.</summary>
    public readonly struct PilotFact
    {
        public readonly string Label;
        public readonly Func<Simulation, int, string> Read;

        public PilotFact(string label, Func<Simulation, int, string> read) { Label = label; Read = read; }
    }

    public sealed partial class HudSlots
    {
        readonly List<PilotFact> facts = new List<PilotFact>();

        /// <summary>The feature that owns a number of the pilot's record puts it here; the Account screen shows them all, in the order they came. The same label again replaces the earlier one.</summary>
        public void Fact(string label, Func<Simulation, int, string> read)
        {
            var at = facts.FindIndex(f => f.Label == label);
            if (at < 0) facts.Add(new PilotFact(label, read)); else facts[at] = new PilotFact(label, read);
        }

        public IReadOnlyList<PilotFact> Facts => facts;
    }
}
