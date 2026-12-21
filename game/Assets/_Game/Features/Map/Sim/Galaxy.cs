using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Map.Sim
{
    /// <summary>A galaxy, one entry of data/galaxies.json (docs/design/03-universe-zones.md): its name and shape (the Map screen draws the shape behind its systems), the zones in it, how hard its enemies are,
    /// whether the player has its charts (<see cref="Charted"/>: only then its systems have names), the galaxy its black hole leads on to and where it stands on the screen of the four galaxies (<see cref="At"/>, 0 to 1 across and down).</summary>
    public sealed class Galaxy : IEntry, ILinks
    {
        public const string TopicName = "galaxies";
        public string Id { get; }
        public string Name { get; }
        /// <summary>spiral, barred, irregular or ring: the picture of its dust.</summary>
        public string Shape { get; }
        public string[] Zones { get; }
        public float Enemies { get; }
        public float StationAway { get; }
        public string Note { get; }
        public bool Charted { get; }
        /// <summary>The galaxy its black hole leads to, or "" when it is the last.</summary>
        public string HoleTo { get; }
        public float AtX { get; }
        public float AtY { get; }

        public Galaxy(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Shape = f.String("shape"); Zones = f.Strings("zones");
            Enemies = f.Float("enemies"); StationAway = f.Float("stationAway"); Note = f.String("note");
            Charted = f.Bool("charted"); HoleTo = f.String("holeTo");
            var at = f.Floats("at");
            if (!(Enemies >= 0 && Enemies <= 50)) throw f.Bad("enemies", $"is {Enemies}, must be 0 to 50");
            if (!(StationAway >= 0 && StationAway <= 300000)) throw f.Bad("stationAway", $"is {StationAway}, must be 0 to 300000");
            if (Shape != "spiral" && Shape != "barred" && Shape != "irregular" && Shape != "ring") throw f.Bad("shape", $"is \"{Shape}\", must be spiral, barred, irregular or ring");
            if (Zones.Length == 0) throw f.Bad("zones", $"is empty");
            if (at.Length != 2 || !(at[0] >= 0f && at[0] <= 1f && at[1] >= 0f && at[1] <= 1f)) throw f.Bad("at", $"must be two numbers from 0 to 1 (across, down)");
            AtX = at[0]; AtY = at[1];
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var z in Zones) yield return ("zones", z);
            if (HoleTo.Length > 0) yield return (TopicName, HoleTo);
        }

        public static Topic<Galaxy> Topic() => new Topic<Galaxy>(TopicName, f => new Galaxy(f));
    }
}
