using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>What a lair does to a ship before the fight of the tick: its mines (<see cref="MineField"/>) blink and go off, its boss shouts at who is loud (LairHazards.Shout) or draws the ships in and bites (LairHazards.Maw), its storm keeps the shield from recharging (Core's <see cref="ShipStats.Regen"/> is 0 inside; the fitting feature writes it
    /// anew each tick, so outside it is normal at once), and when one of the lair starts to hunt, every other of the same lair is told (<see cref="ShipEvents.Alarm"/>). Told once per hunt: each then gives up by itself, like any enemy.</summary>
    public sealed partial class LairHazards : ISystem, IHasStores
    {
        readonly LairPlan[] plans;
        Store<Lair> lairs;
        Store<LairShip> ships;
        int[] players = new int[2];
        int playerCount;

        public LairHazards(DataSet data, string system) { plans = LairsFeature.LairsOf(data, system).ToArray(); }

        public void AddStores(World world)
        {
            if (lairs != null) throw new InvalidOperationException("this LairHazards already belongs to a Simulation: make one per Simulation (LairsFeature.Hazards)");
            lairs = world.AddStore<Lair>(Lair.Hash, Lair.State);
            ships = world.AddStore<LairShip>(LairShip.Hash, LairShip.State);
            world.AddStore<LairClock>(LairClock.Hash);
        }

        public void Tick(Simulation sim)
        {
            if (plans.Length == 0 || lairs.Count == 0) return;
            var world = sim.World;
            playerCount = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !world.Bodies.Has(id)) continue;
                if (playerCount == players.Length) Array.Resize(ref players, playerCount * 2);
                players[playerCount++] = id;
            }
            for (int id = 1; id < world.NextId; id++)
            {
                if (!lairs.Has(id)) continue;
                ref var l = ref lairs.Get(id);
                if (l.Storm > 0f) Storm(world, l);
                if (l.Boss != 0 && plans[l.Plan].Mines != null) Mines(sim, id, ref l, plans[l.Plan].Mines);
                if (plans[l.Plan].Shout != null) Shout(sim, ref l, plans[l.Plan].Shout);
                if (plans[l.Plan].Maw != null) Breathe(sim, ref l, plans[l.Plan].Maw);
                Alarm(sim, ref l);
            }
        }

        void Storm(World world, in Lair l)
        {
            for (int i = 0; i < playerCount; i++)
                if (world.Stats.Has(players[i]) && (world.Bodies.Get(players[i]).Pos - l.At).Length <= l.Storm) world.Stats.Get(players[i]).Regen = 0f;
        }

        void Mines(Simulation sim, int lair, ref Lair l, MineField field)
        {
            var world = sim.World;
            for (int m = 0; m < l.Mines.Length; m++)
            {
                ref var fuse = ref l.Fuse[m];
                if (fuse == Lair.Gone) continue;
                if (fuse == 0)
                {
                    for (int i = 0; i < playerCount && fuse == 0; i++)
                        if ((world.Bodies.Get(players[i]).Pos - l.Mines[m]).Length <= field.Trigger) fuse = field.ArmTicks;
                    continue;
                }
                if (--fuse > 0) continue;
                fuse = Lair.Gone;
                l.Blown++;
                sim.Emit(new Event(LairsFeature.Blast, lair, m, l.Mines[m]));
                for (int i = 0; i < playerCount; i++)
                {
                    var to = l.Mines[m] - world.Bodies.Get(players[i]).Pos;
                    var d = to.Length;
                    if (d <= field.Blast) sim.Emit(new Event(ShipEvents.Struck, players[i], 0, d > 1e-4f ? to * (1f / d) : new Vec2(0f, 1f), field.Damage));
                }
            }
        }

        void Alarm(Simulation sim, ref Lair l)
        {
            var world = sim.World;
            var prey = Prey(world, l.Boss);
            for (int i = 0; i < l.Escort.Length && prey == 0; i++) prey = Prey(world, l.Escort[i]);
            for (int i = 0; i < l.Drones.Length && prey == 0; i++) prey = Prey(world, l.Drones[i]);
            for (int i = 0; i < l.Spires.Length && prey == 0; i++) prey = Prey(world, l.Spires[i]);
            var first = prey != 0 && !l.Alarmed;
            l.Alarmed = prey != 0;
            if (first)
            {
                Tell(sim, l.Boss, prey);
                foreach (var e in l.Escort) Tell(sim, e, prey);
            }
            foreach (var d in l.Drones)
            {
                if (d == 0 || !ships.Has(d) || world.Npcs.Get(d).Apart > 0 || !(first || ships.Get(d).Fresh)) continue;   // one in pieces hears it when it is whole
                ships.Get(d).Fresh = false;
                if (prey != 0) Tell(sim, d, prey);
            }
        }

        /// <summary>Who that ship of the lair hunts, or 0.</summary>
        static int Prey(World world, int id) => id != 0 && world.Npcs.Has(id) ? world.Npcs.Get(id).Follow : 0;

        static void Tell(Simulation sim, int id, int prey)
        {
            if (id != 0 && sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Follow == 0) sim.Emit(new Event(ShipEvents.Alarm, id, prey));
        }
    }
}
