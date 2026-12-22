using System;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Something blew up that is no ship of a fight (a mine): the feature that knows says where, how far it reached and when, and whoever draws the explosions of the fights (Combat's View) draws it in the game's one look of an explosion.
    /// Neither knows the other; with nobody listening nothing is drawn.</summary>
    public sealed class Blasts
    {
        /// <summary>Where (in the world), how many cells it reached, the Sim tick it happened in, and whether it hurts (a ring stands exactly where it ended) or is only something small that broke.</summary>
        public event Action<Vector3, float, int, bool> Happened;

        public void Add(Vector3 at, float radius, int tick, bool hurts = true) => Happened?.Invoke(at, radius, tick, hurts);
    }
}
