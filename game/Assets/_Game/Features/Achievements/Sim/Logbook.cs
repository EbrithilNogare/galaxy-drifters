using GD.Core.Sim;

namespace GD.Features.Achievements.Sim
{
    /// <summary>The pilot's log: how long the game was played and how far the ship flew. It runs before <see cref="AchievementsSystem"/> and says both as events (one a minute, one every <see cref="Stretch"/> cells), so data/achcounts.json counts
    /// them like everything else and the save needs nothing new; what is short of a whole minute or stretch when the game is left is not kept. The way is the ship's own speed, so a jump or a return home adds nothing.</summary>
    public sealed class Logbook : ISystem
    {
        /// <summary>A minute was played: entity = the ship.</summary>
        public const string Minute = "log.minute";
        /// <summary>The ship flew on: entity = the ship, value = how many cells since the last time (whole stretches).</summary>
        public const string Flown = "log.flown";
        public const int MinuteTicks = 60 * Simulation.TickRate, Stretch = 100;

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var stores = world.Find<Achieved>();
            if (stores == null) return;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!stores.Has(id)) continue;
                ref var a = ref stores.Get(id);
                if (++a.Ticks >= MinuteTicks) { a.Ticks = 0; sim.Emit(new Event(Minute, id)); }
                if (!world.Bodies.Has(id)) continue;
                a.Way += world.Bodies.Get(id).Vel.Length * Simulation.Dt;
                if (a.Way < Stretch) continue;
                var cells = (int)(a.Way / Stretch) * Stretch;
                a.Way -= cells;
                sim.Emit(new Event(Flown, id, value: cells));
            }
        }
    }
}
