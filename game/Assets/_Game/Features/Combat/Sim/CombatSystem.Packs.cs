using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>Packs (docs/design/04-combat-death.md → Packs; the Krett): foes of data/foes.json with the same <see cref="Foe.Pack"/> that fly near each other fight together. When one starts to hunt, every calm one within
    /// data/combat.json <see cref="CombatTuning.PackReach"/> of it hunts the same ship. A pack that still hunts after its foe's <see cref="Foe.CallSeconds"/> calls the nearest calm pack of its kind, wherever that is in the
    /// system, once per hunt; the called one flies in, and calls the next when its own time is up, until <see cref="CombatTuning.CallMost"/> have been called. Beat a pack fast, or leave.</summary>
    public sealed partial class CombatSystem
    {
        const int HasCalled = -1;

        Foe PackOf(World world, int id) =>
            world.Npcs.Has(id) && foes.TryGetValue(world.Npcs.Get(id).FoeId, out var foe) && foe.Pack != null ? foe : null;

        /// <summary>One that could join: of that pack's kind, alive, calm and awake.</summary>
        bool Joins(World world, int id, string pack)
        {
            if (!fighters.Has(id) || !world.Bodies.Has(id) || PackOf(world, id) is not { } foe || foe.Pack != pack) return false;
            var f = fighters.Get(id);
            var n = world.Npcs.Get(id);
            return !f.Angry && f.Hp > 0 && !n.Asleep && !n.Silent && n.Apart == 0;
        }

        /// <summary>The ones near <paramref name="id"/> hunt what it hunts. Only from ship to ship within reach of that one, so two packs near each other stay two.</summary>
        void Rally(World world, int id, int prey, int patience, int chain = 0)
        {
            if (PackOf(world, id) is not { } foe) return;
            var here = world.Bodies.Get(id).Pos;
            for (int other = 1; other < world.NextId; other++)
            {
                if (other == id || !Joins(world, other, foe.Pack) || (world.Bodies.Get(other).Pos - here).Length > packReach) continue;
                ref var f = ref fighters.Get(other);
                Turn(world, other, prey, ref f);
                f.Away = -patience; f.Chain = chain;
            }
        }

        /// <summary>One tick of a hunting pack ship: its time runs while the ship hunted is in reach of memory; at the end the nearest calm pack is called, once for all who hunt together.</summary>
        void Count(Simulation sim, int id, ref Fighter f)
        {
            var world = sim.World;
            if (!world.Ships.Has(f.Target)) return;   // against the other side nobody is called
            if (f.Call == HasCalled || f.Away != 0 || PackOf(world, id) is not { } foe || foe.CallSeconds <= 0f) return;
            if (++f.Call < Simulation.Ticks(foe.CallSeconds)) return;
            var here = world.Bodies.Get(id).Pos;
            if (f.Chain >= t.CallMost) return;   // the last that comes
            int next = 0;
            var nearest = float.MaxValue;
            for (int other = 1; other < world.NextId; other++)
            {
                if (other == id) continue;
                if (Joins(world, other, foe.Pack))
                {
                    var d = (world.Bodies.Get(other).Pos - here).Length;
                    if (d < nearest) { nearest = d; next = other; }
                }
                else if (fighters.Has(other) && fighters.Get(other).Angry && fighters.Get(other).Target == f.Target && PackOf(world, other)?.Pack == foe.Pack
                    && world.Bodies.Has(other) && (world.Bodies.Get(other).Pos - here).Length <= packReach) fighters.Get(other).Call = HasCalled;
            }
            f.Call = HasCalled;
            if (next == 0) return;
            var prey = f.Target;
            ref var called = ref fighters.Get(next);
            Turn(world, next, prey, ref called);
            called.Chain = f.Chain + 1;
            called.Away = -patienceTicks;   // it is far away: it may fly that long before it forgets whom it was called for
            Rally(world, next, prey, patienceTicks, f.Chain + 1);
            sim.Emit(new Event(Combat.Called, id, next, value: foe.CallSeconds));
        }
    }
}
