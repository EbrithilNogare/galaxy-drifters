using System;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>Every model of the game for the model viewer, grouped by folder. Written from the folder by the Editor method
    /// DebugMenuSetup.WriteCatalog (run by ProjectSetup); an editmode test fails when it is out of date. Data, not code.</summary>
    [CreateAssetMenu(fileName = "ModelCatalog", menuName = "GD/Model catalog")]
    public sealed class ModelCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string group;      // the folder: "Ships", "Rocks"…
            public string name;       // readable: "Max Fighter", "Rock Round 2"
            public string path;       // under Art/Models, e.g. "Ships/maxf.glb"
            public GameObject model;
            public GameObject parts;  // its own library, "<id>_parts.glb" beside it (the Lab room's lab_parts.glb); null: the shared parts.glb

            /// <summary>The library this model's "part:name#n" nodes are filled from: its own when it has one, else <paramref name="shared"/> (parts.glb).</summary>
            public GameObject Library(GameObject shared) => parts ? parts : shared;
        }

        /// <summary>Metres in one model unit (one grid cell), read from design/gdd-data.js → art.scale.cell by DebugMenuSetup. The models are in cells.</summary>
        public float metersPerUnit = 1f;

        public Entry[] entries = Array.Empty<Entry>();
    }
}
