using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The Umbra (docs/design/04-combat-death.md → The Umbra): they hear ships and see nothing. Neither the dark, a cloak, lights turned off nor a Lightless Drive hides a ship from them; only flying slowly does.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>How loud that ship is, <see cref="Noise.Idle"/> to 1, the share of their range from which those who hear find it: its engines, or everything while its guns are on.</summary>
        public static float Loudness(World world, int ship)
        {
            var fighters = world.Find<Fighter>();
            return fighters != null && fighters.Has(ship) && fighters.Get(ship).Firing ? 1f : Noise.Engines(world, ship);
        }
    }
}
