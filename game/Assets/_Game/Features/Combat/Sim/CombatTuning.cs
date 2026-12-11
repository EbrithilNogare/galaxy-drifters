using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>The rules of a fight, data/combat.json (one entry, "default"; the numbers of design/gdd-data.js → shipRules, docs/design/04-combat-death.md).
    /// Distances are Full HD pixels like everything in the data (<see cref="Ships.PixelsPerCell"/> per cell), times in seconds.
    /// The player's own guns and shield are the module ids <see cref="Lasers"/> and <see cref="Shield"/> only when no fitting feature is on; with it, the fitted modules count (<see cref="ShipStats"/>).</summary>
    public sealed class CombatTuning : IEntry, ILinks
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>A laser hits a ship at most this far away.</summary>
        public float LaserRange { get; }
        /// <summary>An angry enemy follows you until you are this far away.</summary>
        public float EnemyForgets { get; }
        /// <summary>Seconds the shield does not recharge after it reached zero.</summary>
        public float ShieldPause { get; }
        /// <summary>HP repairs itself this long after the last hit.</summary>
        public float CombatSeconds { get; }
        /// <summary>Share of full HP repaired per second, outside combat.</summary>
        public float HullRepair { get; }
        /// <summary>Seconds between two shots of a ship's guns (a shot does dps × this).</summary>
        public float ShotEvery { get; }
        public string Shield { get; }
        public string[] Lasers { get; }

        public CombatTuning(Fields f)
        {
            Id = f.String("id"); LaserRange = Min(f, "laserRange", 1, 10000); EnemyForgets = Min(f, "enemyForgets", 1, 100000);
            ShieldPause = Min(f, "shieldPause", 0, 600); CombatSeconds = Min(f, "combatSeconds", 0, 600); HullRepair = Min(f, "hullRepair", 0, 1);
            ShotEvery = Min(f, "shotEvery", 0.05f, 10); Shield = f.String("shield"); Lasers = f.Strings("lasers");
            if (EnemyForgets < LaserRange) throw f.Bad("enemyForgets", $"is {EnemyForgets}, less than laserRange {LaserRange}: an enemy would forget you inside its own range");
        }

        static float Min(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("modules", Shield);
            foreach (var l in Lasers) yield return ("modules", l);
        }

        public static Topic<CombatTuning> Topic() => new Topic<CombatTuning>("combat", f => new CombatTuning(f));

        public static CombatTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"combat.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>How an NPC ship class fights, one entry of data/foes.json (its id is a ship class of data/ships.json): HP is the class's hull.
    /// What its wreck gives is always <see cref="Loot"/> (a resource id), between <see cref="LootMin"/> and <see cref="LootMax"/> pieces.</summary>
    public sealed class Foe : IEntry, ILinks
    {
        public string Id { get; }
        public float Shield { get; }
        public float Dps { get; }
        public string Loot { get; }
        public int LootMin { get; }
        public int LootMax { get; }

        public Foe(Fields f)
        {
            Id = f.String("id"); Shield = f.Float("shield"); Dps = f.Float("dps"); Loot = f.String("loot"); LootMin = f.Int("lootMin"); LootMax = f.Int("lootMax");
            if (Shield < 0 || Shield > 100000) throw f.Bad("shield", $"is {Shield}, must be 0 to 100000");
            if (Dps < 0 || Dps > 100000) throw f.Bad("dps", $"is {Dps}, must be 0 to 100000");
            if (LootMin < 0 || LootMax < LootMin || LootMax > 1000) throw f.Bad("lootMax", $"is {LootMax} (lootMin {LootMin}): need 0 <= lootMin <= lootMax <= 1000");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return (Ships.Name, Id);
            yield return ("resources", Loot);
        }

        public static Topic<Foe> Topic() => new Topic<Foe>("foes", f => new Foe(f));
    }
}
