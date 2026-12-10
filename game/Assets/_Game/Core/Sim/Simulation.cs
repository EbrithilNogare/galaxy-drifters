using System;

namespace GD.Core.Sim
{
    /// <summary>One part of the rules, run once per tick. A feature adds its systems; they read commands and components,
    /// change components and emit events. They keep no state of their own outside the world (or a save would miss it).</summary>
    public interface ISystem
    {
        void Tick(Simulation sim);
    }

    /// <summary>The game's rules running at a fixed 30 ticks per second: world, seeded random, commands in, events out.
    /// Same seed and same commands at the same ticks give the same run (<see cref="Hash"/> proves it).
    /// A tick allocates nothing once the buffers have grown.</summary>
    public sealed class Simulation
    {
        public const int TickRate = 30;
        public const float Dt = 1f / TickRate;

        readonly ISystem[] systems;
        readonly Buffer<Command> queued = new Buffer<Command>(), commands = new Buffer<Command>();

        /// <summary>Ticks done so far.</summary>
        public int Tick { get; private set; }
        public World World { get; }
        public Rng Rng { get; private set; }

        /// <summary>The commands of the tick being run (systems read these).</summary>
        public ReadOnlySpan<Command> Commands => commands.Items;
        /// <summary>The events of the last tick; cleared when the next one starts.</summary>
        public Buffer<Event> Events { get; } = new Buffer<Event>();

        /// <param name="systems">Run in this order every tick; the order is part of the rules.</param>
        public Simulation(ulong seed, params ISystem[] systems)
        {
            World = new World();
            Rng = new Rng(seed);
            this.systems = systems;
        }

        /// <summary>Queues a command for the next tick.</summary>
        public void Send(in Command command) => queued.Add(command);

        public void Emit(in Event e) => Events.Add(e);

        /// <summary>Runs one tick: the queued commands become this tick's, events start empty, every system runs once.</summary>
        public void Step()
        {
            commands.Clear();
            foreach (var c in queued.Items) commands.Add(c);
            queued.Clear();
            Events.Clear();
            Tick++;
            foreach (var system in systems) system.Tick(this);
        }

        public void Step(int ticks)
        {
            for (int i = 0; i < ticks; i++) Step();
        }

        /// <summary>A fingerprint of the Core state (tick, random, entities, bodies; float bits, exact). Equal on the same
        /// build and runtime; between runtimes compare values with tolerances instead (docs/architecture.md).</summary>
        public ulong Hash()
        {
            ulong h = 14695981039346656037UL;
            h = Mix(h, (ulong)Tick);
            h = Mix(h, Rng.State);
            h = Mix(h, (ulong)World.NextId);
            for (int id = 1; id < World.NextId; id++)
            {
                if (!World.Alive(id)) continue;
                h = Mix(h, (ulong)id);
                if (!World.Bodies.Has(id)) continue;
                ref var b = ref World.Bodies.Get(id);
                h = Mix(Mix(h, Bits(b.Pos)), Mix(Bits(b.Prev), Bits(b.Vel)));
            }
            return h;
        }

        /// <summary>Puts the saved tick and random state back (<see cref="Save"/>).</summary>
        internal void Restore(int tick, ulong rngState)
        {
            Tick = tick;
            Rng = Rng.FromState(rngState);
        }

        static ulong Bits(Vec2 v) => ((ulong)(uint)BitConverter.SingleToInt32Bits(v.X) << 32) | (uint)BitConverter.SingleToInt32Bits(v.Y);

        static ulong Mix(ulong h, ulong v)
        {
            for (int i = 0; i < 8; i++, v >>= 8) h = (h ^ (v & 0xFF)) * 1099511628211UL;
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
