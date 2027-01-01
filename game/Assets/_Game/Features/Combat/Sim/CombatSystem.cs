using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>Runs every fight, once per tick, before Sol and Flight (so a lost ship is put home in the same tick). A laser is a beam: while a ship fires at one in range it burns
    /// <see cref="CombatTuning.BeamOn"/> seconds, rests <see cref="CombatTuning.BeamOff"/> and burns again; every tick of a burst is damage (the View draws the beam and the impact), which goes
    /// to the shield first and the rest to HP; see <see cref="Hit"/>. Only classes of data/foes.json fight at all. The ship you hit gets angry and follows you (<see cref="Npc.Follow"/>, which
    /// the feature that flies it obeys), shoots back, and calms when you have been beyond <see cref="CombatTuning.EnemyForgets"/> for <see cref="CombatTuning.ForgetSeconds"/>; in a hostile zone an enemy also attacks what it sees,
    /// and no one fires in a station's safe zone (CombatSystem.Minds).</summary>
    public sealed partial class CombatSystem : ISystem, IHasStores, ISaves
    {
        readonly CombatTuning t;
        readonly Dictionary<string, Foe> foes = new Dictionary<string, Foe>();
        readonly Dictionary<string, ShipClass> classes = new Dictionary<string, ShipClass>();
        readonly Dictionary<string, LootTable> loots = new Dictionary<string, LootTable>();
        readonly string[] salvageIds;
        readonly string[] oreIds;   // what goes into the hold instead (Core's Hold): only what cannot be killed drops ore
        readonly int[] salvagePlaces;   // where each salvage resource sits in the save's cargo list
        readonly float range, forgets, shieldRegen, shieldOut, playerDps, sight, safeMargin, packReach, warReach;   // sight: the sensors' range of an enemy with none of its own, cells
        readonly int topMark;   // the top level of data/marks.json: a laser of it reaches farthest
        readonly int pauseTicks, quietTicks, onTicks, cycleTicks, forgetTicks, alertTicks, warnTicks, patienceTicks;
        readonly float beamBoost;   // dps x this while the beam burns: the average over a whole cycle is the dps
        readonly string freeShip = new SaveData().Flying;
        Store<Fighter> fighters;
        Store<Wreck> wrecks;
        Store<Salvage> salvage;
        int[] dead = new int[8];
        int deadCount;
        readonly Dictionary<int, int> hurtByPlayer = new Dictionary<int, int>();   // target -> the player's ship that hurt it this tick: a ship that falls in this tick is that one's kill, whoever else hurt it

        public CombatSystem(DataSet data)
        {
            t = CombatTuning.Of(data);
            foreach (var f in data.Get(Foe.Topic())) { foes[f.Id] = f; foeNumbers[f.Id] = foes.Count; }
            foreach (var s in data.Get(Ships.Topic())) classes[s.Id] = s;
            var ids = new List<string>();
            var ores = new List<string>();
            foreach (var r in data.Get(Resource.Topic())) if (r.Src == Resource.Salvage || r.Src == Resource.Drop) ids.Add(r.Id); else if (r.Src == Resource.Asteroid) ores.Add(r.Id);   // alien drops lie with the salvage
            salvageIds = ids.ToArray(); oreIds = ores.ToArray();
            salvagePlaces = GameSave.CargoPlaces(data, salvageIds);
            foreach (var l in data.Get(LootTable.Topic()))
            {
                loots[l.Id] = l;
                foreach (var d in l.Drops) if (Array.IndexOf(salvageIds, d.Resource) < 0 && !IsOre(d.Resource)) throw new DataException(new[] { $"loot.json: {l.Id} drops \"{d.Resource}\", which is neither salvage nor an ore in resources.json" });
            }
            foreach (var f in foes.Values)
                if (f.Sensors > t.EnemyForgets) throw new DataException(new[] { $"foes.json: {f.Id} sensors {f.Sensors} is more than combat.json enemyForgets {t.EnemyForgets}: it would forget a ship it still sees" });
            foreach (var f in foes.Values)
                if (!loots.TryGetValue(f.Id, out var table)) throw new DataException(new[] { $"loot.json: no loot table for {f.Id}, a ship of foes.json (every enemy ship has one)" });
                else if (f.Mends <= 0f && Array.Exists(table.Drops, d => IsOre(d.Resource))) throw new DataException(new[] { $"loot.json: {f.Id} drops ore: only a foe that mends does, a wreck holds salvage" });
            var guns = Foe.GunProblems(data);
            if (guns.Count > 0) throw new DataException(guns.ToArray());
            var shield = ModuleKind.Find(data, t.Shield);
            shieldOut = shield.Of("shield"); shieldRegen = shield.Of("regen");
            foreach (var l in t.Lasers) playerDps += ModuleKind.Find(data, l).Of("dps");
            foreach (var m in data.Get(Mark.Topic())) topMark = Math.Max(topMark, m.Number);
            range = t.Reach(1f, topMark) / Ships.PixelsPerCell; forgets = t.EnemyForgets / Ships.PixelsPerCell; sight = t.SensorRange / Ships.PixelsPerCell; safeMargin = t.SafeMargin / Ships.PixelsPerCell; packReach = t.PackReach / Ships.PixelsPerCell; warReach = t.WarReach / Ships.PixelsPerCell;
            pauseTicks = Simulation.Ticks(t.ShieldPause); quietTicks = Simulation.Ticks(t.CombatSeconds); forgetTicks = Simulation.Ticks(t.ForgetSeconds); alertTicks = Simulation.Ticks(t.AlertSeconds); warnTicks = Simulation.Ticks(t.AlertSeconds * t.WarnTimes); patienceTicks = Simulation.Ticks(t.PackPatience);
            onTicks = Math.Max(1, Simulation.Ticks(t.BeamOn)); cycleTicks = onTicks + Simulation.Ticks(t.BeamOff); beamBoost = (float)cycleTicks / onTicks;
        }

        public void AddStores(World world)
        {
            if (fighters != null) throw new InvalidOperationException("this CombatSystem already belongs to a Simulation: make one per Simulation (Combat.Systems)");
            fighters = world.AddStore<Fighter>(Fighter.Hash, Fighter.State);
            wrecks = world.AddStore<Wreck>(Wreck.Hash, Wreck.State);
            gunfire = world.AddStore<Gunfire>(Gunfire.Hash); loads = world.AddStore<GunLoad>(GunLoad.Hash);
            salvage = world.AddStore<Salvage>(Salvage.Hash, Salvage.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            deadCount = 0;
            hurtByPlayer.Clear();
            for (int id = 1; id < world.NextId; id++) Ensure(world, id);
            Survey(world);
            dark = Dark(world);
            foreach (var c in sim.Commands) { Command(world, c); Order(sim, c); }
            foreach (var e in sim.Events.Items)   // a hit that is no beam (Core's ShipEvents.Struck, the rim's asteroids): the same path, shield first, then hull
                if (e.Type == ShipEvents.Struck && world.Ships.Has(e.Entity) && fighters.Has(e.Entity) && fighters.Get(e.Entity).Hp > 0) Hit(sim, Harm.Rock, e.Entity, 0, e.Value, e.Point);
                else if (e.Type == ShipEvents.Alarm && world.Npcs.Has(e.Entity) && fighters.Has(e.Entity) && world.Ships.Has(e.Other)) Attack(world, e.Entity, e.Other, ref fighters.Get(e.Entity));   // one of its group hunts: so does it
            for (int id = 1; id < world.NextId; id++)
                if (fighters.Has(id) && world.Bodies.Has(id)) { var beam = fighters.Get(id).Beaming; Step(sim, id, ref fighters.Get(id)); Tell(sim, id, beam, fighters.Get(id)); }
            for (int i = 0; i < deadCount; i++) Die(sim, dead[i]);
            Weave(world);
            Mines(sim);
            foreach (var e in sim.Events.Items)
                if (e.Type == Pickups.Reached && wrecks.Has(e.Other) && salvage.Has(e.Entity)) Loot(sim, e);
        }

        // ---- who fights

        void Ensure(World world, int id)
        {
            if (fighters.Has(id) || !world.Bodies.Has(id)) return;
            if (world.Ships.Has(id))
            {
                fighters.Set(id, PlayerFighter(world, id, world.Ships.Get(id).Class));
                salvage.Set(id, new Salvage { Items = new Stock(salvageIds) });
            }
            else if (world.Npcs.Has(id) && !world.Npcs.Get(id).Friendly && foes.TryGetValue(world.Npcs.Get(id).FoeId, out var foe))   // a friendly pilot is never a fighter: no focus, no beam reaches it
            {
                var hp = foe.Hull > 0 ? foe.Hull : classes[foe.ClassId].Hull;
                fighters.Set(id, new Fighter { Hp = hp, HpMax = hp, Shield = foe.Cover, ShieldMax = foe.Cover, Silk = foe.Silk > 0, Gel = foe.Gel > 0, Surges = foe.Surges, Grid = foe.Mines, Mines = foe.Mines != null ? new Mine[foe.Mines.Count] : null, Hides = foe.Hides, Near = foe.Near / Ships.PixelsPerCell, Wake = foe.Wake, Hears = foe.Hears, Regen = shieldRegen, Reach = foe.Reach / Ships.PixelsPerCell, Dps = foe.Dps, Sensors = foe.Sensors > 0 ? foe.Sensors / Ships.PixelsPerCell : sight, Keep = (foe.Reach > 0 ? foe.Reach / Ships.PixelsPerCell : range) * (foe.Keep > 0 ? foe.Keep : t.KeepShare), Lance = foe.Lance, Salvo = foe.Salvo });
            }
        }

        float HullOf(World world, int id, string shipClass) => Perks.Whole(world, id, Perk.Hull, (int)classes[shipClass].Hull);

        /// <summary>The player's ship fights with what is fitted in it (its <see cref="ShipStats"/>); with no fitting feature, with the start gear of data/combat.json.</summary>
        Fighter PlayerFighter(World world, int id, string shipClass)
        {
            var hp = HullOf(world, id, shipClass);
            if (world.Stats.Has(id))
            {
                var s = world.Stats.Get(id);
                return new Fighter { Hp = hp, HpMax = hp, Shield = s.Shield, ShieldMax = s.Shield, Regen = s.Regen, Dps = s.Dps, Class = shipClass };
            }
            return new Fighter { Hp = hp, HpMax = hp, Shield = shieldOut, ShieldMax = shieldOut, Regen = shieldRegen, Dps = playerDps, Class = shipClass };
        }

        // ---- the save: the shield and the HP of the ship flown, the salvage

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (fighters.Has(player))
            {
                var f = fighters.Get(player);
                into.Shield = Math.Max(0, (int)Math.Floor(f.Shield));
                var flown = into.Ships.Find(s => s.Id == into.Flying);   // Core adds it to the list before any system writes
                if (flown != null) flown.Hp = Math.Max(0, (int)Math.Ceiling(f.Hp));   // a ship that still flies keeps at least 1
            }
            if (salvage.Has(player)) GameSave.PutCargo(salvage.Get(player).Items, salvagePlaces, into);
        }

        /// <summary>The ship flown fights with the saved points: HP up to its hull (0, a save that never had any: a whole hull), the shield as saved (its first tick brings it down to what is fitted).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var world = sim.World;
            var f = PlayerFighter(world, player, world.Ships.Get(player).Class);
            var flown = from.Ships.Find(s => s.Id == from.Flying);
            if (flown != null && flown.Hp > 0) f.Hp = Math.Min(f.HpMax, flown.Hp);
            f.Shield = from.Shield; fighters.Set(player, f);
            salvage.Set(player, new Salvage { Items = GameSave.TakeCargo(salvageIds, salvagePlaces, from) });
        }

        bool Fightable(World world, int id) => world.Alive(id) && fighters.Has(id) && !world.Ships.Has(id) && !Cloaked.Is(world, id) && !InPieces(world, id);   // one that fell in this tick too: see Step

        void Command(World world, in Command c)
        {
            if (c.Type == OneOfAll.Name && salvage.Has(c.Entity)) foreach (var id in salvageIds) salvage.Get(c.Entity).Items.Add(id, 1);
            if (c.Type == Combat.Heal && world.Ships.Has(c.Entity) && fighters.Has(c.Entity))
            {
                ref var h = ref fighters.Get(c.Entity);
                h.Hp = h.HpMax; h.Shield = h.ShieldMax;
                return;
            }
            if (c.Type != Combat.Focus && c.Type != Combat.Fire) return;
            if (!Fightable(world, c.Entity)) return;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !fighters.Has(id)) continue;
                ref var f = ref fighters.Get(id);
                if (c.Type == Combat.Focus)
                {
                    if (f.Target != c.Entity) StopBeam(ref f);
                    f.Target = c.Entity;
                }
                else if (f.Target == c.Entity && f.Firing) StopBeam(ref f);
                else if (world.Bodies.Has(id) && Locked(world, id, world.Bodies.Get(id).Pos, c.Entity)) { if (f.Target != c.Entity) StopBeam(ref f); f.Target = c.Entity; f.Refused++; }   // weapons locked: focused, not fired (the View says why)
                else { f.Target = c.Entity; f.Firing = true; }
            }
        }

        static void StopBeam(ref Fighter f)
        {
            f.Firing = false; f.Beaming = false; f.LanceTick = 0; f.SalvoTick = 0;   // the cycle keeps counting: stopping and starting again never skips the rest
        }

        // ---- one ship, one tick

        void Step(Simulation sim, int id, ref Fighter f)
        {
            var world = sim.World;
            if (world.Npcs.Has(id) && world.Npcs.Get(id).Steered) { ref var n = ref world.Npcs.Get(id); n.Steered = false; n.Course = Vec2.Zero; }   // asked again every tick
            if (InPieces(world, id)) { Mend(sim, id, ref f); return; }
            float boost = 1f, bud = 0f;
            if (world.Ships.Has(id) && world.Ships.Get(id).Class != f.Class && classes.TryGetValue(world.Ships.Get(id).Class, out var flown)) { f.Class = flown.Id; f.HpMax = f.Hp = HullOf(world, id, flown.Id); }   // another class boarded at a station (the garage): its own hull, whole
            if (world.Ships.Has(id) && f.Class != null && HullOf(world, id, f.Class) is var full && full != f.HpMax) { f.Hp = Math.Min(full, f.Hp * full / f.HpMax); f.HpMax = full; }   // a hull skill learned or taken back: the same share of the hull is left
            if (world.Ships.Has(id) && world.Stats.Has(id))   // a refit changes the guns and the shield at once, never the points the ship has (docs/design/01-ship.md → Garage)
            {
                var s = world.Stats.Get(id);
                f.ShieldMax = s.Shield; f.Regen = s.Regen; f.Dps = s.Dps; boost = s.RepairBoost; bud = s.Bud;
            }
            if (f.Shield > f.ShieldMax) f.Shield = f.ShieldMax;   // a saved shield waits for this tick's stats
            if (f.ShieldDown > 0) f.ShieldDown--;
            if (!(world.Npcs.Has(id) && world.Npcs.Get(id) is { Shut: true, Follow: not 0 })) f.Quiet++;   // nothing can hit it now: that is no rest from the fight, so it does not begin to mend its hull
            var drain = world.Conditions.Has(id) ? world.Conditions.Get(id).ShieldDrain : 0f;
            if (f.Silk) Spin(ref f);
            else if (f.Gel) Grow(ref f);
            else if (drain > 0f && world.Npcs.Has(id)) f.Shield = f.ShieldMax = 0f;   // who lives in radiation has no shield left
            else if (drain > 0f) f.Shield = Math.Max(0f, f.Shield - f.ShieldMax * drain * Simulation.Dt);   // radiation: it drains and does not recharge
            else if (f.ShieldDown == 0 && f.Shield < f.ShieldMax) f.Shield = Math.Min(f.ShieldMax, f.Shield + f.Regen * Simulation.Dt);
            if (f.Hp > 0f) f.Hp = Math.Min(f.HpMax, f.Hp + Flesh.Healed(world, id));
            if (f.Hp > 0f && f.Hp < f.HpMax && (f.Quiet >= quietTicks || bud > 0f)) f.Hp = Math.Min(f.HpMax, f.Hp + f.HpMax * t.HullRepair * (f.Quiet >= quietTicks ? boost : bud) * Simulation.Dt);   // in a fight only what a Budding Bot mends
            Fill(world, id, ref f);   // after the recharge: what a key ordered
            var here = world.Bodies.Get(id).Pos;
            var was = f.Beaming;
            f.Beaming = false; f.Split = f.SplitToo = 0;
            var phase = f.Cycle;   // where in the burst-and-rest cycle this tick is; it counts on every tick, firing or not, so toggling the guns cannot skip the rest
            f.Cycle = (f.Cycle + 1) % cycleTicks;
            if (world.Npcs.Has(id)) Think(sim, id, ref f, here);
            if (f.Hides) Hide(world, id, ref f);
            else if (f.Target != 0 && world.Npcs.Has(f.Target) && Cloaked.Is(world, f.Target)) { f.Target = 0; StopBeam(ref f); }   // gone from sight
            if (world.Cloaks.Has(id) && world.Cloaks.Get(id).Fresh) { world.Cloaks.Get(id).Fresh = false; StopBeam(ref f); }   // the guns stop as the cloak goes on
            Sound(world, id, f);
            if (!f.Firing || world.Npcs.Has(id) && world.Npcs.Get(id).Holds) return;
            if (!world.Alive(f.Target) || !fighters.Has(f.Target) || fighters.Get(f.Target).Hp <= 0 && !world.Ships.Has(id)) { f.Target = 0; StopBeam(ref f); return; }   // your beam still lands on one that fell in this tick, whatever the order of the ships
            if (Locked(world, id, here, f.Target)) { StopBeam(ref f); return; }   // a safe zone or a zone of locked weapons: the guns stop (a press on Fire after leaving starts them again)
            if (world.Ships.Has(id) && world.Ships.Get(id).CombatUntil < sim.Tick + 1) world.Ships.Get(id).CombatUntil = sim.Tick + 1;   // guns firing: in a fight this tick (Core's mark; the lab and the fitting read it)
            Surge(sim, id, ref f, here);
            Charge(sim, id, ref f, here);
            CountDown(sim, id, ref f, here);
            var dps = Lances(world, f) ? f.Dps * f.Lance.Steady : Counts(world, f) ? f.Dps * f.Salvo.Steady : f.Dps;   // the rest of it is in its heavy shots
            if (f.LanceLocked) return;   // silent while the line stands still: nothing but the line is red then
            var to = world.Bodies.Get(f.Target).Pos - here;
            if (to.Length > Reach(world, id)) return;   // out of reach: no beam; the cycle goes on and the beam is back with it
            if (phase < onTicks)
            {
                f.Beaming = true; var load = Loaded(sim, id, f.Target, was, phase);
                if (f.Hides) Reveal(world, id, ref f); else Cloaked.End(world, id);
                if (!was) { f.Shots++; sim.Emit(new Event(Combat.Shot, id, f.Target, value: dps * load * beamBoost * onTicks * Simulation.Dt)); }
                Beam(sim, id, f.Target, dps * load, to);
                if (world.Ships.Has(id) && world.Stats.Has(id) && world.Stats.Get(id).Shard is > 0f and var shard) Shatter(sim, id, ref f, shard * load);
            }
        }

        /// <summary>How far (cells) the guns of that ship reach: the fitted lasers' level (<see cref="ShipStats.GunLevel"/>) from level 1's reach to the top level's (data/combat.json rangeScale); level 1's for NPCs and for a game without the fitting feature.</summary>
        float Reach(World world, int id) => Perks.Of(world, id, Perk.Range) * (
            world.Ships.Has(id) && world.Stats.Has(id) && world.Stats.Get(id).GunLevel > 1f ? t.Reach(world.Stats.Get(id).GunLevel, topMark) / Ships.PixelsPerCell : fighters.Get(id).Reach > 0f ? fighters.Get(id).Reach : range);

        void AddDead(int id)
        {
            for (int i = 0; i < deadCount; i++) if (dead[i] == id) return;
            if (deadCount == dead.Length) Array.Resize(ref dead, deadCount * 2);
            dead[deadCount++] = id;
        }

        // ---- the end of a ship

        void Die(Simulation sim, int id)
        {
            var world = sim.World;
            if (world.Ships.Has(id)) { Lose(sim, id); return; }
            var cls = world.Npcs.Has(id) ? world.Npcs.Get(id).Class : null;
            var foe = world.Npcs.Has(id) ? world.Npcs.Get(id).FoeId : null;   // its wreck is of its class, its loot is its foe's
            var pos = world.Bodies.Get(id).Pos;
            if (foe != null && foes.TryGetValue(foe, out var lasting) && lasting.Mends > 0f) { FallApart(sim, id, lasting, pos); return; }   // nobody kills it: no wreck of a ship, no event of a kill, no pay
            if (world.Npcs.Has(id) && world.Npcs.Get(id).Bud)   // let out by a carrier: no wreck, no pay
            {
                Unaim(world, id);
                sim.Emit(new Event(Combat.Destroyed, id, 0, pos));
                world.Destroy(id);
                return;
            }
            var wreck = world.Create();
            var size = t.WreckSize;
            if (cls != null && classes.TryGetValue(cls, out var shape)) size = Math.Max(shape.Shape.W, shape.Shape.H) * t.WreckPerCell;
            world.Bodies.Set(wreck, Body.At(pos));
            wrecks.Set(wreck, Wreck.Made(cls, foe != null && loots.TryGetValue(foe, out var table) ? table.Drops : Array.Empty<Drop>(), sim.Rng, size));
            if (foe != cls) wrecks.Get(wreck).Foe = foe;
            var yours = hurtByPlayer.TryGetValue(id, out var killer);
            wrecks.Get(wreck).Lode = LodeIn(id, foe) / (yours ? 1 : 2);
            if (!yours) wrecks.Get(wreck).Halve();   // fallen to the other side in a battle: half of it burnt
            world.Pickups.Set(wreck, new Pickup { Radius = size / 2f, IsWreck = true });
            Unaim(world, id);
            sim.Emit(new Event(Combat.Destroyed, id, wreck, pos));
            if (yours) Paid(sim, id, killer, foe, cls, pos);   // only the player's kills pay (one event per death: Die runs once per ship)
            world.Destroy(id);
        }

        /// <summary>HP at zero: the ship and its cargo are lost (Mining reacts to the event), the player wakes in the free ship (Sol puts it at the station). Salvage and lode stay.</summary>
        void Lose(Simulation sim, int id)
        {
            var world = sim.World;
            Explain(sim, id);
            world.Ships.Get(id).Class = freeShip;
            fighters.Set(id, PlayerFighter(world, id, freeShip)); loads.Remove(id);
            for (int p = 1; p < world.NextId; p++)
                if (fighters.Has(p) && !world.Ships.Has(p)) Calm(world, p, ref fighters.Get(p));
            sim.Emit(new Event(ShipEvents.Lost, id, point: world.Bodies.Get(id).Pos));
            sim.Emit(new Event(Combat.Destroyed, id, 0, world.Bodies.Get(id).Pos));
            sim.Send(new Command(Pickups.Cancel, id));
        }
    }
}
