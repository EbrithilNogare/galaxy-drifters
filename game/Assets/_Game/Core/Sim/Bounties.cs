using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A named bounty as a Wanted board says it (docs/design/08-progress.md → Named bounties): one named ship with a few escorts in a normal star system, won once. Which station offers it (<see cref="Race"/>), from which
    /// <see cref="Level"/>, where it flies (<see cref="System"/>, <see cref="At"/>), what it pays and the race's own <see cref="Words"/>; <see cref="Model"/> is the ship's picture. A bounty is not a boss.</summary>
    public sealed class Bounty
    {
        public readonly string Id, Name, Race, Words, System, Model;
        public readonly int Level, Lode, Antimatter;
        public readonly Vec2 At;
        public readonly float Radius;

        public Bounty(string id, string name, string race, int level, string words, string system, Vec2 at, float radius, string model, int lode, int antimatter)
        {
            Id = id; Name = name; Race = race; Level = level; Words = words; System = system; At = at; Radius = radius; Model = model; Lode = lode; Antimatter = antimatter;
        }
    }

    /// <summary>The system that knows the bounties (whoever brings their ships): the features that offer and show them ask it, and neither knows the other.</summary>
    public interface IBounties
    {
        /// <summary>Every bounty of the game, of every star system, in the order of the data.</summary>
        IReadOnlyList<Bounty> Bounties { get; }
    }

    /// <summary>The bounties of the player, on the player's ship: the ones taken and not yet won, and the ones won (ids; one this version does not know stays, and is saved again). Whoever takes them writes <see cref="Taken"/>,
    /// whoever brings the ship moves a beaten one to <see cref="Won"/>.</summary>
    public struct BountyLog
    {
        public List<string> Taken, Won;

        public static ulong Hash(ulong h, in BountyLog l)
        {
            foreach (var id in l.Taken) h = SimHash.Text(h, id);
            h = SimHash.Mix(h, (ulong)(uint)l.Taken.Count);
            foreach (var id in l.Won) h = SimHash.Text(h, id);
            return h;
        }

        public static void State(in BountyLog l, Json e) => e.Add("bounties", Json.Obj().Add("taken", Json.Of(l.Taken.Count)).Add("won", Json.Of(l.Won.Count)));
    }

    /// <summary>The questions about bounties more than one feature asks.</summary>
    public static class Bounties
    {
        /// <summary>Every bounty of the game; none in a Sim without a feature that brings them.</summary>
        public static IReadOnlyList<Bounty> Of(Simulation sim)
        {
            if (sim != null)
                for (int i = 0; i < sim.Systems.Length; i++)
                    if (sim.Systems[i] is IBounties b) return b.Bounties;
            return Array.Empty<Bounty>();
        }

        /// <summary>The ones the ship has taken and not won, as the game knows them (none: an empty list).</summary>
        public static IReadOnlyList<Bounty> Taken(Simulation sim, int ship)
        {
            var logs = sim?.World.Find<BountyLog>();
            if (logs == null || !logs.Has(ship) || logs.Get(ship).Taken.Count == 0) return Array.Empty<Bounty>();
            var log = logs.Get(ship);
            var found = new List<Bounty>();
            var all = Of(sim);
            foreach (var id in log.Taken)
                for (int i = 0; i < all.Count; i++)
                    if (all[i].Id == id) found.Add(all[i]);
            return found;
        }
    }
}
