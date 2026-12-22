using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Levels.Sim
{
    /// <summary>One star class of the pilot's ranks, an entry of data/ranks.json (docs/design/08-progress.md → Ranks; the user's round 3 pick "Star classes" with steps on an orbit): from the cool red M to the
    /// hot blue O, then what an O star becomes, in order. A class lasts <see cref="Levels"/> levels; the levels inside it are its steps. The classes together cover levels 1 to 46; past them the last class stays, full.
    /// The colour, the size (0 to 1) and, past O, the shape are how the level badge tells the classes apart. No rule of the game reads ranks: the View shows them.</summary>
    public sealed class StarRank : IEntry
    {
        public string Id { get; }
        public string Letter { get; }
        public string Name { get; }
        public int Levels { get; }
        /// <summary>#rrggbb.</summary>
        public string Color { get; }
        public float Size { get; }
        /// <summary>A silhouette of its own (GD.UI RankShapes draws it); "" = the plain star.</summary>
        public string Shape { get; }

        static string[] Shapes() => new[] { "wr", "nova", "neutron", "pulsar", "bhole" };

        public StarRank(Fields f)
        {
            Id = f.String("id"); Letter = f.String("letter"); Name = f.String("name"); Levels = f.Int("levels"); Color = f.String("color"); Size = f.Float("size");
            Shape = f.Has("shape") ? f.String("shape") : "";
            if (Shape.Length > 0 && System.Array.IndexOf(Shapes(), Shape) < 0) throw f.Bad("shape", $"is \"{Shape}\", must be one of {string.Join(", ", Shapes())}");
            if (Levels < 1 || Levels > 6) throw f.Bad("levels", $"is {Levels}, must be 1 to 6 (the badge's orbit holds six step stars)");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (!(Size >= 0f && Size <= 1f)) throw f.Bad("size", $"is {Size}, must be 0 to 1");
            if (Letter.Length != 1) throw f.Bad("letter", $"is \"{Letter}\", must be one letter");
        }

        public static Topic<StarRank> Topic() => new Topic<StarRank>("ranks", f => new StarRank(f));

        /// <summary>The class of a level and the step inside it (1 = its first level): the classes in the order of the file, each <see cref="Levels"/> long; a level past the last class is the last class's last step.
        /// Null when the file has no class.</summary>
        public static (StarRank rank, int step)? Of(IReadOnlyList<StarRank> ranks, int level)
        {
            if (ranks.Count == 0) return null;
            var left = level < 1 ? 1 : level;
            foreach (var r in ranks)
            {
                if (left <= r.Levels) return (r, left);
                left -= r.Levels;
            }
            var last = ranks[ranks.Count - 1];
            return (last, last.Levels);
        }
    }
}
