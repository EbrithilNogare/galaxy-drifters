using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What the Krett modules do to a beam (docs/design/04-combat-death.md → Weapons): a Shard Laser's jumps on to a second enemy, a Prism Plate sends a part of it back.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>One tick of a beam of <paramref name="dps"/> along <paramref name="way"/>. A plate on the ship it hits throws its share back at the shooter: only beams, never what is thrown back, so two plates end it.</summary>
        void Beam(Simulation sim, int shooter, int target, float dps, Vec2 way)
        {
            var damage = dps * beamBoost * Simulation.Dt;
            var back = way.Length > 1e-4f ? way * (-1f / way.Length) : new Vec2(0, 1);
            Hit(sim, target, shooter, damage, back);
            var world = sim.World;
            if (!world.Ships.Has(target) || !world.Stats.Has(target) || !fighters.Has(shooter)) return;
            var prism = world.Stats.Get(target).Prism;
            if (prism > 0f) Hit(sim, shooter, target, damage * prism, back * -1f);
        }

        /// <summary>The enemy a split beam jumps to: the nearest to <paramref name="target"/> within <see cref="CombatTuning.ShardReach"/> that already fights this ship (a bystander is never hit), or 0.</summary>
        int Second(World world, int ship, int target)
        {
            var at = world.Bodies.Get(target).Pos;
            var best = 0;
            var near = t.ShardReach / Ships.PixelsPerCell;
            for (int id = 1; id < world.NextId; id++)
            {
                if (id == target || !Fightable(world, id) || !fighters.Get(id).Angry || fighters.Get(id).Target != ship || !world.Bodies.Has(id)) continue;
                var d = (world.Bodies.Get(id).Pos - at).Length;
                if (d <= near) { near = d; best = id; }
            }
            return best;
        }
    }
}
