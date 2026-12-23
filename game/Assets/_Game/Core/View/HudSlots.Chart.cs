using System;
using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>An arc of the jump ring as the Map draws it: the name of the system it leads to, where its middle faces (degrees from east toward north), how wide it is (degrees), and where the ring starts (a share of the
    /// system's radius; it ends at the rim, 1).</summary>
    public readonly struct ArcSketch
    {
        public readonly string Name;
        public readonly float Degrees, Width, From;

        public ArcSketch(string name, float degrees, float width, float from) { Name = name; Degrees = degrees; Width = width; From = from; }
    }

    /// <summary>An ice lane as the Map draws it: its system (an id of data/starmap.json), its two ends on the play plane, how wide it is (cells) and its colour.</summary>
    public readonly struct LaneSketch
    {
        public readonly string System;
        public readonly Vec2 From, To;
        public readonly float Width;
        public readonly Color32 Color;

        public LaneSketch(string system, Vec2 from, Vec2 to, float width, Color32 color) { System = system; From = from; To = to; Width = width; Color = color; }
    }

    /// <summary>What features add to the Map's chart of a system.</summary>
    public sealed partial class HudSlots
    {
        /// <summary>The arcs of the jump ring of the system the Sim lays out (the feature that jumps puts it here; null: no such feature, the chart has no ring).</summary>
        public Func<Simulation, ArcSketch[]> JumpArcs { get; set; }

        readonly List<LaneSketch> lanes = new List<LaneSketch>();

        /// <summary>The ice lanes of the game's systems (the feature that lays them out tells the GUI once).</summary>
        public void Lane(LaneSketch lane) => lanes.Add(lane);

        public IReadOnlyList<LaneSketch> Lanes => lanes;
    }
}
