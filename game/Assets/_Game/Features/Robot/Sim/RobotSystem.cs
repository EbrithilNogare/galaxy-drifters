using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Robot.Sim
{
    /// <summary>Flies the robots. Runs after Fit (the module) and before Mining, which empties the rock a robot reached in the same tick.</summary>
    public sealed class RobotSystem : ISystem, IHasStores
    {
        /// <summary>How often an idle robot looks for a rock, and how much further than its reach it follows one (the ship moves on meanwhile).</summary>
        const int LookEvery = 6;
        const float Leash = 1.4f;

        readonly RobotTuning tuning;
        readonly PickupTuning pickup;
        Store<MiningBot> bots;

        public RobotSystem(DataSet data) { tuning = RobotTuning.Of(data); pickup = PickupTuning.Of(data); }

        public void AddStores(World world)
        {
            if (bots != null) throw new InvalidOperationException("this RobotSystem already belongs to a Simulation: make one per Simulation");
            bots = world.AddStore<MiningBot>(MiningBot.Hash, MiningBot.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !world.Bodies.Has(id)) continue;
                var has = RobotFeature.Has(world, id);
                if (!bots.Has(id)) { if (!has) continue; bots.Set(id, default); }
                ref var b = ref bots.Get(id);
                foreach (var c in sim.Commands) if (has && c.Type == RobotFeature.Switch && c.Entity == id) b.Off = !b.Off;
                Fly(sim, id, ref b, has && !b.Off);
            }
        }

        void Fly(Simulation sim, int ship, ref MiningBot b, bool works)
        {
            var world = sim.World;
            var home = world.Bodies.Get(ship).Pos;
            if (b.Does == RobotDoes.Docked) b.Pos = home;
            b.Before = b.Pos;
            if ((b.Pos - home).Length > tuning.Reach * 3f) { Dock(ref b, home); return; }   // the ship was put elsewhere (lost, a jump): it is aboard
            works = works && Room(world, ship);
            if (b.Does == RobotDoes.Grabs)
            {
                if (world.Alive(b.Target) && world.Pickups.Has(b.Target) && world.Pickups.Get(b.Target).Taken == 0) { if (Room(world, ship)) b.Skip = b.Target; }   // not emptied: nobody may take it; or the hold is full, then it comes back for the rest
                else if (--b.Left > 0) return;
                b.Does = RobotDoes.FliesHome;
            }
            if (b.Does == RobotDoes.FliesOut && !(works && Good(world, b.Target, b.Skip, home, tuning.Reach * Leash))) b.Does = RobotDoes.FliesHome;
            if (b.Does != RobotDoes.FliesOut && works && (b.Does == RobotDoes.FliesHome || sim.Tick % LookEvery == 0) && Nearest(world, home, b) is var rock && rock != 0)
            {
                b.Target = rock;
                b.Does = RobotDoes.FliesOut;
            }
            if (b.Does == RobotDoes.Docked) return;
            var speed = Math.Max(tuning.Speed, 1.5f * Ships.Cells(world.Stats.Has(ship) ? world.Stats.Get(ship).Speed : 0f)) / Simulation.TickRate;
            if (b.Does == RobotDoes.FliesHome)
            {
                if (Step(ref b, home, speed, 0f)) Dock(ref b, home);
                return;
            }
            ref var thing = ref world.Pickups.Get(b.Target);
            var at = world.Bodies.Get(b.Target).Pos;
            if (!Step(ref b, at, speed, thing.Radius)) return;
            thing.Break = pickup.BreakFor(world, ship, false);
            b.Left = thing.Ticks(pickup);
            b.Does = RobotDoes.Grabs;
            sim.Emit(new Event(Pickups.Reached, ship, b.Target, at));
        }

        static void Dock(ref MiningBot b, Vec2 home) { b.Does = RobotDoes.Docked; b.Pos = b.Before = home; b.Target = 0; }

        /// <summary>One tick toward a point, to within <paramref name="gap"/> of it; true when it is there.</summary>
        static bool Step(ref MiningBot b, Vec2 to, float speed, float gap)
        {
            var way = to - b.Pos;
            var far = way.Length - gap;
            if (far <= speed) { if (far > 0f) b.Pos += way * (far / way.Length); return true; }
            b.Pos += way * (speed / way.Length);
            return false;
        }

        /// <summary>The hold takes at least one piece more (no hold: nothing to fill).</summary>
        static bool Room(World world, int ship) => world.Find<Hold>() is { } holds && holds.Has(ship) && holds.Get(ship).Items.Total < holds.Get(ship).Capacity;

        static bool Good(World world, int id, int skip, Vec2 home, float reach) =>
            id != skip && world.Alive(id) && world.Pickups.Has(id) && world.Bodies.Has(id) && !world.Pickups.Get(id).IsWreck && world.Pickups.Get(id).Taken == 0 && (world.Bodies.Get(id).Pos - home).Length <= reach;

        /// <summary>The rock in reach of the ship that is nearest to the robot, 0 with none.</summary>
        int Nearest(World world, Vec2 home, in MiningBot b)
        {
            int best = 0;
            var least = float.MaxValue;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!Good(world, id, b.Skip, home, tuning.Reach)) continue;
                var far = (world.Bodies.Get(id).Pos - b.Pos).Length;
                if (far < least) { least = far; best = id; }
            }
            return best;
        }
    }
}
