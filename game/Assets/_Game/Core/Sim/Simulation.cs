using System;

namespace GD.Core.Sim
{
    /// <summary>One part of the rules, run once per tick. A feature adds its systems; they read commands and components,
    /// change components and emit events. They keep no state of their own outside the world (or a save would miss it).</summary>
    public interface ISystem
    {
        void Tick(Simulation sim);
    }

    /// <summary>A system with components of its own: the Simulation calls <see cref="AddStores"/> once, when its world is made, and the
    /// system keeps the stores it added (they are the world's: a system makes one Simulation only).</summary>
    public interface IHasStores
    {
        void AddStores(World world);
    }

    /// <summary>The game's rules running at a fixed 30 ticks per second: world, seeded random, commands in, events out.
    /// Same seed and same commands at the same ticks give the same run (<see cref="Hash"/> proves it).
    /// A tick allocates nothing once the buffers have grown.</summary>
    public sealed class Simulation
    {
        public const int TickRate = 30;
        public const float Dt = 1f / TickRate;
        /// <summary>Seconds as ticks, to the nearest one: the only way from seconds to ticks (tools/check/sim.js).</summary>
        public static int Ticks(float seconds) => (int)Math.Round(seconds * (double)TickRate, MidpointRounding.AwayFromZero);

        readonly ISystem[] systems;
        readonly Buffer<Command> queued = new Buffer<Command>(), commands = new Buffer<Command>();

        /// <summary>Ticks done so far.</summary>
        public int Tick { get; private set; }
        public World World { get; }
        public Rng Rng { get; private set; }
        /// <summary>The seed the game was made with: for what a feature fixes once for a whole game from its own random stream (never <see cref="Rng"/>, which every draw moves). Not in the hash: it is what made the run.</summary>
        public ulong Seed { get; }

        /// <summary>The systems in tick order (the save walks them: <see cref="GameSave"/>).</summary>
        public ReadOnlySpan<ISystem> Systems => systems;

        /// <summary>The commands of the tick being run (systems read these).</summary>
        public ReadOnlySpan<Command> Commands => commands.Items;
        /// <summary>The events of the last tick; cleared when the next one starts.</summary>
        public Buffer<Event> Events { get; } = new Buffer<Event>();

        /// <param name="systems">Run in this order every tick; the order is part of the rules.</param>
        public Simulation(ulong seed, params ISystem[] systems)
        {
            World = new World();
            Rng = new Rng(seed);
            Seed = seed;
            this.systems = systems;
            foreach (var system in systems)
                if (system is IHasStores owner) owner.AddStores(World);
        }

        bool stepping;

        /// <summary>Queues a command for the next tick. One sent by a system, while a tick runs, is marked <see cref="Command.Internal"/>.</summary>
        public void Send(in Command command) => queued.Add(stepping ? new Command(command.Type, command.Entity, command.Point, true) : command);

        /// <summary>Takes back the commands of <paramref name="type"/> for <paramref name="entity"/> that systems sent in this tick and that wait for the next one
        /// (a feature that puts a ship somewhere by hand, so a move the rules sent a moment ago does not undo it). The View's commands stay.</summary>
        public void Withdraw(string type, int entity)
        {
            for (int i = queued.Count - 1; i >= 0; i--)
            {
                var c = queued.Items[i];
                if (c.Internal && c.Type == type && c.Entity == entity) queued.RemoveAt(i);
            }
        }

        public void Emit(in Event e) => Events.Add(e);

        /// <summary>Runs one tick: the queued commands become this tick's, events start empty, every system runs once.</summary>
        public void Step()
        {
            commands.Clear();
            foreach (var c in queued.Items) commands.Add(c);
            queued.Clear();
            Events.Clear();
            Tick++;
            stepping = true;
            try { foreach (var system in systems) system.Tick(this); }
            finally { stepping = false; }
        }

        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++) Step();
        }

        /// <summary>A fingerprint of the state (tick, random, entities, every component of every store; float bits, exact). Equal on the same
        /// build and runtime; between runtimes compare values with tolerances instead (docs/architecture.md).</summary>
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL;
            h = SimHash.Mix(h, (ulong)Tick);
            h = SimHash.Mix(h, Rng.State);
            h = SimHash.Mix(h, (ulong)World.NextId);
            for (int id = 1; id < World.NextId; id++)
            {
                if (!World.Alive(id)) continue;
                h = World.Hash(SimHash.Mix(h, (ulong)id), id);
            }
            return h;
        }
    }

    /// <summary>Moves every body by its velocity, one tick's worth. Usually the last system, after the ones that steer.</summary>
    public sealed class Motion : ISystem
    {
        public void Tick(Simulation sim)
        {
            var bodies = sim.World.Bodies;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!bodies.Has(id)) continue;
                ref var b = ref bodies.Get(id);
                b.Prev = b.Pos;
                b.Pos += b.Vel * Simulation.Dt;
            }
        }
    }
}
