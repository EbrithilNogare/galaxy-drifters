using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Bell.Sim
{
    /// <summary>The Bell of the Umbra (docs/design/04-combat-death.md): a key rings it, and the engines of every enemy in its reach (<see cref="ShipStats.Bell"/>, cells) are dead for a moment: they drift, and still shoot.
    /// Then it rests. Bosses are too big for it. Not saved: a loaded game starts with a rested bell. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is BellView.</summary>
    public static class BellFeature
    {
        /// <summary>The player's order.</summary>
        public const string Ring = "bell.ring";
        /// <summary>It rang (value = how many engines it stopped).</summary>
        public const string Rung = "bell.rung";

        public static Topic[] Topics() => new Topic[] { BellTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new BellSystem(BellTuning.Of(data)) };

        public static bool Has(World world, int ship) => world.Stats.Has(ship) && world.Stats.Get(ship).Bell > 0f;

        /// <summary>Ticks until it can ring again; 0 = now.</summary>
        public static int Rests(World world, int ship) => world.Find<Rung>() is { } rung && rung.Has(ship) ? rung.Get(ship).Rest : 0;

        /// <summary>The engines of that ship are dead now.</summary>
        public static bool Dead(World world, int id) => world.Find<DeadEngine>() is { } dead && dead.Has(id) && dead.Get(id).Left > 0;
    }

    /// <summary>data/bell.json: how long the engines are dead and the bell rests (seconds), how fast a ship without engines comes to rest, and which foes (data/foes.json) it cannot stop: the named bosses, too big for it, and the Deaf One, who hears nothing.</summary>
    public sealed class BellTuning : IEntry
    {
        public string Id { get; }
        public float Seconds { get; }
        public float Rest { get; }
        public float Grip { get; }
        public string[] Deaf { get; }

        public BellTuning(Fields f)
        {
            Id = f.String("id"); Seconds = Range(f, "seconds", .5f, 30f); Rest = Range(f, "rest", 1f, 600f); Grip = Range(f, "grip", .1f, 100f); Deaf = f.Strings("deaf");
            if (Rest <= Seconds) throw f.Bad("rest", $"is {Rest}, must be more than seconds ({Seconds})");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<BellTuning> Topic() => new Topic<BellTuning>("bell", f => new BellTuning(f));

        public static BellTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == "default") return e;
            throw new DataException(new[] { "bell.json: no entry \"default\"" });
        }
    }

    /// <summary>A ship's bell rests for this many ticks.</summary>
    public struct Rung
    {
        public int Rest;
        public static ulong Hash(ulong h, in Rung r) => r.Rest == 0 ? h : SimHash.Mix(h, (ulong)(uint)r.Rest * 3UL);
    }

    /// <summary>An enemy's engines are dead for this many ticks, and the drift they left it with: whatever its mind steers, it only drifts.</summary>
    public struct DeadEngine
    {
        public int Left;
        public Vec2 Drift;
        public static ulong Hash(ulong h, in DeadEngine d) => d.Left == 0 ? h : SimHash.Mix(SimHash.Mix(h, (ulong)(uint)d.Left * 5UL), (SimHash.Bits(d.Drift.X) << 32) | SimHash.Bits(d.Drift.Y));
    }

    /// <summary>After everybody who steers and before Core's Motion, like the webs: it takes the speed of who has no engines.</summary>
    public sealed class BellSystem : ISystem, IHasStores
    {
        readonly BellTuning tuning;
        Store<Rung> rung;
        Store<DeadEngine> dead;

        public BellSystem(BellTuning tuning) { this.tuning = tuning; }

        public void AddStores(World world) { rung = world.AddStore<Rung>(Rung.Hash); dead = world.AddStore<DeadEngine>(DeadEngine.Hash); }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; rung.Count + dead.Count > 0 && id < world.NextId; id++)
            {
                if (rung.Has(id) && --rung.Get(id).Rest <= 0) rung.Remove(id);
                if (!dead.Has(id) || dead.Get(id).Left <= 0) continue;
                ref var d = ref dead.Get(id);
                if (--d.Left <= 0) { dead.Remove(id); continue; }
                d.Drift = d.Drift * (1f / (1f + tuning.Grip * Simulation.Dt));
                if (world.Bodies.Has(id)) world.Bodies.Get(id).Vel = d.Drift;
            }
            foreach (var c in sim.Commands)
                if (c.Type == BellFeature.Ring && world.Alive(c.Entity) && world.Ships.Has(c.Entity) && world.Bodies.Has(c.Entity) && BellFeature.Has(world, c.Entity) && BellFeature.Rests(world, c.Entity) == 0) Ring(sim, c.Entity);
        }

        void Ring(Simulation sim, int ship)
        {
            var world = sim.World;
            var at = world.Bodies.Get(ship).Pos;
            var reach = world.Stats.Get(ship).Bell;
            var n = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || world.Npcs.Get(id).Friendly || !world.Bodies.Has(id) || (world.Bodies.Get(id).Pos - at).Length > reach || Array.IndexOf(tuning.Deaf, world.Npcs.Get(id).FoeId) >= 0) continue;
                dead.Set(id, new DeadEngine { Left = Simulation.Ticks(tuning.Seconds), Drift = world.Bodies.Get(id).Vel });
                n++;
            }
            rung.Set(ship, new Rung { Rest = Simulation.Ticks(tuning.Rest) });
            sim.Emit(new Event(BellFeature.Rung, ship, value: n));
        }
    }
}
