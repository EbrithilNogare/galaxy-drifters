using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    public sealed partial class CombatSystem
    {
        /// <summary>Says what this tick did to a ship's beam, for whoever draws or plays it: over, or what it started to burn.</summary>
        void Tell(Simulation sim, int id, bool before, in Fighter f)
        {
            if (before && !f.Beaming) sim.Emit(new Event(Combat.Rest, id));
            if (!before && f.Beaming && fighters.Has(f.Target)) sim.Emit(new Event(fighters.Get(f.Target).Shield > 0f ? Combat.OnShield : Combat.OnHull, f.Target, id));
        }
    }
}
