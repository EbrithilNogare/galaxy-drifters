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

    /// <summary>An enemy you may attack, one entry of data/foes.json: its id is its own, apart from the ship class it flies (<see cref="ClassId"/>, the key "class", an id of data/ships.json; absent: the id is the class, so the Wakeful raider "mili" and the Mining crew "midt" are the classes of that name); HP is the class's hull, or the entry's own <see cref="Hull"/>. A ship class that no foe uses cannot be fought at all: the
    /// player's own race (Earth's traffic) is left out on purpose (docs/design/04-combat-death.md → Own race). Whether it starts a fight is its zone's rule (Core's <see cref="Place"/>): where enemies are neutral it fights back once hit,
    /// where they are hostile it attacks what its sensors (<see cref="Sensors"/>) see.
    /// What its wreck gives is its <see cref="LootTable"/> (data/loot.json). <see cref="Guns"/> are the module ids (data/modules.json, laser slot modules) on its laser slots from the first, the guns its model shows (its damage is <see cref="Dps"/>). <see cref="Name"/> and <see cref="Color"/> (#rrggbb) are its label over the focus ring.</summary>
    public sealed class Foe : IEntry, ILinks
    {
        public string Id { get; }
        /// <summary>The ship class it flies (its hull, its size, its look): the key "class", else its id.</summary>
        public string ClassId { get; }
        public string Name { get; }
        public string Color { get; }
        /// <summary>Its HP when it is not its class's hull (the key "hull": a boss; 0 when the entry has none).</summary>
        public float Hull { get; }
        public float Shield { get; }
        /// <summary>Silk round the hull instead of a shield, points (the key "silk"; <see cref="Fighter.Silk"/>).</summary>
        public float Silk { get; }
        /// <summary>What one should know of it, one or two short sentences (the key "tells"): shown when a player clicks it.</summary>
        public string Tells { get; }
        /// <summary>It dashes at a ship that shoots it from outside its reach (the key "surges"; left out: it does). Not for one that holds a place or stays behind the others.</summary>
        public bool Surges { get; } = true;
        /// <summary>The seconds it rests after a dash (the key "surgeRest"; 0: <see cref="CombatTuning.SurgeRest"/>).</summary>
        public float SurgeRest { get; }
        /// <summary>The mines it lays while it hunts (the key "mines"; null: none).</summary>
        public MineGrid Mines { get; }
        /// <summary>The silk it spins for the others of its pack, points a second (the key "weaves"; 0: none), as far as <see cref="WeaveReach"/> (pixels).</summary>
        public float Weaves { get; }
        public float WeaveReach { get; }
        /// <summary>The points of its gel, which takes the hits first and grows back all the time, also in a fight (the Oolm; the key "gel"; <see cref="Fighter.Gel"/>).</summary>
        public float Gel { get; }
        /// <summary>The points that take the hits before the hull does: its shield, silk or gel.</summary>
        public float Cover => Shield + Silk + Gel;
        /// <summary>In a dark system nobody sees it until it fires (the key "hides": true; the Oolm).</summary>
        public bool Hides { get; }
        /// <summary>It hears ships instead of seeing them (the key "hears": true; the Umbra): the dark, a cloak and lights turned off hide nobody from it, but who drifts it hears only from near (CombatSystem.Hearing).</summary>
        public bool Hears { get; }
        /// <summary>A ship that hides is seen after all by a ship nearer than this, pixels (the key "near"; 0: only its shots give it away).</summary>
        public float Near { get; }
        /// <summary>It finds a ship by its engines (the key "wake": true; the Hush): its sensors reach a ship at full speed or with its guns on as far as anybody's, one that lies still a fifth of that (<see cref="Noise"/>), on top of what the dark, a cloak
        /// or a Lightless Drive do; and it loses one that lies still while it hunts it.</summary>
        public bool Wake { get; }
        /// <summary>It cannot be killed (the key "mends", seconds; 0: it can): with an empty hull it falls apart, drops its loot and is whole again after this long (CombatSystem.Mends).</summary>
        public float Mends { get; }
        /// <summary>How far its guns reach, pixels (the key "reach"; 0 when the entry has none: data/combat.json's <see cref="CombatTuning.LaserRange"/>). A sniper has one.</summary>
        public float Reach { get; }
        public float Dps { get; }
        public string[] Guns { get; }
        /// <summary>How far it sees, pixels (the key "sensors"; 0 when the entry has none: data/combat.json's <see cref="CombatTuning.SensorRange"/>).</summary>
        public float Sensors { get; }
        /// <summary>The share of its laser reach it holds from the one it fights (the key "keep"; 0 when the entry has none: data/combat.json's <see cref="CombatTuning.KeepShare"/>). A kiter holds nearly all of it and backs off when you come closer.</summary>
        public float Keep { get; }
        /// <summary>A boss (the key "boss": true): its kill is <see cref="Combat.BossKilled"/>, not <see cref="Combat.EnemyKilled"/>.</summary>
        public bool Boss { get; }
        /// <summary>The Antimatter a player's kill of it pays (the key "antimatter", by its tier; none for a drone, and none for a lair's boss: its lair pays, data/lairs.json).</summary>
        public int Antimatter { get; }
        /// <summary>Its guns are part of its hull (the key "hullGuns": true, the aliens): the View puts no gun model on its laser slots, the beams leave from the slots themselves.</summary>
        public bool HullGuns { get; }
        /// <summary>The kind of pack it flies in (the key "pack"; null: it fights alone), and after how many seconds of hunting its pack calls the next (the key "callSeconds"; 0: never).</summary>
        public string Pack { get; }
        public float CallSeconds { get; }
        /// <summary>The people it belongs to, whose language a pilot may know (the key "race", an id of data/books.json; null: nobody can read it), and what it says before it attacks (the key "warns"; null: only its mark blinks).</summary>
        public string Race { get; }
        public string Warns { get; }
        /// <summary>The kind of pack it is at war with (the key "fights", a "pack" of other foes; null: nobody): it attacks those it sees, while a player is near enough to watch (<see cref="CombatTuning.WarReach"/>).</summary>
        public string Fights { get; }
        /// <summary>The lode its wreck holds (the key "lode"); -1: by what it could take (<see cref="CombatTuning.LodePerPoint"/>).</summary>
        public int Lode { get; } = -1;
        /// <summary>Its heavy shot that one sees coming (the key "lance"); null: none.</summary>
        public Lance Lance { get; }
        /// <summary>Its counted shots (the key "salvo"); null: none. A foe has one kind of heavy shot.</summary>
        public Salvo Salvo { get; }

        public Foe(Fields f)
        {
            if (f.Has("lode")) { Lode = f.Int("lode"); if (Lode < 0 || Lode > 100000) throw f.Bad("lode", $"is {Lode}, must be 0 to 100000"); }
            if (f.Has("lance")) Lance = f.Object("lance", l => new Lance(l));
            if (f.Has("salvo")) Salvo = f.Object("salvo", s => new Salvo(s));
            if (Lance != null && Salvo != null) throw f.Bad("salvo", $"is set beside a lance: a foe has one kind of heavy shot");
            if (f.Has("antimatter")) Antimatter = f.Int("antimatter");
            if (Antimatter < 0 || Antimatter > 100) throw f.Bad("antimatter", $"is {Antimatter}, must be 0 to 100");
            if (f.Has("boss")) Boss = f.Bool("boss");
            if (f.Has("hullGuns")) HullGuns = f.Bool("hullGuns");
            if (f.Has("pack")) Pack = f.String("pack");
            if (Pack != null && Pack.Length == 0) throw f.Bad("pack", $"is empty");
            if (f.Has("callSeconds")) CallSeconds = f.Float("callSeconds");
            if (!(CallSeconds >= 0 && CallSeconds <= 600)) throw f.Bad("callSeconds", $"is {CallSeconds}, must be 0 to 600");
            if (f.Has("fights")) Fights = f.String("fights");
            if (Fights != null && (Fights.Length == 0 || Fights == Pack)) throw f.Bad("fights", $"is \"{Fights}\", must be another pack than its own");
            if (f.Has("race")) Race = f.String("race");
            if (Race != null && Race.Length == 0) throw f.Bad("race", $"is empty");
            if (f.Has("warns")) Warns = f.String("warns");
            if (Warns != null && (Race == null || Warns.Length < 1 || Warns.Length > 44)) throw f.Bad("warns", $"is \"{Warns}\", must be 1 to 44 characters, on a foe with a race");
            if (Weaves > 0 && Pack == null) throw f.Bad("weaves", $"is set, but it has no pack to weave for");
            if (CallSeconds > 0 && Pack == null) throw f.Bad("callSeconds", $"is set, but it has no pack to call");
            Id = f.String("id"); ClassId = f.Has("class") ? f.String("class") : Id; Name = f.String("name"); Color = f.String("color"); Shield = f.Float("shield");
            if (Name.Length == 0 || Name.Length > 32) throw f.Bad("name", $"is \"{Name}\", must be 1 to 32 characters");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb"); Dps = f.Float("dps"); Guns = f.Strings("guns");
            if (Shield < 0 || Shield > 100000) throw f.Bad("shield", $"is {Shield}, must be 0 to 100000");
            if (Dps < 0 || Dps > 100000) throw f.Bad("dps", $"is {Dps}, must be 0 to 100000");
            Tells = f.Has("tells") ? f.String("tells") : null; if (f.Has("surges")) Surges = f.Bool("surges");
            if (f.Has("surgeRest") && !((SurgeRest = f.Float("surgeRest")) >= 0.5f && SurgeRest <= 120)) throw f.Bad("surgeRest", $"is {SurgeRest}, must be 0.5 to 120 seconds");
            if (f.Has("mines")) Mines = f.Object("mines", g => new MineGrid(g));
            if (f.Has("weaves")) { Weaves = f.Float("weaves"); WeaveReach = f.Float("weaveReach"); if (!(Weaves > 0 && Weaves <= 10000)) throw f.Bad("weaves", $"is {Weaves}, must be above 0 and at most 10000"); if (!(WeaveReach > 0 && WeaveReach <= 10000)) throw f.Bad("weaveReach", $"is {WeaveReach}, must be above 0 and at most 10000"); }
            if (f.Has("silk")) Silk = f.Float("silk");
            if (!(Silk >= 0 && Silk <= 100000)) throw f.Bad("silk", $"is {Silk}, must be 0 to 100000");
            if (Silk > 0 && Shield > 0) throw f.Bad("silk", $"is set beside a shield: a ship has one or the other");
            if (Lance != null && Lance.OnSilk && Silk <= 0) throw f.Bad("lance", $"has onSilk, but this foe has no silk");
            if (f.Has("gel")) Gel = f.Float("gel");
            if (!(Gel >= 0 && Gel <= 100000)) throw f.Bad("gel", $"is {Gel}, must be 0 to 100000");
            if (Gel > 0 && Shield + Silk > 0) throw f.Bad("gel", $"is set beside a shield or silk: a ship has one of them");
            if (f.Has("hides")) Hides = f.Bool("hides");
            if (f.Has("hears")) Hears = f.Bool("hears");
            if (f.Has("near")) Near = f.Float("near");
            if (f.Has("near") && !(Near >= 1 && Near <= 2000 && Hides)) throw f.Bad("near", $"is {Near}, must be 1 to 2000, on a foe that hides");
            if (f.Has("wake")) Wake = f.Bool("wake");
            if (Wake && Hears) throw f.Bad("wake", $"is set on a foe that hears: it goes by sound alone");
            if (f.Has("mends")) Mends = f.Float("mends");
            if (f.Has("mends") && !(Mends >= 1 && Mends <= 600)) throw f.Bad("mends", $"is {Mends}, must be 1 to 600 seconds");
            if (Mends > 0 && (Boss || Antimatter > 0)) throw f.Bad("mends", $"is set on a foe whose kill pays: nobody kills it");
            if (f.Has("reach")) Reach = f.Float("reach");
            if (f.Has("reach") && !(Reach >= 1 && Reach <= 2000)) throw f.Bad("reach", $"is {Reach}, must be 1 to 2000");
            if (f.Has("hull")) Hull = f.Float("hull");
            if (f.Has("hull") && !(Hull >= 1 && Hull <= 1000000)) throw f.Bad("hull", $"is {Hull}, must be 1 to 1000000");
            if (f.Has("sensors")) Sensors = f.Float("sensors");
            if (f.Has("sensors") && !(Sensors >= 1 && Sensors <= 100000)) throw f.Bad("sensors", $"is {Sensors}, must be 1 to 100000");
            if (f.Has("keep")) Keep = f.Float("keep");
            if (f.Has("keep") && !(Keep >= 0.05f && Keep <= 1f)) throw f.Bad("keep", $"is {Keep}, must be 0.05 to 1 of the laser reach");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return (Ships.Name, ClassId);
            foreach (var g in Guns) yield return ("modules", g);
        }

        /// <summary>What is wrong with the foes' guns: each must be a laser slot module (data/modules.json slot "outer"), and a foe has at most as many as its class has laser slots. Empty when all is well.</summary>
        public static List<string> GunProblems(DataSet data)
        {
            var found = new List<string>();
            foreach (var foe in data.Get(Topic()))
            {
                var cls = Ships.Find(data, foe.ClassId);
                if (cls != null && foe.Guns.Length > cls.Shape.Outer) found.Add($"foes.json: {foe.Id} has {foe.Guns.Length} guns, its class has {cls.Shape.Outer} laser slots");
                foreach (var g in foe.Guns)
                    if (ModuleKind.Find(data, g) is { } m && m.Kind != SlotKind.Outer) found.Add($"foes.json: {foe.Id} has the gun \"{g}\", which is no laser (its slot is {m.Slot})");
            }
            return found;
        }

        public static Topic<Foe> Topic() => new Topic<Foe>("foes", f => new Foe(f));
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
