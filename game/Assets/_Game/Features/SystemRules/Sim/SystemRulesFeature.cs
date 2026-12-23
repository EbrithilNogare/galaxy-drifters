using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.SystemRules.Sim
{
    /// <summary>The rules of whole systems (docs/design/03-universe-zones.md → Zone rules): radiation, dark, heat. The feature only says what a ship is in (Core's <see cref="Conditions"/>); flight and combat
    /// obey it. Which system carries which rule is the composition root's to tell (App/Sim/Travel.Rule, from the star map); the numbers are data/systemrules.json. A system without a rule gets no system at all.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>.</summary>
    public static class SystemRulesFeature
    {
        public static Topic[] Topics() => new Topic[] { SystemRule.Topic() };

        /// <summary>The systems of the system whose rule is <paramref name="rule"/> (an id of data/systemrules.json, "" for none).</summary>
        public static ISystem[] Systems(DataSet data, string rule)
        {
            if (string.IsNullOrEmpty(rule)) return Array.Empty<ISystem>();
            foreach (var r in data.Get(SystemRule.Topic()))
                if (r.Id == rule) return new ISystem[] { new RuleSystem(r) };
            throw new DataException(new[] { $"systemrules.json: no entry \"{rule}\", the rule of a system in starmap.json" });
        }
    }

    /// <summary>Puts the system's rule on every ship: the player's, enemies, crews and pilots. A dark system is about how the player is seen and sees, so there the others get nothing. It runs before Combat and Flight, so they obey it from the first tick.</summary>
    public sealed class RuleSystem : ISystem
    {
        readonly Conditions here, others;
        readonly bool all;

        public RuleSystem(SystemRule r)
        {
            here = new Conditions { Speed = r.Speed, ShieldDrain = r.ShieldDrain, Sensors = r.Sensors, Forgets = r.Forgets, View = r.View, Clear = r.Clear };
            others = new Conditions { Speed = r.Speed, ShieldDrain = r.ShieldDrain, Sensors = 1f, Forgets = 1f };
            all = r.Speed != 1f || r.ShieldDrain > 0f;
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Conditions.Has(id)) continue;
                if (world.Ships.Has(id)) world.Conditions.Set(id, here);
                else if (all && world.Npcs.Has(id)) world.Conditions.Set(id, others);
            }
        }
    }
}
