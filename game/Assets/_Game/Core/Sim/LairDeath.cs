namespace GD.Core.Sim
{
    /// <summary>All the save has to hold of a boss that was killed (docs/design/03-universe-zones.md → Lairs): which lair (an id of data/lairs.json) and when its boss died, in unix seconds. One per lair whose boss is still away; a lair
    /// that is not listed has its boss at home. Features/Lairs makes and reads the list, Core only carries it (<see cref="SaveData.Lairs"/>).</summary>
    public readonly struct LairDeath
    {
        public readonly string Lair;
        public readonly long At;

        public LairDeath(string lair, long at) { Lair = lair; At = at; }
    }
}
