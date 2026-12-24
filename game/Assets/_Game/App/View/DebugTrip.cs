using System;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;

namespace GD.App.View
{
    /// <summary>The Debug menu's jump to any system (<see cref="DebugPlaces"/>): the game now is saved as standing at that system's start point and built again from it, as after a jump.</summary>
    static class DebugTrip
    {
        public static void Offer(TickDriver driver, DataSet data, SaveRules rules, int player, SaveData basis)
        {
            DebugPlaces.All = Travel.Systems(data);
            DebugPlaces.Go = id =>
            {
                if (!driver || driver.Sim == null) return;
                var save = Travel.To(data, driver.Sim, player, basis, id, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                if (save != null) GameRoot.Restart(save, rules);
            };
        }
    }
}
