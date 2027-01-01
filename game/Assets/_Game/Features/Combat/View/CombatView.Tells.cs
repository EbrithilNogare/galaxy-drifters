using GD.Core.Sim;

namespace GD.Features.Combat.View
{
    /// <summary>What one should know of an enemy, in a sentence of data/foes.json ("tells"): at the top for a few seconds when a player clicks a ship of another kind than the last one (docs/design/07-ui-controls.md → Fighting). Any other line of the fight goes first.</summary>
    public sealed partial class CombatView
    {
        const float TellSeconds = 6f;
        string told;
        long tellUntil;

        string Tells(Simulation sim)
        {
            var kind = focused != 0 && sim.World.Npcs.Has(focused) ? sim.World.Npcs.Get(focused).FoeId : null;
            if (kind == null || !foes.TryGetValue(kind, out var foe) || foe.Tells == null) return null;
            if (kind != told) { told = kind; tellUntil = sim.Tick + (long)(TellSeconds * Simulation.TickRate); }
            return sim.Tick < tellUntil ? foe.Tells : null;
        }
    }
}
