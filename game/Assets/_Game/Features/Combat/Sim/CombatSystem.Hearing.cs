using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The Umbra (docs/design/04-combat-death.md → Hearing): they hear ships (Core's <see cref="Noise"/>) and see nothing. Neither the dark, a cloak, lights turned off nor a Lightless Drive hides a ship from them; only flying slowly with the guns off does.
    /// This part tells Core whose guns are on.</summary>
    public sealed partial class CombatSystem
    {
        Store<Gunfire> gunfire;

        void Sound(World world, int id, in Fighter f)
        {
            if (!world.Ships.Has(id)) return;
            if (!gunfire.Has(id)) gunfire.Set(id, new Gunfire { On = f.Firing });
            else gunfire.Get(id).On = f.Firing;
        }
    }
}
