using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>A named boss's lair, one entry of data/lairs.json (docs/design/03-universe-zones.md → Lairs): the system it lies in, its middle and <see cref="Radius"/> (cells: where its ships fly their rounds), the <see cref="Boss"/>, the
    /// <see cref="Escort"/> beside it, the hazard (<see cref="Mines"/>, <see cref="Storm"/> cells across the middle; both optional), the <see cref="Drones"/> it sends out in a fight, the <see cref="Lode"/> and <see cref="Antimatter"/> its kill pays and how long it stays away.
    /// What its wreck gives is its foe's table in data/loot.json, its strength its foe's entry in data/foes.json. A new lair is one entry here and one of each of those.
    /// With <see cref="Poster"/> the entry is a named bounty instead (docs/design/08-progress.md → Named bounties): a boss and its escort alone, there only while the player has taken it, beaten once.</summary>
    public sealed class LairPlan : IEntry
    {
        public string Id { get; }
        public string System { get; }
        public Vec2 At { get; }
        public float Radius { get; }
        public LairMember Boss { get; }
        /// <summary>The boss shows nothing and does nothing until it is hit (Core's <see cref="Npc.Silent"/>), and again once it is back home.</summary>
        public bool Silent { get; }
        /// <summary>The ships beside the boss, or null.</summary>
        public LairMember Escort { get; }
        public int EscortCount { get; }
        public MineField Mines { get; }
        public DroneBay Drones { get; }
        /// <summary>What stands round the boss and calls its drones for it (they then come from there, not from the boss), or null.</summary>
        public SpireRing Spires { get; }
        /// <summary>The boss comes off in pieces that swim back to it (its drones are the pieces), or null.</summary>
        public TornPieces Pieces { get; }
        /// <summary>The boss listens and shouts (the Listener), or null.</summary>
        public Shout Shout { get; }
        /// <summary>The boss breathes in and bites (the Hive), or null.</summary>
        public Maw Maw { get; }
        /// <summary>The radius of the dark storm round the lair's middle, in which a ship's shield does not recharge (0: no storm).</summary>
        public float Storm { get; }
        /// <summary>What the kill pays at once, every time: Lode and Antimatter.</summary>
        public int Lode { get; }
        public int Antimatter { get; }
        /// <summary>Minutes of real time from the boss's death to its return (0: a bounty, which never comes back).</summary>
        public float BackMinutes { get; }
        /// <summary>A named bounty's words on the Wanted board, or null: an ordinary lair.</summary>
        public BountyPoster Poster { get; }

        public int BackTicks => Simulation.Ticks(BackMinutes * 60f);
        /// <summary>How far from the middle anything of the lair lies (cells).</summary>
        public float Reach => global::System.Math.Max(Radius, global::System.Math.Max(Storm, global::System.Math.Max(Mines == null ? 0f : Mines.To + Mines.Trigger, Spires?.From ?? 0f)));

        public LairPlan(Fields f)
        {
            Id = f.String("id"); System = f.String("system");
            At = new Vec2(Range(f, "x", -Far, Far), Range(f, "y", -Far, Far));
            Radius = Range(f, "radius", 10f, 300f);
            Boss = f.Object("boss", b => new LairMember(b));
            Silent = f.Has("silent") && f.Bool("silent");
            if (f.Has("escort"))
            {
                Escort = f.Object("escort", e => new LairMember(e, true));
                EscortCount = Escort.Count;
            }
            Mines = f.Has("mines") ? f.Object("mines", m => new MineField(m)) : null;
            Drones = f.Has("drones") ? f.Object("drones", d => new DroneBay(d)) : null;
            Spires = f.Has("spires") ? f.Object("spires", s => new SpireRing(s)) : null;
            Pieces = f.Has("pieces") ? f.Object("pieces", p => new TornPieces(p)) : null;
            Shout = f.Has("shout") ? f.Object("shout", p => new Shout(p)) : null;
            Maw = f.Has("maw") ? f.Object("maw", m => new Maw(m)) : null;
            if (Maw != null && (Spires != null || Shout != null)) throw f.Bad("maw", $"goes with no spires and no shout: each of them says when the boss is open or holds its fire");
            if (Pieces != null && (Drones == null || Spires != null)) throw f.Bad("pieces", $"needs drones (the ships that are the pieces) and no spires");
            if (Spires is { Pack: > 0 } && Drones == null) throw f.Bad("spires", $"needs drones: the ships they call");
            if (Spires is { Pack: > 0 } && Spires.Pack > Drones.Alive) throw f.Bad("spires", $"call {Spires.Pack}, but only {Drones.Alive} drones may be out");
            Storm = f.Has("storm") ? Range(f, "storm", 10f, 300f) : 0f;
            Lode = f.Int("lode");
            if (Lode < 0 || Lode > 10000000) throw f.Bad("lode", $"is {Lode}, must be 0 to 10000000");
            if (f.Has("antimatter")) Antimatter = Whole(f, "antimatter", 0, 100);
            Poster = f.Has("bounty") ? f.Object("bounty", p => new BountyPoster(p)) : null;
            if (Poster == null) BackMinutes = Range(f, "backMinutes", 1f, 10080f);
            else if (Silent || Mines != null || Drones != null || Spires != null || Pieces != null || Shout != null || Maw != null || Storm > 0f)
                throw f.Bad("bounty", $"is a ship and its escort alone: no silence, mines, storm, drones or other tricks of a boss");
        }

        const float Far = 100000f;

        internal static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        internal static int Whole(Fields f, string name, int min, int max)
        {
            var v = f.Int(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public static Topic<LairPlan> Topic() => new Topic<LairPlan>("lairs", f => new LairPlan(f));
    }

    /// <summary>What a Wanted board says of a named bounty (the key "bounty" of a lair): its <see cref="Name"/>, the <see cref="Race"/> whose stations offer it, the <see cref="Level"/> from which, and that race's own words.</summary>
    public sealed class BountyPoster
    {
        public string Name { get; }
        public string Race { get; }
        public string Words { get; }
        public int Level { get; }

        internal BountyPoster(Fields f)
        {
            Name = f.String("name"); Race = f.String("race"); Words = f.String("words");
            if (Name.Length == 0 || Name.Length > 20) throw f.Bad("name", $"has {Name.Length} characters, must be 1 to 20");
            if (Race.Length == 0) throw f.Bad("race", $"is empty");
            if (Words.Length == 0 || Words.Length > 120) throw f.Bad("words", $"has {Words.Length} characters, must be 1 to 120");
            Level = LairPlan.Whole(f, "level", 1, 500);
        }
    }

    /// <summary>A ship of a lair: its foe (an id of data/foes.json) and the ship class that foe flies, as a cast entry of data/systems.json says them (a test holds the two together).</summary>
    public sealed class LairMember
    {
        public string Foe { get; }
        public string Class { get; }
        public int Count { get; } = 1;
        /// <summary>How it looks: the model it is drawn as (default its class) and its livery, the colour and accent on it (#rrggbb, both or neither; null: as the model is built). The Sim reads none of them.</summary>
        public string Model { get; }
        public string Color { get; }
        public string Accent { get; }
        /// <summary>How much light it gets so that it stands out from its sky (0: none), and the colour of its edges: as in data/crews.json.</summary>
        public float Light { get; }
        public string Edge { get; }

        internal LairMember(Fields f, bool counted = false)
        {
            Foe = f.String("foe"); Class = f.String("class");
            if (Foe.Length == 0) throw f.Bad("foe", $"is empty");
            if (Class.Length == 0) throw f.Bad("class", $"is empty");
            Model = f.Has("model") ? f.String("model") : Class;
            Color = f.Has("color") ? LairLook.Colour(f, "color") : null;
            Accent = f.Has("accent") ? LairLook.Colour(f, "accent") : null;
            if (Color == null != (Accent == null)) throw f.Bad(Color == null ? "accent" : "color", $"needs the other of color and accent beside it");
            if (f.Has("light")) { Light = LairPlan.Range(f, "light", 0.05f, 4f); Edge = LairLook.Colour(f, "edge"); }
            if (counted) Count = LairPlan.Whole(f, "count", 1, 12);
        }
    }

    /// <summary>The mines of a lair: <see cref="Count"/> of them at seeded places between <see cref="From"/> and <see cref="To"/> cells from the middle, at least <see cref="Apart"/> cells from each other, none in the lane <see cref="GapWidth"/> cells wide that
    /// leads from the middle out at <see cref="GapDegrees"/> (from east toward north): whoever flies in it sets none off. A mine arms when a player's ship comes within <see cref="Trigger"/> cells, blinks for <see cref="ArmSeconds"/> and goes off:
    /// <see cref="Damage"/> to every player's ship within <see cref="Blast"/> cells then. The lair's own ships and the pilots set none off and take nothing: they answer the field's signal, and an escort that clears its own field would leave no field.</summary>
    public sealed class MineField
    {
        public int Count { get; }
        public float From { get; }
        public float To { get; }
        public float Apart { get; }
        public float GapDegrees { get; }
        public float GapWidth { get; }
        public float Trigger { get; }
        public float Blast { get; }
        public float ArmSeconds { get; }
        public float Damage { get; }
        public int ArmTicks => global::System.Math.Max(1, Simulation.Ticks(ArmSeconds));

        internal MineField(Fields f)
        {
            Count = LairPlan.Whole(f, "count", 1, 128); From = LairPlan.Range(f, "from", 1f, 300f); To = LairPlan.Range(f, "to", 1f, 300f); Apart = LairPlan.Range(f, "apart", 1f, 100f);
            GapDegrees = LairPlan.Range(f, "gapDegrees", 0f, 360f); GapWidth = LairPlan.Range(f, "gapWidth", 1f, 200f);
            Trigger = LairPlan.Range(f, "trigger", 0.5f, 50f); Blast = LairPlan.Range(f, "blast", 0.5f, 50f); ArmSeconds = LairPlan.Range(f, "armSeconds", 0.1f, 30f); Damage = LairPlan.Range(f, "damage", 0f, 100000f);
            if (To <= From) throw f.Bad("to", $"is {To}, must be more than from {From}");
            if (From <= Trigger + Clear) throw f.Bad("from", $"is {From}, must be more than the trigger {Trigger} plus {Clear}: a mine must never lie under the boss's start");
            if (Blast > Trigger) throw f.Bad("blast", $"is {Blast}, more than the trigger {Trigger}: a mine would reach a ship it never warned");
        }

        /// <summary>Cells round the middle kept clear of any mine's trigger: the boss's start.</summary>
        public const float Clear = 8f;
    }

    /// <summary>The drones a boss sends out while it fights: one every <see cref="EverySeconds"/>, at most <see cref="Alive"/> at once and <see cref="Stock"/> in all until the boss is back (so nobody farms them); one that comes home goes back into the stock.
    /// With <see cref="Circle"/> they do not stand before their prey but fly round it, half of them each way: every one aims that many degrees ahead of itself on the ring of its keep.</summary>
    public sealed class DroneBay
    {
        public LairMember Ship { get; }
        public int Alive { get; }
        public int Stock { get; }
        public float EverySeconds { get; }
        public float Circle { get; }

        internal DroneBay(Fields f)
        {
            Ship = f.Object("ship", s => new LairMember(s));
            Alive = LairPlan.Whole(f, "alive", 1, 16); Stock = LairPlan.Whole(f, "stock", 1, 200); EverySeconds = LairPlan.Range(f, "everySeconds", 0.2f, 600f);
            if (f.Has("circle")) Circle = LairPlan.Range(f, "circle", 1f, 90f);
        }
    }

    /// <summary>The spires round a boss (Akkra's nest): <see cref="Count"/> of them stand <see cref="From"/> cells from the middle, evenly round it, the first at <see cref="FirstDegrees"/> (from east toward north). While the lair fights, one after
    /// another they call <see cref="Pack"/> of the lair's drones, the next pack only when the last one is dead; each broken one makes the calls rarer. Until the last is broken the boss stays in the middle; then it charges: at
    /// <see cref="Charge"/> of its class's top speed, up to <see cref="ChargeKeep"/> cells from its prey.</summary>
    public sealed class SpireRing
    {
        public LairMember Ship { get; }
        public int Count { get; }
        public float From { get; }
        public float FirstDegrees { get; }
        public int Pack { get; }
        /// <summary>Cells a second at which they go round the middle (0: they stand).</summary>
        public float Turn { get; }
        /// <summary>Above 0 they are spinners (Lissa's): while one lives, their silk takes every hit for the boss; with the last dead it is open for this long, then it spins new ones.</summary>
        public float OpenSeconds { get; }
        public int OpenTicks => Simulation.Ticks(OpenSeconds);
        public float Charge { get; }
        public float ChargeKeep { get; }

        internal SpireRing(Fields f)
        {
            Ship = f.Object("ship", s => new LairMember(s));
            Count = LairPlan.Whole(f, "count", 1, 8); From = LairPlan.Range(f, "from", 5f, 200f); FirstDegrees = LairPlan.Range(f, "firstDegrees", 0f, 360f); Pack = f.Has("pack") ? LairPlan.Whole(f, "pack", 1, 8) : 0;
            Turn = f.Has("turn") ? LairPlan.Range(f, "turn", 0f, 20f) : 0f; OpenSeconds = f.Has("openSeconds") ? LairPlan.Range(f, "openSeconds", 5f, 600f) : 0f;
            if (Pack == 0 && OpenSeconds == 0f) throw f.Bad("pack", $"is missing, and so is openSeconds: the ring would do nothing");
            Charge = LairPlan.Range(f, "charge", 0.05f, 2f); ChargeKeep = LairPlan.Range(f, "chargeKeep", 1f, 100f);
        }
    }

    /// <summary>How the ships of every lair fly and come back, data/lairtuning.json (one entry, "default"). Speeds are shares of the class's top speed (<see cref="ShipSpeeds"/>), distances cells, rates per second.</summary>
    public sealed class LairTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The speed of the boss's rounds; of a ship that hunts, or flies home from a hunt; of a drone.</summary>
        public float Pace { get; }
        public float Chase { get; }
        public float DronePace { get; }
        /// <summary>The share of that speed a hunter backs off at when you come closer than it keeps, and the share of its keep it never comes closer than.</summary>
        public float BackOff { get; }
        public float Gap { get; }
        public float Steer { get; }
        public float Approach { get; }
        public float Turn { get; }
        public float TurnFrom { get; }
        public float Arrive { get; }
        public float WaitSeconds { get; }
        /// <summary>How far from the boss its escort flies.</summary>
        public float EscortGap { get; }
        /// <summary>Two ships of a lair closer than <see cref="PushGap"/> × their mean length are moved apart by <see cref="Push"/> × the overlap a second.</summary>
        public float PushGap { get; }
        public float Push { get; }
        /// <summary>Nobody of a lair appears while a player's ship is within this many cells of the lair's reach.</summary>
        public float Away { get; }
        /// <summary>A lost escort is back this long after its loss while the boss lives, counted only while the lair is calm.</summary>
        public float EscortBackSeconds { get; }
        /// <summary>The events that say the player destroyed a boss (entity = the player's ship, other = the boss), from whoever fights; the lode of the lair is paid on them.</summary>
        public string[] KillEvents { get; }
        /// <summary>A game that begins beside a lair: nobody of it looks for a ship this long.</summary>
        public int CalmTicks { get; }
        /// <summary>How the mines, the storm and the boss's moments look; the Sim reads none of it.</summary>
        public LairLook Look { get; }

        public LairTuning(Fields f)
        {
            Id = f.String("id");
            Pace = LairPlan.Range(f, "pace", 0.05f, 1f); Chase = LairPlan.Range(f, "chase", 0.05f, 2f); DronePace = LairPlan.Range(f, "dronePace", 0.05f, 2f);
            BackOff = LairPlan.Range(f, "backOff", 0f, 1f); Gap = LairPlan.Range(f, "gap", 0f, 1f);
            Steer = LairPlan.Range(f, "steer", 0.05f, 29f); Approach = LairPlan.Range(f, "approach", 0.05f, 29f); Turn = LairPlan.Range(f, "turn", 0.05f, 29f); TurnFrom = LairPlan.Range(f, "turnFrom", 0f, 5f);
            Arrive = LairPlan.Range(f, "arrive", 0.05f, 20f); WaitSeconds = LairPlan.Range(f, "waitSeconds", 0f, 120f); EscortGap = LairPlan.Range(f, "escortGap", 1f, 100f);
            PushGap = LairPlan.Range(f, "pushGap", 0f, 5f); Push = LairPlan.Range(f, "push", 0f, 29f);
            Away = LairPlan.Range(f, "away", 10f, 1000f); EscortBackSeconds = LairPlan.Range(f, "escortBackSeconds", 1f, 36000f);
            KillEvents = f.Strings("killEvents");
            CalmTicks = Simulation.Ticks(LairPlan.Range(f, "calmSeconds", 0.1f, 60f));
            Look = f.Object("look", l => new LairLook(l));
        }

        public static Topic<LairTuning> Topic() => new Topic<LairTuning>("lairtuning", f => new LairTuning(f));

        public static LairTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"lairtuning.json: no entry \"{Default}\"" });
        }
    }
}
