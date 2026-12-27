using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Jump.Sim
{
    /// <summary>Carries out <see cref="JumpFeature.Charge"/> and <see cref="JumpFeature.DebugGrant"/>, runs every charge and keeps the save's <c>pilot.jump</c>. It runs after the features that hit ships (Rim, Combat: their events of
    /// this tick cancel a charge) and the one that lays the system out (Sol: Core's <see cref="Place"/>), and before the lab, which takes the cell count back from Core's <see cref="Cells"/> at the start of its step: a cell spent here is
    /// gone from the lab in the same tick, so a save made right after <see cref="JumpFeature.Done"/> holds it. Nothing here reads a clock or a random number.</summary>
    public sealed partial class JumpSystem : ISystem, IHasStores, ISaves, IFootprints
    {
        readonly JumpTuning tuning;
        readonly int chargeTicks;
        Store<JumpDrive> drives;
        Store<Place> places;
        Store<Cells> cells;

        public JumpSystem(DataSet data, JumpGate[] gates, string[] uncharted = null, JumpHole hole = default, JumpFar far = default)
        {
            Far = far;
            tuning = JumpTuning.Of(data);
            chargeTicks = tuning.ChargeTicks;
            Chart(gates, uncharted, hole);
        }

        public JumpTuning Tuning => tuning;
        /// <summary>How many ticks a charge takes.</summary>
        public int ChargeTicks => chargeTicks;
        /// <summary>The same for a ship whose pilot's skills shorten it.</summary>
        public int ChargeTicksOf(World world, int ship) => Perks.Whole(world, ship, Perk.JumpCharge, chargeTicks);

        /// <summary>The ship has what a jump costs: a cell, or the skill that makes jumps free.</summary>
        public bool CanPay(World world, int ship) => Perks.Has(world, ship, BigPerk.FreeJumps) || CellsOf(world, ship) >= 1;

        /// <summary>Whether the ship can pay for this system's hole: a cell, or nothing where the hole is free (<see cref="JumpHole.Free"/>).</summary>
        bool CanCross(World world, int ship, bool on = false) => (Hole.Free && !on) || CanPay(world, ship);

        /// <summary>Whether this pilot sees the hole's way on (<see cref="JumpHole.On"/>): there is one, and its technology is owned.</summary>
        public bool LeadsOn(World world, int ship) => Hole.On.Target != null && Techs.Has(world, ship, Hole.On.Technology);

        void Pay(World world, int ship) { if (!Perks.Has(world, ship, BigPerk.FreeJumps)) cells.Get(ship).Count--; }
        /// <summary>Which system this is and which is Earth's.</summary>
        public JumpFar Far { get; }

        /// <summary>Where the skill Earth and back takes this ship now: to Earth, at Earth back to where the last such jump began; null: nowhere (no skill, no drive, nothing to go back to).</summary>
        public string FarTarget(World world, int ship)
        {
            if (Far.Here == null || !Perks.Has(world, ship, BigPerk.EarthJump) || !drives.Has(ship) || !drives.Get(ship).Owned) return null;
            var to = Far.Here == Far.Earth ? drives.Get(ship).Back : Far.Earth;
            return Far.NameOf(to) != null ? to : null;
        }

        /// <summary>The arcs of the system this Sim lays out.</summary>
        public JumpGate[] Gates { get; private set; }

        /// <summary>The black hole in the middle of this system, or none (<see cref="JumpHole.Exists"/>).</summary>
        public JumpHole Hole { get; private set; }

        /// <summary>The neighbours on the map that no arc leads to yet (ids of data/starmap.json).</summary>
        public string[] Uncharted { get; private set; }

        /// <summary>Gives this system its arcs and its neighbours with none: the composition root does when it builds the Sim (App/Sim Travel); a test or a picture may give its own.</summary>
        public void Chart(JumpGate[] gates, string[] uncharted = null, JumpHole hole = default)
        {
            Hole = hole;
            Gates = gates ?? Array.Empty<JumpGate>();
            Uncharted = uncharted ?? Array.Empty<string>();
        }

        /// <summary>The hole is a landmark: no ore rock is laid in its circle, where a ship that flies for it would cross.</summary>
        public void Footprints(List<(Vec2 at, float radius)> into) { if (Hole.Exists) into.Add((Hole.Middle, Hole.Radius)); }

        /// <summary>Why the ship cannot jump to the neighbour <paramref name="system"/>: no drive yet, no arc of this system leads there, or no fuel cell; null: it can, from the arc.</summary>
        public string WhyNot(World world, int ship, string system)
        {
            if (!(drives.Has(ship) && drives.Get(ship).Owned)) return tuning.NoDrive;
            foreach (var g in Gates) if (g.Target == system) return !CanPay(world, ship) ? tuning.NoCell : null;
            return tuning.Uncharted;
        }

        /// <summary>Where to fly for a jump to the neighbour <paramref name="system"/> (<see cref="JumpFeature.CourseTo"/>); null: no arc leads there, or the system has no circle.</summary>
        public Vec2? CourseTo(World world, int ship, string system)
        {
            places ??= world.Find<Place>();
            if (places == null || !places.Has(ship) || !world.Bodies.Has(ship) || !(places.Get(ship).Radius > 0f)) return null;
            foreach (var g in Gates) if (g.Target == system) return JumpFeature.CourseTo(tuning, g, places.Get(ship), world.Bodies.Get(ship).Pos);
            return null;
        }

        public void AddStores(World world)
        {
            if (drives != null) throw new InvalidOperationException("this JumpSystem already belongs to a Simulation: make one per Simulation (JumpFeature.Systems)");
            drives = world.AddStore<JumpDrive>(JumpDrive.Hash, JumpDrive.State);
        }

        /// <summary>The gate whose arc the ship is in now, or -1.</summary>
        public int GateOf(World world, int ship)
        {
            places ??= world.Find<Place>();
            if (places == null || !places.Has(ship) || !world.Bodies.Has(ship)) return -1;
            return JumpFeature.GateAt(tuning, Gates, places.Get(ship), world.Bodies.Get(ship).Pos);
        }

        /// <summary>The fuel cells in the ship's store (0 when the game keeps none).</summary>
        public int CellsOf(World world, int ship)
        {
            cells ??= world.Find<Cells>();
            return cells != null && cells.Has(ship) ? cells.Get(ship).Count : 0;
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            foreach (var c in sim.Commands)
            {
                if (c.Type != JumpFeature.Charge && c.Type != JumpFeature.DebugGrant && c.Type != JumpFeature.Confirm && c.Type != JumpFeature.ConfirmOn && c.Type != JumpFeature.NotNow && c.Type != JumpFeature.Earth) continue;
                if (!world.Alive(c.Entity) || !world.Ships.Has(c.Entity)) continue;
                if (c.Type == JumpFeature.Confirm || c.Type == JumpFeature.ConfirmOn || c.Type == JumpFeature.NotNow) { Answer(sim, c.Entity, c.Type != JumpFeature.NotNow, c.Type == JumpFeature.ConfirmOn); continue; }
                if (!drives.Has(c.Entity)) drives.Set(c.Entity, default);
                ref var d = ref drives.Get(c.Entity);
                if (c.Type == JumpFeature.DebugGrant) d.Owned = true;
                else if (c.Type == JumpFeature.Earth) PressFar(sim, c.Entity, ref d);
                else Press(sim, c.Entity, ref d);
            }
            if (Hole.Exists && sim.Tick >= 2) AtTheHole(sim);   // not in the first ticks: a loaded game says again what its missions gave only then
            for (int id = 1; id < world.NextId; id++)
            {
                if (!drives.Has(id)) continue;
                if (drives.Get(id).Charging) Run(sim, id, ref drives.Get(id));
                SteerHelm(world, id, drives.Get(id));
            }
        }

        void Press(Simulation sim, int ship, ref JumpDrive d)
        {
            if (d.Charging) { if (!d.Holing) Stop(sim, ship, ref d, JumpFeature.Stopped); return; }   // a crossing cannot be stopped
            if (!d.Owned) { Note(sim, ship, ref d, JumpFeature.NoDrive); return; }
            var gate = GateOf(sim.World, ship);
            if (gate < 0) { Note(sim, ship, ref d, JumpFeature.NoArc); return; }
            if (!CanPay(sim.World, ship)) { Note(sim, ship, ref d, JumpFeature.NoCell); return; }
            d.Charging = true; d.Charge = 0; d.Gate = gate;
            sim.Emit(new Event(JumpFeature.Charging, ship, value: gate));
        }

        void PressFar(Simulation sim, int ship, ref JumpDrive d)
        {
            if (d.Charging || FarTarget(sim.World, ship) == null) return;   // the Map shows no key then
            if (!CanPay(sim.World, ship)) { Note(sim, ship, ref d, JumpFeature.NoCell); return; }
            d.Charging = true; d.Far = true; d.Charge = 0; d.Gate = 0;
            d.Asking = false; d.Asked = false;   // a black hole's question waits until the charge is over
            sim.Emit(new Event(JumpFeature.Charging, ship, value: JumpFeature.Far));
        }

        /// <summary>The answer to the hole's question: Cross arms the crossing (only for a pilot with the crossing and a cell, in the warning ring), Not now closes the question and arms nothing.</summary>
        void Answer(Simulation sim, int ship, bool cross, bool on)
        {
            if (!drives.Has(ship)) return;
            ref var d = ref drives.Get(ship);
            d.Asking = false;
            if (!cross || !Hole.Exists || !d.Crosses || d.Charging || !CanCross(sim.World, ship, on) || (on && !LeadsOn(sim.World, ship))) return;
            if (!sim.World.Bodies.Has(ship) || !Hole.Within(sim.World.Bodies.Get(ship).Pos, Hole.Radius * tuning.WarnFactor)) return;
            d.Asked = true; d.Armed = true; d.On = on;
        }

        /// <summary>The player's ship (the only one with a Core <see cref="Place"/>) near the hole. Within <see cref="JumpTuning.WarnFactor"/> radii, with the crossing and a cell, it is asked once per approach (<see cref="JumpDrive.Asking"/>); the question and the arm end when it leaves that ring.
        /// In the hole an armed ship begins the crossing at once; an unarmed one is refused once per way in and asked once more. Nobody else crosses.</summary>
        void AtTheHole(Simulation sim)
        {
            var world = sim.World;
            places ??= world.Find<Place>();
            if (places == null) return;
            var warn = Hole.Radius * tuning.WarnFactor;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Alive(id) || !places.Has(id) || !world.Ships.Has(id) || !world.Bodies.Has(id)) continue;
                var pos = world.Bodies.Get(id).Pos;
                var near = Hole.Within(pos, warn);
                if (!near && !(drives.Has(id) && Touched(drives.Get(id)))) continue;
                if (!drives.Has(id)) drives.Set(id, default);
                ref var d = ref drives.Get(id);
                var inside = Hole.Holds(pos);
                var edge = inside != d.Inside;
                d.Inside = inside;
                var cell = CanCross(world, id, d.On);
                if (!near) { d.Armed = false; d.On = false; d.Asked = false; d.Asking = false; }
                else if (d.Crosses && cell && !d.Asked && !d.Armed && !d.Charging) { d.Asked = true; d.Asking = true; }
                if (!d.Crosses || !cell) d.Asking = false;
                if (!inside || d.Charging) continue;
                if (!d.Crosses) { if (edge) Note(sim, id, ref d, JumpFeature.NoCrossing); }
                else if (!cell) { if (edge) Note(sim, id, ref d, JumpFeature.NoCell); }
                else if (!d.Armed)
                {
                    if (!edge) continue;
                    Note(sim, id, ref d, JumpFeature.NoConfirm);
                    d.Asking = true;   // in the hole itself the question comes once more: a pilot who said Not now may change their mind
                }
                else
                {
                    d.Asking = false; d.Charging = true; d.Holing = true; d.Charge = 0; d.Gate = 0;
                    sim.Emit(new Event(JumpFeature.Charging, id, value: d.On ? JumpFeature.HoleOn : JumpFeature.Hole));
                }
            }
        }

        static bool Touched(in JumpDrive d) => d.Inside || d.Armed || d.Asked || d.Asking;

        /// <summary>A crossing: nothing stops it (no hit, no press, no flying out) but the ship's loss; the last tick spends a cell and says it is done.</summary>
        void Cross(Simulation sim, int ship, ref JumpDrive d)
        {
            if (Lost(sim, ship)) { d.Charging = false; d.Holing = false; d.Armed = false; d.On = false; d.Charge = 0; return; }
            if (++d.Charge < tuning.CrossTicks) return;
            var on = d.On;
            if (!CanCross(sim.World, ship, on)) { Stop(sim, ship, ref d, JumpFeature.NoCell); return; }
            if (on || !Hole.Free) Pay(sim.World, ship);
            d.Toll = 0; d.Paid = 0;   // nobody asks a toll at a hole
            d.Charging = false; d.Holing = false; d.Armed = false; d.On = false; d.Charge = 0; d.Jumps++;
            sim.Emit(new Event(JumpFeature.Done, ship, value: on ? JumpFeature.HoleOn : JumpFeature.Hole));
        }

        bool Lost(Simulation sim, int ship)
        {
            foreach (var e in sim.Events.Items) if (e.Entity == ship && Contains(tuning.LossEvents, e.Type)) return true;
            return false;
        }

        /// <summary>One tick of a charge: a hit or a step out of its arc (a jump to Earth has none) stops it; the last tick spends a cell and jumps.</summary>
        void Run(Simulation sim, int ship, ref JumpDrive d)
        {
            if (d.Holing) { Cross(sim, ship, ref d); return; }
            if (WasHit(sim, ship)) { Stop(sim, ship, ref d, JumpFeature.WasHit); return; }
            if (d.Far && Lost(sim, ship)) { d.Charging = false; d.Far = false; d.Charge = 0; return; }   // the ship that wakes does not go on with it
            if (d.Far && FarTarget(sim.World, ship) == null) { Stop(sim, ship, ref d, JumpFeature.Stopped); return; }   // the skill was taken back
            if (!d.Far && GateOf(sim.World, ship) != d.Gate) { Stop(sim, ship, ref d, JumpFeature.LeftArc); return; }
            if (++d.Charge < ChargeTicksOf(sim.World, ship)) return;
            if (!CanPay(sim.World, ship)) { Stop(sim, ship, ref d, JumpFeature.NoCell); return; }   // the store emptied while it charged
            Pay(sim.World, ship);
            PayToll(sim.World, ship, ref d, d.Far ? FarToll(sim.World, ship) : Gates[d.Gate].Toll);
            var gate = d.Gate;
            d.Charging = false; d.Charge = 0; d.Jumps++;
            if (d.Far)
            {
                d.Far = false;
                if (Far.Here != Far.Earth) { d.Back = Far.Here; d.BackAt = sim.World.Bodies.Get(ship).Pos; }
                sim.Emit(new Event(JumpFeature.Done, ship, value: JumpFeature.Far));
                return;
            }
            sim.Emit(new Event(JumpFeature.Done, ship, point: JumpFeature.Direction(Gates[gate].Degrees), value: gate));
        }

        bool WasHit(Simulation sim, int ship)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Entity == ship && Contains(tuning.HitEvents, e.Type)) return true;
                if (e.Other == ship && Contains(tuning.ShotEvents, e.Type)) return true;
            }
            return false;
        }

        static bool Contains(string[] list, string type)
        {
            for (int i = 0; i < list.Length; i++) if (list[i] == type) return true;
            return false;
        }

        static void Stop(Simulation sim, int ship, ref JumpDrive d, int why)
        {
            d.Charging = false; d.Holing = false; d.Far = false; d.Armed = false; d.On = false; d.Charge = 0; d.Gate = 0;
            Note(sim, ship, ref d, why);
        }

        static void Note(Simulation sim, int ship, ref JumpDrive d, int why)
        {
            d.Notices++; d.Notice = why;
            sim.Emit(new Event(JumpFeature.Refused, ship, value: why));
        }

        /// <summary>The pilot owns the drive or not; a game that never touched the drive leaves the save's field as it was.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!drives.Has(player)) return;
            var d = drives.Get(player);
            into.JumpDrive = d.Owned; into.Back = d.Back ?? ""; into.BackX = d.BackAt.X; into.BackY = d.BackAt.Y;
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            if (from.JumpDrive) drives.Set(player, new JumpDrive { Owned = true, Back = string.IsNullOrEmpty(from.Back) ? null : from.Back, BackAt = new Vec2(from.BackX, from.BackY) });
        }
    }
}
