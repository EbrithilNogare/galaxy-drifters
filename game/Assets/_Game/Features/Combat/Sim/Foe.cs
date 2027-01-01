using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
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
        /// <summary>It holds its distance even from a ship that runs (the key "stands": true, the wanted ships but the Deaf One; every boss does).</summary>
        public bool Stands { get; }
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
            Stands = Boss || f.Has("stands") && f.Bool("stands");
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
}
