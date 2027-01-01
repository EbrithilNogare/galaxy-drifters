using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Guide.Sim
{
    /// <summary>The cheat sheet (docs/design/07-ui-controls.md → Cheat sheet): short pages that say what is what. It has no rules, so its Sim folder holds only the pages it reads (data/guide.json: <see cref="GuidePage"/>). Its line in
    /// App/Sim/FeatureList.cs is <see cref="Topics"/>; its View is GuideView. What the pilot has met is asked through <see cref="IMet"/>, which the game's composition root answers, so the sheet knows no other feature.</summary>
    public static class GuideFeature
    {
        public static Topic[] Topics() => new Topic[] { GuidePage.Topic() };

        /// <summary>The groups of the sheet, in the order of the data.</summary>
        public static List<GuidePage> Groups(DataSet data)
        {
            var groups = new List<GuidePage>();
            foreach (var p in data.Get(GuidePage.Topic())) if (p.IsGroup) groups.Add(p);
            return groups;
        }

        /// <summary>Every page that can be opened, in the order of the data.</summary>
        public static List<GuideSheet> Sheets(DataSet data)
        {
            var sheets = new List<GuideSheet>();
            foreach (var p in data.Get(GuidePage.Topic())) sheets.AddRange(p.Sheets);
            return sheets;
        }

        /// <summary>The words kept under that id ("gives-shield"), or null.</summary>
        public static string Words(DataSet data, string id)
        {
            foreach (var p in data.Get(GuidePage.Topic())) if (p.Id == id && p.IsWords) return p.Text;
            return null;
        }
    }

    /// <summary>What the pilot has met so far, from what the save knows.</summary>
    public interface IMet
    {
        /// <summary>Whether the pilot has met an entry of a topic; a topic nothing keeps a record of is always met.</summary>
        bool Knows(Simulation sim, int player, string topic, string id);

        /// <summary>The level a module is shown at: the best one owned, else the lowest seen in a shop; 0: never met.</summary>
        int MarkOf(Simulation sim, int player, string module);

        /// <summary>The systems the pilot has been in that have this zone, rule or ore, in the order of the star map.</summary>
        List<(string Id, string Name)> Systems(Simulation sim, int player, string topic, string id);
    }
}
