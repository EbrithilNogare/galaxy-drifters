using System.Collections.Generic;
using System.Linq;
using GD.EditorTools;

namespace GD.Features.Trade.Editor
{
    /// <summary>Writes the model list of the Trade View (Features/Trade/View/Resources/TradeModels.asset, a ModelSet): the Crane line place_trade.glb (art/specs/place_trade.md), the Earth of the space view, and every module's model at every
    /// size a mark gives it (the ids the Fit screen draws too), with parts.glb. A model reaches a player only when something refers to it, so this asset is that reference. Safe to run again:
    /// <c>node tools/unity.js run GD.Features.Trade.Editor.TradeSetup.Run</c> (ProjectSetup does not call it; an editmode test fails when the asset is out of date).</summary>
    public static class TradeSetup
    {
        public const string Asset = "Assets/_Game/Features/Trade/View/Resources/TradeModels.asset";

        public static List<string> Wanted() => new[] { "place_trade", "globe_terran", "planet_rocky", "planet_gas", "planet_moon", "ringed_gas" }.Concat(FitSetup.Wanted()).Distinct().ToList();

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Trade/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }
    }
}
