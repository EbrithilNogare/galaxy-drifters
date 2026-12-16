using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>The player's salvage (docs/design/02-resources.md → Salvage): kept apart from the cargo, never lost with the ship. Core's type, because Combat fills it (wrecks) and Trade spends it (module costs) and neither knows the other; the store is made by Combat. One <see cref="Stock"/> of every salvage resource.</summary>
    public struct Salvage
    {
        public Stock Items;

        public static ulong Hash(ulong h, in Salvage s) => s.Items.Hash(h);

        public static void State(in Salvage s, Json e) => e.Add("salvage", s.Items.Describe());
    }
}
