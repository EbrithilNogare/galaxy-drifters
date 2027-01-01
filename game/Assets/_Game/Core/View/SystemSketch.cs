using GD.Core.Sim;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A body of the system the player is in, as the Map screen charts it: its name, its kind (rocky, terran, gas, belt), whether a station is at it,
    /// and where the chart draws it round the star on the play plane: <see cref="Orbit"/> cells from <see cref="SystemSketch.Middle"/> at <see cref="Angle"/> (radians from east toward north; NaN: a ring, the belt).</summary>
    public readonly struct SketchBody
    {
        public readonly string Name, Kind;
        public readonly float Orbit, Angle;
        public readonly bool Station;

        public SketchBody(string name, string kind, bool station, float orbit, float angle) { Name = name; Kind = kind; Station = station; Orbit = orbit; Angle = angle; }
    }

    /// <summary>A planet as the sky of a system shows it: its model, its own name for the ground (<see cref="PlanetLook.Dress"/>), its tint and how muted it is there.</summary>
    public readonly struct SkyPlanet
    {
        public readonly string Model, Id;
        public readonly Color Tint;
        public readonly float Mute;

        public SkyPlanet(string model, string id, Color tint, float mute) { Model = model; Id = id; Tint = tint; Mute = mute; }
    }

    /// <summary>The system the player is in (its id is the id of data/starmap.json), its name and its bodies, and its circle on the play plane (<see cref="Middle"/>, the star, and <see cref="Radius"/> in cells).</summary>
    public sealed class SystemSketch
    {
        public string Id, Name;
        public Vec2 Middle;
        public float Radius;
        /// <summary>The middle is a black hole, not a star: the Map draws a dark disc with a lit rim there.</summary>
        public bool Hole;
        /// <summary>There is no sun and no black hole in the middle: the Map draws nothing there.</summary>
        public bool Sunless;
        /// <summary>The light of the system's sun: its middle and its glow (alpha 0: not said, a warm yellow star).</summary>
        public Color32 StarCore, StarGlow;
        /// <summary>The planet at the station, or the largest one where the station is at none (Trade shows it outside its door); no model: the system has no planet.</summary>
        public SkyPlanet Planet;
        public SketchBody[] Bodies = System.Array.Empty<SketchBody>();
    }
}
