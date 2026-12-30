using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>The groups of the pilot's record, in the order the Account screen shows them.</summary>
    public enum PilotGroup { Flying, Work, Fleet }

    /// <summary>A number of the pilot's record (ships owned, time played): a short label, its icon (UI's Icons), its group and what reads it, as the player sees it.</summary>
    public readonly struct PilotFact
    {
        public readonly string Label, Icon;
        public readonly PilotGroup Group;
        public readonly Func<Simulation, int, string> Read;

        public PilotFact(string label, string icon, PilotGroup group, Func<Simulation, int, string> read) { Label = label; Icon = icon; Group = group; Read = read; }
    }

    public sealed partial class HudSlots
    {
        readonly List<PilotFact> facts = new List<PilotFact>();

        /// <summary>The feature that owns a number of the pilot's record puts it here; the Account screen shows them all, each group in the order they came. The same label again replaces the earlier one.</summary>
        public void Fact(string label, string icon, PilotGroup group, Func<Simulation, int, string> read)
        {
            var at = facts.FindIndex(f => f.Label == label);
            var fact = new PilotFact(label, icon, group, read);
            if (at < 0) facts.Add(fact); else facts[at] = fact;
        }

        public IReadOnlyList<PilotFact> Facts => facts;
    }
}
