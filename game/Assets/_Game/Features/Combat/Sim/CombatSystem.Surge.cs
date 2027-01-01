using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The answer to a ship that shoots from outside an enemy's reach (docs/design/04-combat-death.md → The surge): after <see cref="CombatTuning.SurgeAfter"/> seconds of that it stops, its engines flare up, and it
    /// dashes at the ship until it is well in reach, or its dash is over; then it cannot for a while. So distance pays, but not for a whole fight.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>The share of its reach it dashes into.</summary>
        const float SurgeTo = 0.6f;

        void Surge(Simulation sim, int id, ref Fighter f, Vec2 here)
        {
            var world = sim.World;
            if (!world.Npcs.Has(id) || !world.Ships.Has(f.Target) || !fighters.Has(f.Target) || !f.Surges) { f.Surge = 0; return; }
            if (f.Surge < 0) { f.Surge++; return; }   // it rests
            var npc = world.Npcs.Get(id);
            if (npc.Shell || npc.Shut || npc.Holds || f.LanceAiming || f.Ramming) return;
            var to = world.Bodies.Get(f.Target).Pos - here;
            var d = to.Length;
            var reach = Reach(world, id);
            if (f.Surge < t.SurgeFrom)
            {
                if (d <= reach) f.Surge = 0;
                else if (fighters.Get(f.Target) is { Beaming: true } shooter && shooter.Target == id && ++f.Surge == t.SurgeFrom) sim.Emit(new Event(Combat.Surges, id, f.Target, here));
                return;
            }
            f.Surge++;
            var dashing = f.Surge > t.SurgeGo;
            if (dashing && d <= reach * SurgeTo || f.Surge > t.SurgeGo + Simulation.Ticks(t.SurgeDash)) { f.Surge = -(foes.TryGetValue(npc.FoeId, out var foe) && foe.SurgeRest > 0f ? Simulation.Ticks(foe.SurgeRest) : Simulation.Ticks(t.SurgeRest)); return; }
            Course(world, id, dashing ? to * (t.SurgeSpeed / d) : Vec2.Zero);
        }
    }
}
