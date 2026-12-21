using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>Something only a mission can give the pilot (an entry of data/technologies.json; docs/design/08-progress.md → Technology): its id is what a mission's "gives" names, <see cref="Level"/> the level a mission that gives it must ask
    /// (a data test keeps the two together). The pilot owns it once the mission that gives it is done (<see cref="MissionsFeature.Owns"/>); until then it is locked. What owning it lets the pilot do is another feature's, which names the event
    /// <see cref="MissionsFeature.GaveOf"/> builds from the id, as Jump does for the drive.</summary>
    public sealed class Technology : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public int Level { get; }

        public Technology(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Level = f.Int("level");
            if (Id.Length < 1 || Id.Length > 32 || Id.IndexOf(':') >= 0) throw f.Bad("id", $"is \"{Id}\", must be 1 to 32 characters without a colon");
            if (Name.Length < 1 || Name.Length > 24) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 24");
            if (Level < 0 || Level > 100) throw f.Bad("level", $"is {Level}, must be 0 (none asked) to 100");
        }

        public static Topic<Technology> Topic() => new Topic<Technology>("technologies", f => new Technology(f));

        /// <summary>The technology of that id, or null.</summary>
        public static Technology Find(DataSet data, string id)
        {
            foreach (var t in data.Get(Topic())) if (t.Id == id) return t;
            return null;
        }
    }
}
