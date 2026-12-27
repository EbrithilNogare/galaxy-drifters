using System;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The ships that fall apart and are not dead, cut into their pieces (Resources/ApartModels.asset, written by Editor/ApartSetup from the models themselves): one mesh for each, every piece of it whole and closed only by the dark, the threads between the pieces with it, all of it one draw.
    /// The mesh lies in the ship's own space, one unit from end to end round its <see cref="Entry.middle"/>.</summary>
    public sealed class ApartModels : ScriptableObject
    {
        public const string Resource = "ApartModels";
        public const int MostPieces = 6, MostPaints = 24;

        [Serializable]
        public struct Entry
        {
            /// <summary>The model's name (its file without .glb).</summary>
            public string id;
            public Mesh mesh;
            public Vector3 middle;
            /// <summary>Cells from end to end.</summary>
            public float size;
            /// <summary>The middle of each piece, and the colours of the model's materials: rgb linear with the metal in w, and the glow.</summary>
            public Vector4[] hearts, paints, glows;
        }

        public Entry[] models = Array.Empty<Entry>();

        public bool Find(string id, out Entry found)
        {
            foreach (var e in models) if (e.id == id) { found = e; return true; }
            found = default;
            return false;
        }
    }
}
