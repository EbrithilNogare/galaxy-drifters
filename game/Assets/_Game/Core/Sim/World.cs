using System;
using System.Collections.Generic;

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

    /// <summary>The things of the game: an entity is a number (never 0, never reused), and its data sits in stores, one per
    /// component type. Core owns <see cref="Bodies"/>; a feature makes its own stores with <see cref="AddStore{T}"/>.</summary>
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

        public World() { Bodies = AddStore<Body>(); }

        public Store<T> AddStore<T>() where T : struct
        {
            var store = new Store<T>();
            stores.Add(store);
            return store;
        }

        public int Create() => CreateAt(NextId);

        public bool Alive(int id) => id > 0 && id < NextId && id < alive.Length && alive[id];

        public void Destroy(int id)
        {
            if (!Alive(id)) return;
            alive[id] = false;
            foreach (var store in stores) store.Remove(id);
        }

        /// <summary>Recreates an entity under its old number (loading a save).</summary>
        internal int CreateAt(int id)
        {
            if (id < 1 || id >= MaxIds) throw new InvalidOperationException($"entity number {id} is outside 1 to {MaxIds - 1}");
            if (id < NextId && alive[id]) throw new InvalidOperationException($"entity {id} exists already");
            if (id >= alive.Length) Array.Resize(ref alive, Math.Max(alive.Length * 2, id + 1));
            alive[id] = true;
            if (id >= NextId) NextId = id + 1;
            return id;
        }

        /// <summary>Moves the next number on, so numbers of entities that died before a save are not given out again.</summary>
        internal void SkipTo(int nextId) => NextId = Math.Max(NextId, Math.Min(nextId, MaxIds));
    }

    interface IStore
    {
        void Remove(int id);
    }

    /// <summary>One component per entity, kept in an array by entity number: no allocation while playing, only when it grows.</summary>
    public sealed class Store<T> : IStore where T : struct
    {
        T[] items = new T[64];
        bool[] has = new bool[64];

        public bool Has(int id) => id > 0 && id < has.Length && has[id];

        /// <summary>The component by reference, to change it in place. The entity must have one.</summary>
        public ref T Get(int id)
        {
            if (!Has(id)) throw new KeyNotFoundException($"entity {id} has no component in this store");
            return ref items[id];
        }

        public void Set(int id, in T value)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            if (id >= items.Length)
            {
                int size = Math.Max(items.Length * 2, id + 1);
                Array.Resize(ref items, size);
                Array.Resize(ref has, size);
            }
            items[id] = value;
            has[id] = true;
        }

        public void Remove(int id)
        {
            if (!Has(id)) return;
            has[id] = false;
            items[id] = default;
        }
    }
}
