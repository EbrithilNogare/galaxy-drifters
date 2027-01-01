using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>The combat feature (task slice-fight; docs/design/07-ui-controls.md → Fighting, 04-combat-death.md): the player focuses a ship and fires lasers at it,
    /// shield then HP, a hit ship gets angry and fights back, a destroyed one leaves a wreck to loot, and the player's own death sends the ship home.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is CombatView. It fights every <see cref="Npc"/>
    /// (whoever made it) and the one <see cref="Ship"/>.</summary>
    public static class Combat
    {
        /// <summary>Click on a ship: focus it (<see cref="Command.Entity"/> = that ship).</summary>
        public const string Focus = "combat.focus";

        /// <summary>That ship's pilot understands this foe's warning: the big skill Plain speech and its people's language. Its alert then lasts <see cref="CombatTuning.WarnTimes"/> as long, and it says what it wants (<see cref="Foe.Warns"/>).</summary>
        public static bool Warns(World world, int ship, Foe foe) => foe.Race != null && Perks.Has(world, ship, BigPerk.PlainSpeech) && Speech.Of(world, ship, foe.Race) == Tongue.Known;
        /// <summary>Debug tool: full HP and full shield for the player's ship (entity).</summary>
        public const string Heal = "debug.heal";
        /// <summary>Double click: start firing at that ship, or stop when already firing at it.</summary>
        public const string Fire = "combat.fire";
        /// <summary>Orders of other features to a ship's guns and shield (entity = the ship; only a system's are taken): the bursts from the next one on do point.x times their damage (1: normal again); for point.y seconds its lasers put point.x of the shield they take into its own; the shield fills by point.x of its maximum within point.y seconds, also under fire.</summary>
        public const string Load = "combat.load", Leech = "combat.leech", Mend = "combat.mend";
        /// <summary>The answers (entity = the ship): a burst with more than its normal damage began, once for all its guns (other = the target, value = how many times); the lasers take shield now; the shield fills now (value = the ticks); nothing to fill: it is whole, fills already, or there is none.</summary>
        public const string Loaded = "laser.loaded", Leeches = "laser.leeches", Mends = "shield.mends", Whole = "shield.whole";
        /// <summary>A beam started (once per burst, not per tick): entity = the shooter, other = the target, value = the damage the whole burst does.</summary>
        public const string Shot = "laser.shot";
        /// <summary>That beam is over (its burst ended, or it lost its target).</summary>
        public const string Rest = "laser.rest";
        /// <summary>A beam that started burns a shield, or the hull: entity = the ship hit, other = the shooter.</summary>
        public const string OnShield = "laser.shield", OnHull = "laser.hull";
        /// <summary>The heavy shot of an enemy (<see cref="Lance"/>; entity = the enemy, other = the ship it aims at): its line appears (point: where the enemy is), stands still (point: the line's way), and burns (other = the ship it hit, 0: it missed; point: the way; value: the damage).</summary>
        public const string LanceAims = "lance.aims", LanceLocks = "lance.locks", LanceBurns = "lance.burns";
        /// <summary>The line of a thread is gone because the silk was torn (<see cref="Lance.OnSilk"/>): entity = the enemy, other = the ship it aimed at, point = the line's way.</summary>
        public const string LanceSnaps = "lance.snaps";
        /// <summary>It starts to fly along its lane (<see cref="Lance.Ram"/>): entity = the enemy, other = the ship it aims at, point = the way. <see cref="LanceBurns"/> follows when it hits, or at the end when it did not.</summary>
        public const string LanceRams = "lance.rams";
        /// <summary>The counted shots of an enemy (<see cref="Salvo"/>; entity = the enemy, point = the middle of the circle): a circle lies down (other = the ship it is for, value = which one, from 0) and bursts (other = the ship it hit, 0: it missed; value = the damage).</summary>
        public const string SalvoMarks = "salvo.marks", SalvoBursts = "salvo.bursts";
        /// <summary>A ship was destroyed: entity = it (gone now), other = its wreck (0 for the player).</summary>
        public const string Destroyed = "ship.destroyed";
        /// <summary>Event: why the player's ship was lost (entity = the ship, other = the foe that hurt it most, counted from 1 in data/foes.json, 0 none; point.X = how many shot at it; value = the <see cref="Harm"/>). Sent just before Core's <see cref="ShipEvents.Lost"/>.</summary>
        public const string Downfall = "combat.downfall";
        /// <summary>Event: an enemy shot from outside its reach flares up its engines; a moment later it dashes (entity = the enemy, other = the ship, point = where it is).</summary>
        public const string Surges = "enemy.surges";
        /// <summary>Events of a <see cref="MineGrid"/> (entity = who laid it, point = the mine): a mine lies there; it bursts (other = the ship it hits or 0, value = the damage).</summary>
        public const string MineLaid = "mine.laid", MineBursts = "mine.bursts";
        /// <summary>A plate threw a share of the shooter's (<see cref="Event.Entity"/>) own beam back into it this tick: a hit like any other (the jump drive stops charging).</summary>
        public const string Thrown = "laser.thrown";
        /// <summary>The player's ship destroyed an enemy (not a boss): entity = the player, other = the enemy's old id, value = how much it could take (hull and shield, silk or gel). data/xp.json pays it.</summary>
        public const string EnemyKilled = "enemy.killed";
        /// <summary>The player's ship destroyed a boss (a foe with "boss": true): same fields as <see cref="EnemyKilled"/>.</summary>
        public const string BossKilled = "boss.killed";
        /// <summary>The same by the boss, for whoever cares which one: type <c>boss.killed:&lt;foe&gt;</c> (data/foes.json).</summary>
        public static string KilledOf(string boss) => BossKilled + ":" + boss;
        /// <summary>The same as <see cref="EnemyKilled"/> by the enemy, for whoever cares which one: type <c>enemy.killed:&lt;foe&gt;</c> (data/foes.json).</summary>
        public static string EnemyKilledOf(string foe) => EnemyKilled + ":" + foe;
        /// <summary>The player destroyed a ship at least two sizes bigger than the one flown (data/ships.json size): entity = the player's ship, other = the victim, value = how many sizes.</summary>
        public const string Bigger = "enemy.bigger";
        static int Rank(string size) => size switch { "Small" => 0, "Mid" => 1, "Big" => 2, _ => 3 };
        /// <summary>How many sizes the second class is bigger than the first.</summary>
        public static int SizesOver(ShipClass own, ShipClass other) => Rank(other.Size) - Rank(own.Size);
        /// <summary>A wreck was looted: entity = the player, other = the wreck, value = the pieces.</summary>
        public const string Looted = "wreck.looted";
        /// <summary>Event: the lode in that wreck was paid: Value = how much.</summary>
        public const string Paid = "wreck.lode";

        /// <summary>What a wreck still holds did not fit into the hold: entity = the player, other = the wreck.</summary>
        public const string NoRoom = "wreck.full";

        /// <summary>A pack of enemies calls the next one (a Krett pack not beaten in time): entity = the ship that calls, other = the nearest ship of the called pack.</summary>
        public const string Called = "pack.called";

        public static Topic[] Topics() => new Topic[] { CombatTuning.Topic(), Foe.Topic(), LootTable.Topic(), BeamLook.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new CombatSystem(data) };
    }

    /// <summary>What can fight: HP and shield now and at most, the guns, who it aims at. The Core ship and every NPC of data/foes.json get one in the first tick they exist.
    /// <see cref="Beaming"/>, <see cref="Shots"/> (bursts so far), <see cref="Hits"/> (ticks hit) and <see cref="HitDir"/>/<see cref="HitShield"/> are for the View: it draws the beam while Beaming and
    /// the impact on the target by whether its shield still had points (state, not events, so a frame that ran several ticks misses nothing it needs).</summary>
    public struct Fighter
    {
        public float Hp, HpMax, Shield, ShieldMax, Regen, Dps;
        /// <summary>The class of the player's ship this fighter is (null for others): when Core's class changes (a ship boarded at a station) the fight gives the new ship its own whole hull. Not hashed: it follows the class.</summary>
        public string Class;
        /// <summary>The beam: true while the guns burn this tick (the target is in range and the burst is on, not its rest); <see cref="Cycle"/> counts the ticks into the burst-and-rest cycle.</summary>
        public bool Beaming;
        public int Cycle;
        /// <summary>Ticks an angry NPC has had its enemy beyond forgetting range, in a row.</summary>
        public int Away;
        /// <summary>The ship aimed at (focused); <see cref="Firing"/> says the guns are on. 0 = none.</summary>
        public int Target;
        /// <summary><see cref="Angry"/>: the enemy attacks (follows its <see cref="Target"/> and fires); docs/design/03-universe-zones.md → Enemy states.</summary>
        public bool Firing, Angry;
        /// <summary>Ticks an enemy has been Alert (its sensors see a ship in a hostile zone, it attacks after data/combat.json alertSeconds); 0: not alert. The View marks an alert enemy.</summary>
        public int Alert;
        /// <summary>How far an enemy sees, cells (its foe's sensors, else data/combat.json sensorRange). Not hashed: it follows the class.</summary>
        public float Sensors;
        /// <summary>How far an enemy holds from the ship it fights, cells (its foe's keep share of the laser reach, else data/combat.json keepShare). Not hashed: it follows the foe.</summary>
        public float Keep;
        /// <summary>How far its guns reach when its foe has a reach of its own, cells (0: like everybody's). Not hashed: it follows the foe.</summary>
        public float Reach;
        /// <summary>Its "shield" is silk (the Wenna): it never recharges in a fight and radiation leaves it alone; after a quiet while (data/combat.json combatSeconds) it is spun again. Not hashed: it follows the foe.</summary>
        public bool Silk;
        /// <summary>It dashes at who shoots it from outside its reach (<see cref="Foe.Surges"/>), and where it is in that: up to the tuning's "after" the ticks it was shot so, then its flare and its dash; below 0 the rest.</summary>
        public bool Surges;
        public int Surge;
        /// <summary>The mines it lays (<see cref="MineGrid"/>, null: none), their places, the ticks since the last one and since their last step.</summary>
        public MineGrid Grid;
        public Mine[] Mines;
        public int MineTick, MineBeat;
        /// <summary>The ship it spins silk for now (<see cref="Foe.Weaves"/>), 0: none.</summary>
        public int Weaving;
        /// <summary>Its "shield" is gel (the Oolm): it grows back all the time, also in a fight, and radiation leaves it alone. <see cref="Hides"/>: in the dark nobody sees it. Not hashed: they follow the foe.</summary>
        public bool Gel, Hides;
        /// <summary>It hears ships instead of seeing them (the Umbra; CombatSystem.Hearing). Not hashed: it follows the foe.</summary>
        public bool Hears;
        /// <summary>A ship that hides is seen by a ship nearer than this, cells (0: by nobody); <see cref="Wake"/>: it finds ships by their engines. Not hashed: they follow the foe.</summary>
        public float Near;
        public bool Wake;
        /// <summary>Ticks a ship that hides is still seen after its last shot or the last hit on it.</summary>
        public int Shown;
        /// <summary>Presses on Fire refused so far because weapons are locked here (a station's safe zone, a zone without weapons): the View shows the line when it grows.</summary>
        public int Refused;
        /// <summary>Ticks until the shield recharges again and since the last hit taken.</summary>
        public int ShieldDown, Quiet;
        public int Shots, Hits;
        /// <summary>Ticks a ship of a pack has hunted (its foe's <see cref="Foe.CallSeconds"/>: then it calls the next pack), -1 once it has called.</summary>
        public int Call;
        /// <summary>How many calls brought it here: 0 the pack that began the hunt, 1 the one it called.</summary>
        public int Chain;
        /// <summary>Unit vector from this ship toward whoever hit it last, and whether its shield still had points then.</summary>
        public Vec2 HitDir;
        /// <summary>The enemies this ship's beam splits to this tick (a Shard Laser), the nearest first, 0: none. Not hashed: they follow from the rest.</summary>
        public int Split, SplitToo;
        public bool HitShield;
        /// <summary>Its heavy shot (null: none; not hashed: it follows the foe), where in its cycle it is, and the line it aims along (a unit vector, standing still once it is locked).</summary>
        public Lance Lance;
        public int LanceTick;
        public Vec2 LanceWay;
        /// <summary>Where the line begins: at the ship while it aims, nailed to that place once it is locked. <see cref="LanceHit"/>: a ram has hit already.</summary>
        public Vec2 LanceFrom;
        public bool LanceHit;
        /// <summary>How far that line reaches, cells. Not hashed: it follows the foe.</summary>
        public float LanceTo;
        /// <summary>The line of its lance is there; it stands still and will burn.</summary>
        public readonly bool LanceAiming => Lance != null && LanceTick >= Lance.Aims;
        public readonly bool LanceLocked => Lance != null && LanceTick >= Lance.Locks;
        /// <summary>How far the locked line is on its way to the burn, 0 to 1.</summary>
        public readonly float LanceCharge => LanceLocked ? System.Math.Min(1f, (LanceTick - Lance.Locks) / (float)(Lance.Burns - Lance.Locks)) : 0f;
        /// <summary>It flies along its lane now.</summary>
        public readonly bool Ramming => Lance != null && Lance.Ram > 0f && LanceTick >= Lance.Burns;

        /// <summary>Its counted shots (null: none; not hashed: it follows the foe), where in their cycle it is, and the places of its circles (<see cref="Circle"/>).</summary>
        public Salvo Salvo;
        public int SalvoTick;
        Vec2 circle0, circle1, circle2;
        public readonly Vec2 Circle(int i) => i == 0 ? circle0 : i == 1 ? circle1 : circle2;
        internal void Lay(int i, Vec2 at) { if (i == 0) circle0 = at; else if (i == 1) circle1 = at; else circle2 = at; }

        internal static ulong Hash(ulong h, in Fighter f)
        {
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(f.Hp) << 32) | SimHash.Bits(f.HpMax)), (SimHash.Bits(f.Shield) << 32) | SimHash.Bits(f.ShieldMax));
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(f.Regen) << 32) | SimHash.Bits(f.Dps)), ((ulong)(uint)f.Target << 2) | (f.Firing ? 1UL : 0UL) | (f.Angry ? 2UL : 0UL));
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)f.ShieldDown << 32) | (uint)f.Cycle), ((ulong)(uint)f.Quiet << 32) | (uint)f.Shots);
            h = SimHash.Mix(h, ((ulong)(uint)f.Away << 1) | (f.Beaming ? 1UL : 0UL));
            h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)f.Hits << 1) | (f.HitShield ? 1UL : 0UL)), SimHash.Bits(f.HitDir));
            if (f.Shown != 0) h = SimHash.Mix(h, 0x5E0000000000UL | (uint)f.Shown);
            if (f.LanceTick != 0) h = SimHash.Mix(SimHash.Mix(h, 0x1A4CE00000000UL | (uint)f.LanceTick), SimHash.Bits(f.LanceWay) ^ SimHash.Bits(f.LanceFrom) * 31UL ^ (f.LanceHit ? 1UL : 0UL));
            if (f.SalvoTick != 0) h = SimHash.Mix(SimHash.Mix(SimHash.Mix(SimHash.Mix(h, 0x5A140000000000UL | (uint)f.SalvoTick), SimHash.Bits(f.circle0)), SimHash.Bits(f.circle1)), SimHash.Bits(f.circle2));
            if (f.Call != 0) h = SimHash.Mix(h, 0xCA1100000000UL | (uint)f.Call);
            if (f.MineTick != 0)
            {
                h = SimHash.Mix(h, 0x313E00000000UL | ((uint)f.MineTick << 12) | (uint)f.MineBeat);
                foreach (var m in f.Mines) if (m.Fuse != Mine.None) h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(m.At.X) << 32) | SimHash.Bits(m.At.Y)), (uint)m.Fuse);
            }
            if (f.Surge != 0) h = SimHash.Mix(h, 0x5E43E00000000UL | (uint)f.Surge);
            if (f.Weaving != 0) h = SimHash.Mix(h, 0x511C00000000UL | (uint)f.Weaving);
            if (f.Chain != 0) h = SimHash.Mix(h, 0xC4A1000000000UL | (uint)f.Chain);
            return f.Alert != 0 || f.Refused != 0 ? SimHash.Mix(h, ((ulong)(uint)f.Alert << 32) | (uint)f.Refused) : h;   // mixed only when set: a game with neither hashes as before
        }

        internal static void State(in Fighter f, Json e)
        {
            e.Add("hp", SimHash.ToJson(f.Hp)).Add("shield", SimHash.ToJson(f.Shield)).Add("target", Json.Of(f.Target)).Add("firing", Json.Of(f.Firing)).Add("angry", Json.Of(f.Angry)).Add("beaming", Json.Of(f.Beaming));
            if (f.Alert != 0) e.Add("alert", Json.Of(true));
            if (f.LanceAiming) e.Add("lance", Json.Of(f.LanceLocked ? "locked" : "aiming"));
            if (f.Refused != 0) e.Add("refused", Json.Of(f.Refused));
        }
    }

    /// <summary>What a destroyed ship left: its class, how big it was (cells across, for the View) and the loot it holds: <see cref="Loot"/> the salvage ids and <see cref="Pieces"/> how many of each (its loot table, rolled when it died).</summary>
    public struct Wreck
    {
        public string Class;
        /// <summary>Which enemy of data/foes.json died, when it is not the one named like its class (null: the foe of its <see cref="Class"/>), as <see cref="Npc.Foe"/>. The kill's event
        /// (<see cref="Combat.Destroyed"/>) names this wreck, so this is how a listener knows whom it killed. Not saved (wrecks are not); in the hash and the state only when set.</summary>
        public string Foe;
        public string[] Loot;
        public int[] Pieces;
        /// <summary>The lode in it, paid to who loots it (<see cref="CombatTuning.LodePerPoint"/>, or the foe's own <see cref="Foe.Lode"/>). In the hash only when there is some.</summary>
        public int Lode;
        public float Size;
        /// <summary>Only what fell off a ship that knits itself together again: there is no hull, only its loot lies here. In the hash only when set.</summary>
        public bool Shed;

        /// <summary>The wreck of a ship of that class with all of its <paramref name="drops"/>, each rolled between its own least and most.</summary>
        public static Wreck Made(string cls, Drop[] drops, Rng rng, float size)
        {
            var w = new Wreck { Class = cls, Loot = new string[drops.Length], Pieces = new int[drops.Length], Size = size };
            for (int i = 0; i < drops.Length; i++) { w.Loot[i] = drops[i].Resource; w.Pieces[i] = drops[i].Min + rng.Next(drops[i].Max - drops[i].Min + 1); }
            return w;
        }

        /// <summary>Half of every kind is lost (one piece: all of it).</summary>
        public readonly void Halve() { for (int i = 0; i < Pieces.Length; i++) Pieces[i] /= 2; }   // its lode: whoever makes the wreck halves it too

        /// <summary>All the pieces, of every kind.</summary>
        public readonly int Total { get { var t = 0; if (Pieces != null) foreach (var p in Pieces) t += p; return t; } }

        internal static ulong Hash(ulong h, in Wreck w)
        {
            h = SimHash.Text(h, w.Class);
            if (w.Loot != null) foreach (var l in w.Loot) h = SimHash.Text(h, l);
            if (w.Pieces != null) foreach (var p in w.Pieces) h = SimHash.Mix(h, (ulong)(uint)p);
            h = SimHash.Mix(h, SimHash.Bits(w.Size));
            if (w.Lode != 0) h = SimHash.Mix(h, 0x10DE00000000UL | (uint)w.Lode);
            if (w.Shed) h = SimHash.Mix(h, 0x54EDUL);
            return w.Foe != null ? SimHash.Text(h, w.Foe) : h;
        }

        internal static void State(in Wreck w, Json e)
        {
            e.Add("wreck", Json.Of(w.Class ?? "")).Add("pieces", Json.Of(w.Total));
            if (w.Foe != null) e.Add("foe", Json.Of(w.Foe));
        }
    }
}
