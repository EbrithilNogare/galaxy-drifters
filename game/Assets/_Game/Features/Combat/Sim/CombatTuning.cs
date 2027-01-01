using System;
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
        /// <summary>A laser of level (mark) 1 hits a ship at most this far away.</summary>
        public float LaserRange { get; }
        /// <summary>The reach of a laser by its level (decisions 2026-12-22): <see cref="LaserRange"/> times <see cref="RangeAtFirst"/> at level 1, rising in a straight line to times <see cref="RangeAtTop"/> at the top level of data/marks.json.</summary>
        public float RangeAtFirst { get; }
        public float RangeAtTop { get; }
        /// <summary>An angry enemy follows you until you are this far away.</summary>
        public float EnemyForgets { get; }
        /// <summary>Seconds the shield does not recharge after it reached zero.</summary>
        public float ShieldPause { get; }
        /// <summary>HP repairs itself this long after the last hit.</summary>
        public float CombatSeconds { get; }
        /// <summary>Share of full HP repaired per second, outside combat.</summary>
        public float HullRepair { get; }
        /// <summary>A laser is a beam: it burns for <see cref="BeamOn"/> seconds, rests <see cref="BeamOff"/> seconds and burns again while the ship fires. Damage per second while it burns is dps × (on + off) / on,
        /// so over a whole cycle a ship still deals its dps (the numbers of data/modules.json and tools/balance.js hold).</summary>
        public float BeamOn { get; }
        public float BeamOff { get; }
        /// <summary>An angry enemy that has had you beyond <see cref="EnemyForgets"/> this many seconds in a row calms down (it also calms when it dies or you do).</summary>
        public float ForgetSeconds { get; }
        /// <summary>An enemy sees a ship this close (its sensors; a foe of data/foes.json may have its own <see cref="Foe.Sensors"/>): in a hostile zone it is Alert for <see cref="AlertSeconds"/>, then attacks
        /// (docs/design/03-universe-zones.md → Enemy states). At most <see cref="EnemyForgets"/>, or it would forget a ship it still sees.</summary>
        public float SensorRange { get; }
        public float AlertSeconds { get; }
        /// <summary>How many times as long an alien's alert lasts for a pilot who speaks plainly (the big skill Plain speech) and knows its language.</summary>
        public float WarnTimes { get; }
        /// <summary>The safe zone round every station (Core's <see cref="Dock"/>): this far beyond the station's own circle, no one fires and no enemy attacks.</summary>
        public float SafeMargin { get; }
        /// <summary>An enemy that is hit and turns on its shooter keeps this share of the laser reach (level 1) away from it.</summary>
        public float KeepShare { get; }
        /// <summary>The ships of one pack (<see cref="Foe.Pack"/>) within this many pixels of each other hunt together; a pack that was called may fly <see cref="PackPatience"/> seconds before it forgets whom it was called for.</summary>
        public float PackReach { get; }
        /// <summary>How many packs are called one after the other in one hunt.</summary>
        public int CallMost { get; }
        /// <summary>Two sides at war (docs/design/04-combat-death.md → Two sides) fight only while a player's ship is within <see cref="WarReach"/> (pixels); they hurt each other with <see cref="WarDamage"/> of their damage, so a battle lasts.</summary>
        public float WarReach { get; }
        public float WarDamage { get; }
        /// <summary>The lode a wreck holds: <see cref="LodeBase"/>, and for each point of hull and cover the ship had.</summary>
        public float LodePerPoint { get; }
        public float LodeBase { get; }
        /// <summary>The dash of an enemy that is shot from outside its reach: after so many seconds of that, its flare, the longest dash and its speed (cells a second), and its rest.</summary>
        public float SurgeAfter { get; }
        public float SurgeFlare { get; }
        public float SurgeDash { get; }
        public float SurgeSpeed { get; }
        public float SurgeRest { get; }
        /// <summary>A <see cref="Fighter.Surge"/> at which the flare begins, and the last one before the dash.</summary>
        public int SurgeFrom => Simulation.Ticks(SurgeAfter);
        public int SurgeGo => SurgeFrom + Simulation.Ticks(SurgeFlare);
        /// <summary>How far from the enemy it hits (px) the beam of a Shard Laser jumps to two more.</summary>
        public float ShardReach { get; }
        public float PackPatience { get; }
        /// <summary>The wreck of a ship is as wide as the longest side of its class in cells times <see cref="WreckPerCell"/>; one with no class (nothing known of it) is <see cref="WreckSize"/> cells wide.</summary>
        public float WreckPerCell { get; }
        public float WreckSize { get; }
        /// <summary>The View's show when the player's ship is lost: the camera stays at the place this many seconds while the ship bursts (0: no show). The Sim never reads it.</summary>
        public float ExplosionSeconds { get; }
        public string Shield { get; }
        public string[] Lasers { get; }

        public CombatTuning(Fields f)
        {
            Id = f.String("id"); LaserRange = Min(f, "laserRange", 1, 10000); EnemyForgets = Min(f, "enemyForgets", 1, 100000);
            ShieldPause = Min(f, "shieldPause", 0, 600); CombatSeconds = Min(f, "combatSeconds", 0, 600); HullRepair = Min(f, "hullRepair", 0, 1);
            BeamOn = Min(f, "beamOn", 0.1f, 30); BeamOff = Min(f, "beamOff", 0, 30); ForgetSeconds = Min(f, "forgetSeconds", 0, 600); Shield = f.String("shield"); Lasers = f.Strings("lasers");
            SensorRange = Min(f, "sensorRange", 1, 100000); AlertSeconds = Min(f, "alertSeconds", 0, 30); WarnTimes = Min(f, "warnTimes", 1, 10); SafeMargin = Min(f, "safeMargin", 0, 10000);
            KeepShare = Min(f, "keepShare", 0.05f, 1); WreckPerCell = Min(f, "wreckPerCell", 0.5f, 10); WreckSize = Min(f, "wreckSize", 0.5f, 100); ExplosionSeconds = Min(f, "explosionSeconds", 0, 10);
            WarReach = Min(f, "warReach", 1, 100000); WarDamage = Min(f, "warDamage", 0.01f, 1);
            SurgeAfter = Min(f, "surgeAfter", 0.5f, 60); SurgeFlare = Min(f, "surgeFlare", 0.3f, 5); SurgeDash = Min(f, "surgeDash", 0.3f, 10); SurgeSpeed = Min(f, "surgeSpeed", 1, 100); SurgeRest = Min(f, "surgeRest", 0.5f, 120);
            LodePerPoint = Min(f, "lodePerPoint", 0, 100); LodeBase = Min(f, "lodeBase", 0, 100000);
            ShardReach = Min(f, "shardReach", 1, 100000); PackReach = Min(f, "packReach", 1, 100000); CallMost = (int)Min(f, "callMost", 1, 64); PackPatience = Min(f, "packPatience", 0, 600);
            var scale = f.Floats("rangeScale");
            if (scale.Length != 2 || !(scale[0] > 0) || !(scale[1] >= scale[0]) || scale[1] > 10) throw f.Bad("rangeScale", $"must be two numbers, the reach at level 1 and at the top level (times laserRange), above 0, the second at least the first, at most 10");
            RangeAtFirst = scale[0]; RangeAtTop = scale[1];
            if (EnemyForgets < LaserRange * RangeAtTop) throw f.Bad("enemyForgets", $"is {EnemyForgets}, less than the longest reach {LaserRange * RangeAtTop}: an enemy would forget you inside its own range");
            if (SensorRange > EnemyForgets) throw f.Bad("sensorRange", $"is {SensorRange}, more than enemyForgets {EnemyForgets}: an enemy would forget a ship it still sees");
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

        /// <summary>How far a laser of that level reaches, in pixels: <see cref="LaserRange"/> × the scale at that level (levels below 1 count as 1, above <paramref name="top"/> as the top).</summary>
        public float Reach(float level, int top)
        {
            var share = top > 1 ? Math.Max(0f, Math.Min(1f, (level - 1f) / (top - 1f))) : 0f;
            return LaserRange * (RangeAtFirst + (RangeAtTop - RangeAtFirst) * share);
        }

        public static CombatTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"combat.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>One piece of a ship's loot: <see cref="Resource"/> (a salvage id of data/resources.json), between <see cref="Min"/> and <see cref="Max"/> pieces.</summary>
    public readonly struct Drop
    {
        public readonly string Resource;
        public readonly int Min, Max;

        public Drop(string resource, int min, int max) { Resource = resource; Min = min; Max = max; }
    }

    /// <summary>What the wreck of a ship class gives, one entry of data/loot.json (docs/design/02-resources.md → Salvage): its <see cref="Drops"/>, all of them every time. Its id is the class of the ship,
    /// also those the game does not have yet (the Hush). Every <see cref="Foe"/> needs an entry (a wreck with nothing in it would be a bug); that a drop is salvage or an ore (which goes into the hold) is checked when Combat starts.</summary>
    public sealed class LootTable : IEntry
    {
        public string Id { get; }
        public Drop[] Drops { get; }

        public LootTable(Fields f)
        {
            Id = f.String("id");
            Drops = f.Records("drops", d => new Drop(d.String("resource"), d.Int("min"), d.Int("max")));
            if (Drops.Length == 0) throw f.Bad("drops", $"is empty");
            foreach (var d in Drops)
                if (d.Min < 0 || d.Max < d.Min || d.Max > 1000) throw f.Bad("drops", $"{d.Resource}: need 0 <= min <= max <= 1000, is {d.Min} to {d.Max}");
        }

        public static Topic<LootTable> Topic() => new Topic<LootTable>("loot", f => new LootTable(f));
    }
}
