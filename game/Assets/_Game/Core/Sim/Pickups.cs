using System;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>Something the player picks up by clicking it (an ore rock, a wreck; docs/design/02-resources.md → How to collect), Core's component so that
    /// the walking-up and the queue are written once. <see cref="Radius"/> is how big it is (cells): for a click, and the ship's middle must come within it plus one ship length (<see cref="PickupTuning.ReachShips"/>). The feature that owns the thing reacts to <see cref="Pickups.Reached"/> and sets <see cref="Taken"/> (the tick it was taken):
    /// its View shows the break-up by it, and Core removes the entity <see cref="PickupTuning.BreakTicks"/> later.</summary>
    public struct Pickup
    {
        public float Radius;
        public int Taken;
        /// <summary>How many ticks the break-up lasts, written when a ship reaches it (a Pickup Booster shortens it); 0 = <see cref="PickupTuning.BreakTicks"/>.</summary>
        public int Break;
        /// <summary>A wreck, not a rock (whoever makes it says so): which skill makes its break-up shorter.</summary>
        public bool IsWreck;

        /// <summary>The ticks this thing breaks up for.</summary>
        public readonly int Ticks(PickupTuning t) => Break > 0 ? Break : t.BreakTicks;

        internal static ulong Hash(ulong h, in Pickup p)
        {
            h = SimHash.Mix(SimHash.Mix(h, SimHash.Bits(p.Radius)), (ulong)(uint)p.Taken);
            return p.Break == 0 ? h : SimHash.Mix(h, (ulong)(uint)p.Break);
        }

        internal static void State(in Pickup p, Json e)
        {
            if (p.Taken != 0) e.Add("taken", Json.Of(p.Taken));
        }
    }

    /// <summary>How picking up works, data/pickup.json (one entry, "default").</summary>
    public sealed class PickupTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The ship's middle stops this many ship lengths (<see cref="ShipClass.Length"/>) from the thing's edge and takes it from there.</summary>
        public float ReachShips { get; }
        /// <summary>The break-up takes this long (seconds); then the thing is gone.</summary>
        public float BreakSeconds { get; }
        /// <summary>How many clicks wait in the queue.</summary>
        public int Queue { get; }

        public PickupTuning(Fields f)
        {
            Id = f.String("id"); ReachShips = f.Float("reachShips"); BreakSeconds = f.Float("breakSeconds"); Queue = f.Int("queue");
            if (!(ReachShips >= 0.25f && ReachShips <= 10)) throw f.Bad("reachShips", $"is {ReachShips}, must be 0.25 to 10 ship lengths");
            if (!(BreakSeconds >= 0.1f && BreakSeconds <= 10)) throw f.Bad("breakSeconds", $"is {BreakSeconds}, must be 0.1 to 10");
            if (Queue < 1 || Queue > 32) throw f.Bad("queue", $"is {Queue}, must be 1 to 32");
        }

        public int BreakTicks => (int)(BreakSeconds * Simulation.TickRate);

        /// <summary>The <see cref="Pickup.Break"/> of a thing this ship takes: shorter with a Pickup Booster and skills, 0 when it is the usual time.</summary>
        public int BreakFor(World world, int ship, bool wreck)
        {
            var faster = (1f + (world.Stats.Has(ship) ? world.Stats.Get(ship).PickupBoost : 0f)) / Perks.Of(world, ship, wreck ? Perk.Loot : Perk.PickupTime);
            return faster > 1f ? Math.Max(1, (int)(BreakTicks / faster + 0.5f)) : 0;
        }

        public static Topic<PickupTuning> Topic() => new Topic<PickupTuning>("pickup", f => new PickupTuning(f));

        public static PickupTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { $"pickup.json: no entry \"{Default}\"" });
        }
    }

    /// <summary>The names of the pickup commands and event.</summary>
    public static class Pickups
    {
        /// <summary>Click on a <see cref="Pickup"/>: <see cref="Command.Entity"/> is the thing; the ship flies there if far and takes it (several clicks queue).</summary>
        public const string Take = "pickup.take";
        /// <summary>Empties the queue (a feature sends it when the ship is lost). A move command of the player's does the same.</summary>
        public const string Cancel = "pickup.cancel";
        /// <summary>Emitted when the ship is close enough: entity = the ship, other = the thing, point = where it lies.</summary>
        public const string Reached = "pickup.reached";
    }

    /// <summary>The player's queue of things to pick up (one per <see cref="Ship"/>), kept in the world.</summary>
    public struct Errand
    {
        public int[] Queue;
        public int Count;
        /// <summary>True while the queue has sent the ship to <see cref="Head"/>; its own move commands are marked <see cref="Command.Internal"/>, so they are told from the player's.</summary>
        public bool Active;
        public int Head;

        internal static ulong Hash(ulong h, in Errand e)
        {
            h = SimHash.Mix(SimHash.Mix(h, (ulong)(uint)e.Count), ((ulong)(uint)e.Head << 1) | (e.Active ? 1UL : 0UL));
            for (int i = 0; i < e.Count; i++) h = SimHash.Mix(h, (ulong)(uint)e.Queue[i]);
            return h;
        }

        internal static void State(in Errand e, Json j)
        {
            if (e.Count == 0) return;
            var q = Json.Arr();
            for (int i = 0; i < e.Count; i++) q.Add(Json.Of(e.Queue[i]));
            j.Add("queue", q);
        }
    }

    /// <summary>Walks the ship up to what it was told to pick up. Runs first in a tick, before the features that react to <see cref="Pickups.Reached"/>.
    /// It sends the ship Core's own <see cref="Commands.MoveTo"/>, and <see cref="Commands.Stop"/> when the thing is taken (queued for the next tick, like a click), so Flight needs no knowledge of it;
    /// a move command that is not its own (the player steers) empties the queue.</summary>
    public sealed class Errands : ISystem, IHasStores
    {
        readonly int queueMax;
        readonly PickupTuning tuning;
        readonly float reachShips;
        readonly System.Collections.Generic.Dictionary<string, float> lengths = new System.Collections.Generic.Dictionary<string, float>();   // each ship class's length (data/ships.json), read once
        Store<Errand> errands;

        public Errands(DataSet data)
        {
            var t = PickupTuning.Of(data);
            tuning = t;
            queueMax = t.Queue; reachShips = t.ReachShips;
            foreach (var c in data.Get(Ships.Topic())) lengths[c.Id] = c.Length;
        }

        public void AddStores(World world)
        {
            if (errands != null) throw new InvalidOperationException("this Errands already belongs to a Simulation: make one per Simulation");
            errands = world.AddStore<Errand>(Errand.Hash, Errand.State);
        }

        /// <summary>How close (cells) the middle of a ship of this class must come to a thing of that radius: its edge plus the ship's own length, times 1 + <paramref name="boost"/> (a Pickup Booster).</summary>
        public float Range(string shipClass, float radius, float boost = 0f) => (radius + reachShips * (lengths.TryGetValue(shipClass, out var length) ? length : 0f)) * (1f + boost);

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Ships.Has(id) && !errands.Has(id)) errands.Set(id, new Errand { Queue = new int[queueMax] });
                if (world.Pickups.Has(id) && world.Pickups.Get(id).Taken != 0 && sim.Tick - world.Pickups.Get(id).Taken >= world.Pickups.Get(id).Ticks(tuning)) world.Destroy(id);
            }
            foreach (var c in sim.Commands)
                for (int id = 1; id < world.NextId; id++)
                {
                    if (!errands.Has(id)) continue;
                    ref var e = ref errands.Get(id);
                    if (c.Type == Pickups.Take && world.Alive(c.Entity) && world.Pickups.Has(c.Entity)) Add(ref e, c.Entity);
                    else if (c.Type == Pickups.Cancel) Clear(ref e);
                    else if (c.Type == Commands.MoveTo && c.Entity == id && !c.Internal) Clear(ref e);
                }
            for (int id = 1; id < world.NextId; id++)
                if (errands.Has(id) && world.Bodies.Has(id)) Work(sim, id, ref errands.Get(id));
        }

        void Add(ref Errand e, int thing)
        {
            e.Queue[0] = thing;   // a new click replaces the old one: the ship goes only to the last thing clicked
            e.Count = 1;
        }

        static void Clear(ref Errand e)
        {
            e.Count = 0;
            e.Active = false;
            e.Head = 0;
        }

        static void Pop(ref Errand e)
        {
            for (int i = 1; i < e.Count; i++) e.Queue[i - 1] = e.Queue[i];
            e.Count--;
        }

        void Work(Simulation sim, int ship, ref Errand e)
        {
            var world = sim.World;
            while (e.Count > 0 && (!world.Alive(e.Queue[0]) || !world.Pickups.Has(e.Queue[0]) || world.Pickups.Get(e.Queue[0]).Taken != 0 || !world.Bodies.Has(e.Queue[0]))) Pop(ref e);
            var here = world.Bodies.Get(ship).Pos;
            if (e.Count == 0)
            {
                if (e.Active) Stop(sim, ship);   // the queue is done
                e.Active = false;
                return;
            }
            var thing = e.Queue[0];
            var at = world.Bodies.Get(thing).Pos;
            var boost = world.Stats.Has(ship) ? world.Stats.Get(ship).PickupBoost : 0f;   // a Pickup Booster: the ship takes things from that much further away (it stops earlier) and they break up that much quicker (0 = the data's reach and time)
            if ((at - here).Length <= Range(world.Ships.Get(ship).Class, world.Pickups.Get(thing).Radius, (1f + boost) * Perks.Of(world, ship, Perk.PickupReach) - 1f))
            {
                ref var pickup = ref world.Pickups.Get(thing);
                pickup.Break = tuning.BreakFor(world, ship, pickup.IsWreck);
                sim.Emit(new Event(Pickups.Reached, ship, thing, at));
                Pop(ref e);
                if (e.Count == 0) { Stop(sim, ship); e.Active = false; }
                return;
            }
            if (world.Helms.Has(ship)) { Clear(ref e); return; }   // the helm is taken: a thing out of reach is not flown to, then or later
            if (world.Stats.Has(ship) && world.Stats.Get(ship).Speed <= 0f)
            {
                Send(sim, ship, at);   // no engine (decisions 2026-12-19): flight refuses it and says so; the walk-up is dropped, or the queue would stay dead after the engine is fitted
                Clear(ref e);
                return;
            }
            if (!e.Active || e.Head != thing)
            {
                Send(sim, ship, at);
                e.Active = true;
                e.Head = thing;
            }
        }

        static void Stop(Simulation sim, int ship) => sim.Send(new Command(Commands.Stop, ship));

        static void Send(Simulation sim, int ship, Vec2 point)
        {
            sim.Send(new Command(Commands.MoveTo, ship, point));
        }
    }
}
