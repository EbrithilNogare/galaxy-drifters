using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>Two sides that fight each other (docs/design/04-combat-death.md → Two sides; the Krett and the Wenna in the Burn): a calm ship that sees no player looks for the nearest ship of the pack its foe is at war with, and hunts it like a
    /// player, with its own pack beside it. Only where a player is near enough to see it, so a battle begins when somebody comes. Who is hit by the player turns on the player.</summary>
    public sealed partial class CombatSystem
    {
        const int LookEvery = 10;   // ticks between two looks of one ship

        void War(World world, int id, ref Fighter f, Vec2 here, int tick)
        {
            if ((tick + id) % LookEvery != 0 || !foes.TryGetValue(world.Npcs.Get(id).FoeId, out var foe) || foe.Fights == null || !Watched(world, here)) return;
            int best = 0;
            var nearest = f.Sensors;
            for (int other = 1; other < world.NextId; other++)
            {
                if (other == id || !fighters.Has(other) || fighters.Get(other).Hp <= 0 || !world.Bodies.Has(other) || PackOf(world, other)?.Pack != foe.Fights) continue;
                if (world.Npcs.Get(other).Asleep || Safe(world.Bodies.Get(other).Pos)) continue;
                var d = (world.Bodies.Get(other).Pos - here).Length;
                if (d < nearest) { nearest = d; best = other; }
            }
            if (best != 0) Attack(world, id, best, ref f);
        }

        bool Watched(World world, Vec2 here)
        {
            for (int p = 1; p < world.NextId; p++)
                if (world.Ships.Has(p) && world.Bodies.Has(p) && (world.Bodies.Get(p).Pos - here).Length <= warReach) return true;
            return false;
        }

        /// <summary>What a beam does to that target: a side hurts the other side less than the player, and a ship the other side hits hits back.</summary>
        float AtWar(World world, int target, int shooter, float damage)
        {
            if (!world.Npcs.Has(shooter) || !world.Npcs.Has(target)) return damage;
            ref var f = ref fighters.Get(target);
            if (!f.Angry) Attack(world, target, shooter, ref f);
            return damage * t.WarDamage;
        }
    }
}
