using System;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>The models a feature's View draws, found by id (the file name under Art/Models without .glb), plus parts.glb. A model reaches a player only when
    /// something refers to it, so a feature keeps one of these as an asset in its own Resources folder (Sol has its own, <c>SolModels</c>); an Editor setup
    /// writes it from the data and an editmode test fails when it is out of date.</summary>
    public sealed class ModelSet : ScriptableObject
    {
        /// <summary>The name of App's set of every ship class's model in a Resources folder (the player's ship is drawn from it; the garage shows every class).</summary>
        public const string Ships = "ShipModels";

        [Serializable]
        public struct Entry
        {
            public string id;
            public GameObject model;
        }

        public GameObject parts;
        public Entry[] models = Array.Empty<Entry>();

        /// <summary>The model of that id, or null.</summary>
        public GameObject Find(string id)
        {
            foreach (var e in models) if (e.id == id) return e.model;
            return null;
        }
    }

    /// <summary>A feature's View that wants a press before it becomes a move (a click on a ship, in Combat): <see cref="PointerInput"/> asks every claim on a press
    /// that did not start on the GUI.</summary>
    public interface IPointerClaim
    {
        /// <param name="screen">Where the press is, in pixels.</param>
        /// <param name="plane">Where that is on the play plane.</param>
        /// <param name="taps">1 for a single press, 2 for the second press of a double tap (within a third of a second and a few pixels of the first), and so on.</param>
        /// <returns>True when the press was used: nothing moves.</returns>
        bool Claim(Vector2 screen, GD.Core.Sim.Vec2 plane, int taps);
    }
}
