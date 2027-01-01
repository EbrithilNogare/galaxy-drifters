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
        /// <summary>True when a system sent it while a tick ran (not the View, a scenario or a replay): it follows from the rules, so a replay
        /// must not send it again. <see cref="Simulation.Send"/> sets it.</summary>
        public readonly bool Internal;

        public Command(string type, int entity, Vec2 point = default, bool isInternal = false) { Type = type; Entity = entity; Point = point; Internal = isInternal; }
        public override string ToString() => $"{Type} #{Entity} {Point}";
    }

    /// <summary>The command types Core knows; features name their own.</summary>
    public static class Commands
    {
        /// <summary>Point to move (docs/design/07-ui-controls.md): <see cref="Command.Point"/> becomes the destination of
        /// <see cref="Command.Entity"/>. The View sends it on a tap, and while a hold moves (at most once per tick), and on release;
        /// the flight feature (Features/Flight) flies the ship there.</summary>
        public const string MoveTo = "move.to";
        /// <summary><see cref="Command.Entity"/> has nowhere to go any more: it brakes and glides out the way it is going. Never "move to where you are" instead: a ship on its way is past
        /// that point a tick later, flies back and turns right round.</summary>
        public const string Stop = "move.stop";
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

        /// <summary>Removes the item at <paramref name="index"/>; the ones after it move up.</summary>
        public void RemoveAt(int index)
        {
            Array.Copy(items, index + 1, items, index, Count - index - 1);
            items[--Count] = default;
        }
    }
}

namespace GD.Core.Sim
{
    /// <summary>Events several features share, so none needs to know the others.</summary>
    public static class ShipEvents
    {
        /// <summary>The player's ship was destroyed (entity = the ship; Combat emits it). Whoever owns a respawn point puts the ship there (Sol), whoever holds its cargo empties it (Mining).</summary>
        public const string Lost = "ship.lost";
        /// <summary>A feature put a ship somewhere by hand (entity = the ship, point = where); Flight forgets where the ship was flying.</summary>
        public const string Placed = "ship.placed";
        /// <summary>Something that is no gun hit the ship (the stray asteroids beyond a system's rim): entity = the ship, point = the unit vector from the ship toward where the hit came from, value = the damage.
        /// Whoever keeps the ship's shield and hull takes it off like any other damage (Combat: shield first, then hull, a ship at zero is lost); the feature that sends it runs before that one in the tick.</summary>
        public const string Struck = "ship.struck";
        /// <summary>Event: a ship came out of a carrier (entity = the new one, other = the carrier, point = where).</summary>
        public const string Budded = "ship.budded";
        /// <summary>An enemy is told to attack (entity = the <see cref="Npc"/>, other = the ship it shall hunt): one of its group hunts already (a boss's lair). Whoever fights (Combat) turns it on that ship as a hit would; the feature that sends it runs
        /// before that one in the tick.</summary>
        public const string Alarm = "npc.alarm";
        /// <summary>A ship that cannot be killed fell apart (entity = it, other = the pickup with what fell off, point = where), and knitted itself together again (entity = it). Neither is a kill: nobody is paid and nothing counts it.</summary>
        public const string FellApart = "ship.apart", Knitted = "ship.knit";
    }
}
