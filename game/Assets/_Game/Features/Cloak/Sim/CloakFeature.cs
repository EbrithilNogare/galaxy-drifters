using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Cloak.Sim
{
    /// <summary>The cloak (docs/design/08-progress.md → Skills, the big Combat skill): a module that comes with the skill. Switched on it burns xenon from the lab's tank and hides the ship (Core's
    /// <see cref="Cloaked"/>) for as long as the module says (<see cref="ShipStats.Cloak"/>, seconds); its own beam ends it, and so does a second press. Not saved: a loaded game starts seen.</summary>
    public static class CloakFeature
    {
        /// <summary>The player's order: on, or off when it is on.</summary>
        public const string Switch = "cloak.switch";
        /// <summary>It went on (value = ticks), it is over, the order was refused.</summary>
        public const string On = "cloak.on", Off = "cloak.off", Refused = "cloak.refused";
        /// <summary>The ship lay still long enough with its Drift Sac: nobody sees it now (<see cref="DriftSystem"/>). Its end is <see cref="Off"/> too.</summary>
        public const string Adrift = "cloak.adrift";

        public static Topic[] Topics() => new Topic[] { CloakTuning.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new CloakSystem(CloakTuning.Of(data)), new DriftSystem() };

        /// <summary>The ship has a cloak it may use: the module fitted and the skill known.</summary>
        public static bool Has(World world, int ship) => Perks.Has(world, ship, BigPerk.Cloak) && world.Stats.Has(ship) && world.Stats.Get(ship).Cloak > 0f;

        /// <summary>Why the cloak does not go on (the words the player reads), or null when it does.</summary>
        public static string WhyNot(CloakTuning tuning, World world, int ship) =>
            !Has(world, ship) ? "No cloak is fitted." : Xenon.FreeOf(world, ship) < tuning.Xenon ? "The cloak needs " + tuning.Xenon + " xenon from the lab." : null;

        /// <summary>Its whole time in ticks.</summary>
        public static int Ticks(World world, int ship) => world.Stats.Has(ship) ? Simulation.Ticks(world.Stats.Get(ship).Cloak) : 0;
    }

    /// <summary>data/cloak.json: the units of xenon one use burns.</summary>
    public sealed class CloakTuning : IEntry
    {
        public string Id { get; }
        public int Xenon { get; }

        public CloakTuning(Fields f)
        {
            Id = f.String("id"); Xenon = f.Int("xenon");
            if (Xenon < 0 || Xenon > 10000) throw f.Bad("xenon", $"is {Xenon}, must be 0 to 10000");
        }

        public static Topic<CloakTuning> Topic() => new Topic<CloakTuning>("cloak", f => new CloakTuning(f));

        public static CloakTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == "default") return e;
            throw new DataException(new[] { "cloak.json: no entry \"default\"" });
        }
    }

    /// <summary>Runs after Fit (the module's seconds) and before Combat (who sees whom).</summary>
    public sealed class CloakSystem : ISystem
    {
        readonly CloakTuning tuning;

        public CloakSystem(CloakTuning tuning) { this.tuning = tuning; }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !Cloaked.Is(world, id)) continue;   // an enemy that hides is Combat's
                ref var c = ref world.Cloaks.Get(id);
                if (c.Adrift) continue;   // DriftSystem's
                if (!CloakFeature.Has(world, id) || --c.Left <= 0) End(sim, id);
            }
            foreach (var c in sim.Commands)
            {
                if (c.Type != CloakFeature.Switch || !world.Alive(c.Entity) || !world.Ships.Has(c.Entity)) continue;
                if (Cloaked.Is(world, c.Entity) && !world.Cloaks.Get(c.Entity).Adrift) { End(sim, c.Entity); continue; }
                if (CloakFeature.WhyNot(tuning, world, c.Entity) != null || !Xenon.TryTake(world, c.Entity, tuning.Xenon)) { sim.Emit(new Event(CloakFeature.Refused, c.Entity)); continue; }
                var ticks = CloakFeature.Ticks(world, c.Entity);
                world.Cloaks.Set(c.Entity, new Cloaked { Left = ticks, Fresh = true });
                sim.Emit(new Event(CloakFeature.On, c.Entity, value: ticks));
            }
        }

        internal static void End(Simulation sim, int ship)
        {
            sim.World.Cloaks.Set(ship, default);
            sim.Emit(new Event(CloakFeature.Off, ship));
        }
    }
}
