using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;

namespace GD.Features.Map.View
{
    /// <summary>The short list of what the stations of a system sell, behind the key Goods of its plate (closed until it is pressed): the highest marks first, what every station has in grey.</summary>
    public sealed partial class MapScreen
    {
        /// <summary>What the stations of a system sell, each module once, at the highest mark sold there.</summary>
        List<(ShopGood good, string station)> GoodsIn(StarNode node)
        {
            var found = new List<(ShopGood good, string station)>();
            var sim = view.Driver.Sim;
            if (sim == null || view.Hud.GoodsOf == null || !(view.Hud.StationsOf(node.Id) is { } stations)) return found;
            foreach (var station in stations)
                foreach (var good in view.Hud.GoodsOf(sim, view.Player, station) ?? System.Array.Empty<ShopGood>())
                {
                    var at = found.FindIndex(f => f.good.Name == good.Name);
                    if (at < 0) found.Add((good, station)); else if (good.Mark > found[at].good.Mark) found[at] = (good, station);
                }
            return found;
        }

        bool Sells(StarNode node) => GoodsIn(node).Count > 0;

        /// <summary>The list as lines of the card; false: nothing is sold there.</summary>
        bool Goods(List<Line> into, StarNode node)
        {
            var goods = GoodsIn(node);
            if (goods.Count == 0) return false;
            var stations = view.Hud.StationsOf(node.Id);
            if (!big) into.Add(new Line { Name = "Station", Icon = "Dock", Text = string.Join(", ", stations) });
            for (var mark = 9; mark > 0; mark--)
                foreach (var (good, station) in goods)
                {
                    if (good.Mark != mark) continue;
                    var at = stations.Length > 1 ? station.Split(' ')[0] : "";   // which of the two sells it
                    var price = at.Length > 0 && big ? "" : (at.Length > 0 ? "  " : "") + UiWords.Spaced(good.Price) + UiWords.LD;   // a phone has room for one of the two
                    into.Add(new Line { Name = "Good " + good.Name, Text = good.Name + " M" + mark, Right = at + price, Ink = mark > 1 ? Palette.White : Palette.Label, Group = !big && into.Count == 1, Flush = big, Spare = mark > 1 ? 1 : 2 });
                }
            var shots = goods.FindAll(g => g.good.Mark == 0).ConvertAll(g => g.good.Name);   // what has no mark: the charges for the fight keys
            if (shots.Count > 0) into.Add(new Line { Name = "Shots", Icon = big ? null : "Laser", Text = string.Join(", ", shots), Ink = Palette.Label, Group = !big, Flush = big, Spare = 3 });
            return true;
        }
    }
}
