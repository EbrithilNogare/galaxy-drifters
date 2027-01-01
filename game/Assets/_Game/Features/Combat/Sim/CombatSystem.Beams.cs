using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What the Krett modules do to a beam (docs/design/04-combat-death.md → Weapons): a Shard Laser's jumps on to two more enemies, a Prism Plate sends a part of it back.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>One tick of a beam of <paramref name="dps"/> along <paramref name="way"/>. A plate on the ship it hits throws its share back at the shooter: only beams, never what is thrown back, so two plates end it.</summary>
        void Beam(Simulation sim, int shooter, int target, float dps, Vec2 way)
        {
            var damage = dps * beamBoost * Simulation.Dt;
            var back = way.Length > 1e-4f ? way * (-1f / way.Length) : new Vec2(0, 1);
            Drink(shooter, Hit(sim, target, shooter, damage, back));
            var world = sim.World;
            if (!world.Ships.Has(target) || !world.Stats.Has(target) || !fighters.Has(shooter)) return;
            var prism = world.Stats.Get(target).Prism;
            if (prism <= 0f) return;
            Hit(sim, shooter, target, damage * prism, back * -1f);
            sim.Emit(new Event(Combat.Thrown, shooter, target));
        }

        /// <summary>One tick of the two beams that go on from the enemy a Shard Laser hits, <paramref name="dps"/> each.</summary>
        void Shatter(Simulation sim, int id, ref Fighter f, float dps)
        {
            var world = sim.World;
            var from = world.Bodies.Get(f.Target).Pos;
            f.Split = Next(world, id, f.Target, 0);
            f.SplitToo = f.Split == 0 ? 0 : Next(world, id, f.Target, f.Split);
            if (f.Split != 0) Beam(sim, id, f.Split, dps, world.Bodies.Get(f.Split).Pos - from);
            if (f.SplitToo != 0) Beam(sim, id, f.SplitToo, dps, world.Bodies.Get(f.SplitToo).Pos - from);
        }

        /// <summary>The enemy a split beam jumps to: the nearest to <paramref name="target"/> but <paramref name="not"/>, within <see cref="CombatTuning.ShardReach"/>, that already fights this ship (a bystander is never hit), or 0.</summary>
        int Next(World world, int ship, int target, int not)
        {
            var at = world.Bodies.Get(target).Pos;
            var best = 0;
            var near = t.ShardReach / Ships.PixelsPerCell;
            for (int id = 1; id < world.NextId; id++)
            {
                if (id == target || id == not || !Fightable(world, id) || !fighters.Get(id).Angry || fighters.Get(id).Target != ship || !world.Bodies.Has(id)) continue;
                var d = (world.Bodies.Get(id).Pos - at).Length;
                if (d <= near) { near = d; best = id; }
            }
            return best;
        }

        /// <summary>One tick of a beam: damage to the shield first; what is left goes to HP. A shield that this tick emptied waits <see cref="CombatTuning.ShieldPause"/> before it recharges.
        /// Returns what the shield took. Being hit starts combat (no HP repair for <see cref="CombatTuning.CombatSeconds"/>). A hit ship that is an NPC gets angry at the shooter and fires back.</summary>
        float Hit(Simulation sim, int target, int shooter, float damage, Vec2 towardShooter)
        {
            var shell = sim.World.Npcs.Has(target) && (sim.World.Npcs.Get(target).Shell || sim.World.Npcs.Get(target).Shut);   // something else takes the hit: it is told, not hurt
            damage = shell ? 0f : AtWar(sim.World, target, shooter, damage);
            ref var f = ref fighters.Get(target);
            if (sim.World.Ships.Has(target)) Note(sim.World, f, shooter, damage);
            f.Hits++; f.Quiet = 0;
            if (f.Hides) Reveal(sim.World, target, ref f);
            if (sim.World.Ships.Has(target)) sim.World.Ships.Get(target).CombatUntil = sim.Tick + quietTicks; f.HitDir = towardShooter; f.HitShield = f.Shield > 0 || shell;
            var soaked = Math.Min(f.Shield, damage);
            f.Shield -= soaked;
            f.Hp -= damage - soaked;
            Flesh.Cut(sim.World, target, damage - soaked);
            if (soaked > 0 && f.Shield <= 0) f.ShieldDown = pauseTicks;
            var world = sim.World;
            if (damage > 0f && world.Ships.Has(shooter)) hurtByPlayer[target] = shooter;   // your beam, what a Shard Laser splits off, what a Prism Plate throws back
            if (world.Npcs.Has(target) && world.Ships.Has(shooter)) Attack(world, target, shooter, ref f);
            if (f.Hp <= 0) AddDead(target);
            return soaked;
        }

        /// <summary>Seconds a torn silk takes to be spun again, once nobody has hit it for <see cref="CombatTuning.CombatSeconds"/>.</summary>
        const float SpinSeconds = 3f;

        void Spin(ref Fighter f)
        {
            if (f.Quiet >= quietTicks && f.Shield < f.ShieldMax) f.Shield = Math.Min(f.ShieldMax, f.Shield + f.ShieldMax * Simulation.Dt / SpinSeconds);
        }
    }
}
