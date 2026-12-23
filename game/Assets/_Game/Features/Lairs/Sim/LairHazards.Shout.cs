using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>A boss that hears (<see cref="GD.Features.Lairs.Sim.Shout"/>, the Listener): it holds its fire and listens, then shouts at every ship it hears. Who stops the engines and the guns in time is not heard, and has it helpless for a moment.</summary>
    public sealed partial class LairHazards
    {
        void Shout(Simulation sim, ref Lair l, Shout plan)
        {
            var world = sim.World;
            if (l.Boss == 0 || !world.Npcs.Has(l.Boss) || world.Npcs.Get(l.Boss).Follow == 0)   // nobody to listen for: calm again
            {
                l.NextShout = Ticks(plan.EverySeconds); l.Listening = l.Lost = 0;
                if (l.Boss != 0 && world.Npcs.Has(l.Boss)) world.Npcs.Get(l.Boss).Holds = false;
                return;
            }
            if (l.Lost > 0) l.Lost--;
            else if (l.Listening > 0) { if (--l.Listening == 0) Cry(sim, ref l, plan); }
            else if (--l.NextShout <= 0)
            {
                l.Listening = Ticks(plan.ListenSeconds);
                sim.Emit(new Event(LairsFeature.Listens, l.Boss, point: world.Bodies.Get(l.Boss).Pos));
            }
            world.Npcs.Get(l.Boss).Holds = l.Listening > 0 || l.Lost > 0;
        }

        void Cry(Simulation sim, ref Lair l, Shout plan)
        {
            var world = sim.World;
            var from = world.Bodies.Get(l.Boss).Pos;
            int heard = 0, first = 0;
            for (int i = 0; i < playerCount; i++)
            {
                var to = from - world.Bodies.Get(players[i]).Pos;
                var d = to.Length;
                var hurt = d <= plan.Reach ? plan.Hurt(Noise.Of(world, players[i])) : 0f;
                if (hurt <= 0f) continue;
                if (heard++ == 0) first = players[i];
                sim.Emit(new Event(ShipEvents.Struck, players[i], 0, d > 1e-4f ? to * (1f / d) : new Vec2(0f, 1f), hurt));
            }
            sim.Emit(new Event(LairsFeature.Shouted, l.Boss, first, from, heard));
            l.NextShout = Ticks(plan.EverySeconds);
            l.Lost = heard == 0 ? Ticks(plan.LostSeconds) : 0;
        }

        static int Ticks(float seconds) => (int)(seconds * Simulation.TickRate + .5f);
    }
}
