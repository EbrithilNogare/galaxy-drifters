using System;

namespace GD.Core.Sim
{
    /// <summary>Input into the Sim (from the View, a scenario or a replay), read by the systems in the next tick.
    /// Plain data, so replays can record it. Type names are "feature.verb", e.g. "flight.steer".</summary>
    public readonly struct Command
    {
        public readonly string Type;
        public readonly int Entity;
        public readonly Vec2 Point;

        public Command(string type, int entity, Vec2 point = default) { Type = type; Entity = entity; Point = point; }
        public override string ToString() => $"{Type} #{Entity} {Point}";
    }

    /// <summary>The command types Core knows; features name their own.</summary>
    public static class Commands
    {
        /// <summary>Point to move (docs/design/07-ui-controls.md): <see cref="Command.Point"/> becomes the destination of
        /// <see cref="Command.Entity"/>. The View sends it on a tap, and while a hold moves (at most once per tick), and on release;
        /// the flight feature (Features/Flight) flies the ship there.</summary>
        public const string MoveTo = "move.to";
    }

    /// <summary>Output of the Sim: what happened in the last tick ("ship.destroyed", "cargo.sold"...). Features and the View
    /// react to events, never to each other.</summary>
    public readonly struct Event
    {
        public readonly string Type;
        public readonly int Entity, Other;
        public readonly Vec2 Point;
        public readonly float Value;

        public Event(string type, int entity, int other = 0, Vec2 point = default, float value = 0f)
        {
            Type = type; Entity = entity; Other = other; Point = point; Value = value;
        }
        public override string ToString() => $"{Type} #{Entity} #{Other} {Point} {Value}";
    }

    /// <summary>A list that keeps its array between ticks, so adding and reading allocate nothing once it is big enough.</summary>
    public sealed class Buffer<T>
    {
        T[] items = new T[16];

        public int Count { get; private set; }
        public ReadOnlySpan<T> Items => new ReadOnlySpan<T>(items, 0, Count);

        public void Add(in T item)
        {
            if (Count == items.Length) Array.Resize(ref items, items.Length * 2);
            items[Count++] = item;
        }

        public void Clear()
        {
            Array.Clear(items, 0, Count);
            Count = 0;
        }
    }
}
