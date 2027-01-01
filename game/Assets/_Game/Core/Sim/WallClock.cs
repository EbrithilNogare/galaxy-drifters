using System;
using System.Globalization;

namespace GD.Core.Sim
{
    /// <summary>The wall time a game knows, on the player's ship: how far its clock is ahead of its ticks (in ticks). Only there once somebody said the time, so a game that was never told hashes as before.</summary>
    public struct WallTime
    {
        public long Ahead;

        internal static ulong Hash(ulong h, in WallTime t) => SimHash.Mix(h, (ulong)t.Ahead);
    }

    /// <summary>Real time for the rules that run on it (a boss is back after an hour, played or not). The Sim reads no clock: the load says the time (unix seconds), then the App says it by a command (<see cref="At"/>) whenever the game's own ticks have
    /// fallen behind it (a hidden tab, a sleeping phone), so a replay and a scenario hold it. Between two commands the ticks carry it on. A game that was never told counts from second 0 at its start.</summary>
    public sealed class WallClock : ISystem, IHasStores, ISaves
    {
        /// <summary>It is that second now: type <c>clock.now:&lt;unix second&gt;</c> (use <see cref="At"/>). Entity = the player's ship.</summary>
        public const string Now = "clock.now";
        const string Prefix = Now + ":";
        const long Most = 99_999_999_999;

        Store<WallTime> times;

        public static string At(long unixSecond) => Prefix + unixSecond.ToString(CultureInfo.InvariantCulture);

        /// <summary>The time now, in ticks since 1970.</summary>
        public static long Ticks(Simulation sim) => Told(sim, out var ahead) ? ahead + sim.Tick : sim.Tick;

        /// <summary>How far the time is ahead of the ticks (<see cref="WallTime.Ahead"/>); false while nobody has said the time. It grows when the game fell behind the time it was told (a hidden tab): a rule that runs in real time catches up by that.</summary>
        public static bool Told(Simulation sim, out long ahead)
        {
            var world = sim.World;
            var store = world.Find<WallTime>();
            for (int id = 1; store != null && store.Count > 0 && id < world.NextId; id++)
                if (store.Has(id)) { ahead = store.Get(id).Ahead; return true; }
            ahead = 0;
            return false;
        }

        /// <summary>The time now as a unix second, a begun second counted whole.</summary>
        public static long Second(Simulation sim) => (Ticks(sim) + Simulation.TickRate - 1) / Simulation.TickRate;

        public void AddStores(World world)
        {
            if (times != null) throw new InvalidOperationException("this WallClock already belongs to a Simulation: make one per Simulation");
            times = world.AddStore<WallTime>(WallTime.Hash);
        }

        public void Tick(Simulation sim)
        {
            foreach (var c in sim.Commands)
                if (c.Type.StartsWith(Prefix, StringComparison.Ordinal) && sim.World.Ships.Has(c.Entity)
                    && long.TryParse(c.Type.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var second) && second <= Most) Say(sim, c.Entity, second);
        }

        void Say(Simulation sim, int player, long second) => times.Set(player, new WallTime { Ahead = second * Simulation.TickRate - sim.Tick });

        public void Save(Simulation sim, int player, SaveData into, long unixNow) { }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            if (unixNow > 0 && unixNow <= Most) Say(sim, player, unixNow);
        }
    }
}
