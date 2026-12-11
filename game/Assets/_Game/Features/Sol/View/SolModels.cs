using System;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The models Sol draws, found by the id data/systems.json gives (a station, planets, a sun, the pilots' ships) plus parts.glb, which
    /// fills their "part:" nodes. A model reaches a player only when something refers to it, so this asset (Resources/SolModels.asset) is that
    /// reference; Editor/SolSetup writes it from the data, and an editmode test fails when it is out of date.</summary>
    public sealed class SolModels : ScriptableObject
    {
        public const string Resource = "SolModels";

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
}
