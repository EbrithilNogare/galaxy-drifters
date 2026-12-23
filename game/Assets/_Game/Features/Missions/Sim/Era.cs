using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Missions.Sim
{
    /// <summary>A stretch of the world's past on the history time line (data/eras.json, listed oldest first; docs/design/09-world.md → History): which main missions' lines tell of it, the older first.</summary>
    public sealed class Era : IEntry, ILinks
    {
        public string Id { get; }
        public string Name { get; }
        public string[] Missions { get; }

        public Era(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Missions = f.Strings("missions");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var m in Missions) yield return ("missions", m);
        }

        public static Topic<Era> Topic() => new Topic<Era>("eras", f => new Era(f));
    }
}
