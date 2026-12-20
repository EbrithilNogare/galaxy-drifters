using System;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>The materials the model viewer's Materials page shows, in list order. Written by Editor/MaterialSetup (which also makes the .mat files from its table); an editmode test fails when it is out of date.</summary>
    [CreateAssetMenu(fileName = "MaterialCatalog", menuName = "GD/Material catalog")]
    public sealed class MaterialCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string group;      // "Paint", "Metal", "Stone"…
            public string name;       // readable: "Hull Plating"
            public string note;       // what it is for, one line
            public Material material;
        }

        public Entry[] entries = Array.Empty<Entry>();
    }
}
