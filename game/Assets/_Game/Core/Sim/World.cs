using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>Where a thing is on the play plane and how it moves: the Core component every feature may read.
    /// <see cref="Prev"/> is the position one tick earlier, so the View can draw between the last two states.</summary>
    public struct Body
    {
        public Vec2 Pos, Prev, Vel;

        /// <summary>A body standing at <paramref name="pos"/>: its previous position is the same, so the View does not draw it
        /// sliding in from the origin on its first frame. Create bodies with this.</summary>
        public static Body At(Vec2 pos, Vec2 vel = default) => new Body { Pos = pos, Prev = pos, Vel = vel };
    }

    /// <summary>A ship: its class, an id of data/ships.json (<see cref="Ships"/>). The Core component that tells features what an entity is.</summary>
    public struct Ship
    {
        public string Class;
        /// <summary>The tick until which the ship counts as in combat (the feature that fights sets it when the ship is hit); the fitting feature refuses changes until then.</summary>
        public int CombatUntil;
    }

    /// <summary>Mixes a component into the Sim's hash (use <see cref="SimHash"/>); every store has one, so <see cref="Simulation.Hash"/> sees every component.</summary>
    public delegate ulong StoreHash<T>(ulong h, in T item);

    /// <summary>Adds a component's fields to an entity of the state document (DevTools' StateJson: expectations, snapshots, maps).</summary>
    public delegate void StoreState<T>(in T item, Json entity);

    /// <summary>The things of the game: an entity is a number (never 0, never reused), and its data sits in stores, one per
    /// component type. Core owns <see cref="Bodies"/> and <see cref="Ships"/>; a feature makes its own stores with <see cref="AddStore{T}"/>.</summary>
    public sealed class World
    {
        /// <summary>Entity numbers stay below this (about a million): stores are arrays by number and loops run to
        /// <see cref="NextId"/>, so a number this big already costs megabytes. Short-lived things (shots, effects) are
        /// not entities (docs/architecture.md → Sim and View).</summary>
        public const int MaxIds = 1 << 20;

        readonly List<IStore> stores = new List<IStore>();
        bool[] alive = new bool[64];

        /// <summary>The number the next <see cref="Create"/> returns; every entity is below it.</summary>
        public int NextId { get; private set; } = 1;
        public Store<Body> Bodies { get; }
        public Store<Ship> Ships { get; }
        public Store<Npc> Npcs { get; }
        public Store<Pickup> Pickups { get; }
        /// <summary>Gear every feature may read: what a ship can do now, the modules the player owns, the places where it can trade.</summary>
        public Store<ShipStats> Stats { get; }
        public Store<Locker> Lockers { get; }
        public Store<Spare> Spares { get; }
        public Store<Dock> Docks { get; }
        /// <summary>What the place a ship is in does to it.</summary>
        public Store<Conditions> Conditions { get; }
        /// <summary>What the pilot's skills change on it.</summary>
        public Store<Perks> Perks { get; }
        /// <summary>Who nobody sees now.</summary>
        public Store<Cloaked> Cloaks { get; }
        /// <summary>Whose pilot does not steer now.</summary>
        public Store<Helm> Helms { get; }

        public World()
        {
            Npcs = AddStore<Npc>(Npc.Hash, Npc.State);
            Pickups = AddStore<Pickup>(Pickup.Hash, Pickup.State);
            Stats = AddStore<ShipStats>(ShipStats.Hash, ShipStats.State);
            Lockers = AddStore<Locker>(Locker.Hash, Locker.State);
            Spares = AddStore<Spare>(Spare.Hash, Spare.State);
            Docks = AddStore<Dock>(Dock.Hash, Dock.State);
            Conditions = AddStore<Conditions>(Sim.Conditions.Hash, Sim.Conditions.State);
            Perks = AddStore<Perks>(Sim.Perks.Hash, Sim.Perks.State);
            Cloaks = AddStore<Cloaked>(Cloaked.Hash, Cloaked.State);
            Helms = AddStore<Helm>(Helm.Hash, Helm.State);
            Bodies = AddStore((ulong h, in Body b) => SimHash.Mix(SimHash.Mix(h, SimHash.Bits(b.Pos)), SimHash.Mix(SimHash.Bits(b.Prev), SimHash.Bits(b.Vel))),
                (in Body b, Json e) => e.Add("pos", SimHash.ToJson(b.Pos)).Add("vel", SimHash.ToJson(b.Vel)));
            Ships = AddStore((ulong h, in Ship s) => SimHash.Mix(SimHash.Text(h, s.Class), (ulong)(uint)s.CombatUntil), (in Ship s, Json e) => e.Add("ship", Json.Of(s.Class ?? "")));
        }

        /// <summary>A new component store. <paramref name="hash"/> puts the component into the Sim's hash (so two runs that differ in it
        /// differ in the hash); <paramref name="state"/> writes it into the state document (none: it does not show there).</summary>
        public Store<T> AddStore<T>(StoreHash<T> hash, StoreState<T> state = null) where T : struct
        {
            var store = new Store<T>(this, hash ?? throw new ArgumentNullException(nameof(hash)), state);
            stores.Add(store);
            return store;
        }

        /// <summary>The first store of component <typeparamref name="T"/>, or null when no system added one (its feature is off). For readers
        /// such as a feature's View; the system that owns the store keeps it from <see cref="AddStore{T}"/>.</summary>
        public Store<T> Find<T>() where T : struct
        {
            foreach (var store in stores)
                if (store is Store<T> found) return found;
            return null;
        }

        public int Create()
        {
            int id = NextId;
            if (id >= MaxIds) throw new InvalidOperationException($"entity number {id} is outside 1 to {MaxIds - 1}");
            if (id >= alive.Length) Array.Resize(ref alive, Math.Max(alive.Length * 2, id + 1));
            alive[id] = true;
            NextId = id + 1;
            return id;
        }

        public bool Alive(int id) => id > 0 && id < NextId && id < alive.Length && alive[id];

        public void Destroy(int id)
        {
            if (!Alive(id)) return;
            alive[id] = false;
            foreach (var store in stores) store.Remove(id);
        }

        /// <summary>Mixes every component of a living entity into <paramref name="h"/>, store by store in the order they were added.</summary>
        public ulong Hash(ulong h, int id)
        {
            foreach (var store in stores) h = store.Hash(h, id);
            return h;
        }

        /// <summary>Adds every component of the entity that has a state writer to <paramref name="entity"/>.</summary>
        public void Describe(int id, Json entity)
        {
            foreach (var store in stores) store.Describe(id, entity);
        }
    }

    interface IStore
    {
        void Remove(int id);
        ulong Hash(ulong h, int id);
        void Describe(int id, Json entity);
    }

    /// <summary>One component per entity, kept in an array by entity number: no allocation while playing, only when it grows.</summary>
    public sealed class Store<T> : IStore where T : struct
    {
        readonly World world;
        readonly StoreHash<T> hash;
        readonly StoreState<T> state;
        T[] items = new T[64];
        bool[] has = new bool[64];

        internal Store(World world, StoreHash<T> hash, StoreState<T> state)
        {
            this.world = world; this.hash = hash; this.state = state;
        }

        public bool Has(int id) => id > 0 && id < has.Length && has[id];

        /// <summary>How many entities have this component.</summary>
        public int Count { get; private set; }

        /// <summary>The component by reference, to change it in place. The entity must have one.</summary>
        public ref T Get(int id)
        {
            if (!Has(id)) throw new KeyNotFoundException($"entity {id} has no component in this store");
            return ref items[id];
        }

        /// <summary>Gives a living entity this component; a number that was never made or is dead is refused (it would come back to life in this store only).</summary>
        public void Set(int id, in T value)
        {
            if (!world.Alive(id)) throw new ArgumentOutOfRangeException(nameof(id), $"entity {id} is not alive (make it with World.Create; a dead number is never used again)");
            if (id >= items.Length)
            {
                int size = Math.Max(items.Length * 2, id + 1);
                Array.Resize(ref items, size);
                Array.Resize(ref has, size);
            }
            if (!has[id]) Count++;
            items[id] = value;
            has[id] = true;
        }

        public void Remove(int id)
        {
            if (!Has(id)) return;
            Count--;
            has[id] = false;
            items[id] = default;
        }

        ulong IStore.Hash(ulong h, int id) => Has(id) ? hash(h, items[id]) : h;

        void IStore.Describe(int id, Json entity)
        {
            if (state != null && Has(id)) state(items[id], entity);
        }
    }

    /// <summary>The pieces of the Sim's hash (FNV-1a over bytes; float bits, exact) and of the state document, shared by Core's and the features' stores.</summary>
    public static class SimHash
    {
        public static ulong Mix(ulong h, ulong v)
        {
            for (int i = 0; i < 8; i++, v >>= 8) h = (h ^ (v & 0xFF)) * 1099511628211UL;
            return h;
        }

        public static ulong Bits(float f) => (uint)BitConverter.SingleToInt32Bits(f);

        public static ulong Bits(Vec2 v) => (Bits(v.X) << 32) | Bits(v.Y);

        public static ulong Text(ulong h, string s)
        {
            if (s == null) return Mix(h, ulong.MaxValue);
            h = Mix(h, (ulong)s.Length);
            foreach (var c in s) h = Mix(h, c);
            return h;
        }

        /// <summary>A float for the state document; a number that went wrong (NaN, infinity) is null, so the state can still be written and read.</summary>
        public static Json ToJson(float f) => float.IsNaN(f) || float.IsInfinity(f) ? GD.Data.Json.Null() : GD.Data.Json.Of(f);

        public static Json ToJson(Vec2 v) => GD.Data.Json.Arr().Add(ToJson(v.X)).Add(ToJson(v.Y));
    }
}
