using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What a kill of the player says and pays.</summary>
    public sealed partial class CombatSystem
    {
        void Paid(Simulation sim, int id, int killer, string foe, string cls, Vec2 pos)
        {
            var world = sim.World;
            Foe kind = null;
            if (foe != null) foes.TryGetValue(foe, out kind);
            if (kind != null) Antimatter.Give(world, killer, kind.Antimatter);
            sim.Emit(new Event(kind != null && kind.Boss ? Combat.BossKilled : Combat.EnemyKilled, killer, id, pos));
            if (kind != null) sim.Emit(new Event(kind.Boss ? Combat.KilledOf(foe) : Combat.EnemyKilledOf(foe), killer, id, pos));
            if (cls != null && classes.TryGetValue(cls, out var fell) && world.Ships.Has(killer) && classes.TryGetValue(world.Ships.Get(killer).Class ?? "", out var own) && Combat.SizesOver(own, fell) is var over && over >= 2)
                sim.Emit(new Event(Combat.Bigger, killer, id, pos, over));
        }
    }
}
