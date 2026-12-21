using System;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>A lost ship whose last station is in another system (docs/design/04-combat-death.md): when the loss is over (<see cref="ShipLoss.Settled"/>) the game is built again from the save that
    /// <see cref="Travel.Respawn"/> makes, the way a jump does it (<see cref="GameRoot.Restart"/>). When the ship wakes in this system nothing happens here; when no save comes of it, one warning is logged and the game goes on here.</summary>
    public sealed class RespawnTrip
    {
        public static void Attach(ViewContext view, DataSet data, SaveRules rules, int player, SaveData basis)
        {
            view.Loss.Settled += _ =>
            {
                var sim = view.Driver.Sim;
                SaveData next;
                try { next = Travel.Respawn(data, sim, player, basis, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); }
                catch (Exception x) { Debug.LogWarning("respawn: the save of the last station's system could not be made (" + x.GetType().Name + "); the ship wakes here"); next = null; }
                if (next != null) GameRoot.Restart(next, rules);
                else Travel.StayHere(sim);
            };
        }
    }
}
