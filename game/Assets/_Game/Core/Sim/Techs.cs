using System;

namespace GD.Core.Sim
{
    /// <summary>The technologies a pilot owns (ids of data/technologies.json; docs/design/08-progress.md → Technology), on the player's ship. The missions write it; a shop asks before it sells what needs one. A game without missions has none, and
    /// then nothing is locked.</summary>
    public struct Techs
    {
        public string[] Owned;

        /// <summary>May the pilot use what needs <paramref name="tech"/> (null: nothing needed)?</summary>
        public static bool Has(World world, int ship, string tech)
        {
            var store = world.Find<Techs>();
            return tech == null || store == null || !store.Has(ship) || Array.IndexOf(store.Get(ship).Owned, tech) >= 0;
        }

        public static ulong Hash(ulong h, in Techs t)
        {
            foreach (var id in t.Owned) h = SimHash.Text(h, id);
            return h;
        }
    }
}
