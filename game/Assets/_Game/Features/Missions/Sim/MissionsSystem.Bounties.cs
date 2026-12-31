using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>Named bounties (docs/design/08-progress.md → Named bounties): taken at a station of their race, given back at will, won once. What there is to take is Core's <see cref="Bounties"/> (whoever brings the ships says it),
    /// what the pilot has stands in Core's <see cref="BountyLog"/> on the ship: the ships' feature reads it and moves a beaten one to the won ones, and pays.</summary>
    public sealed partial class MissionsSystem
    {
        Store<BountyLog> logs;

        static Bounty Posted(Simulation sim, string id)
        {
            var all = Bounties.Of(sim);
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i];
            return null;
        }

        bool Has(int ship, string bounty) => logs.Has(ship) && logs.Get(ship).Taken.Contains(bounty);

        string Take(Simulation sim, int ship, string id, ref Orders o)
        {
            var b = Posted(sim, id);
            if (b == null) return "That poster is gone.";
            var world = sim.World;
            var log = logs.Has(ship) ? logs.Get(ship) : new BountyLog { Taken = new List<string>(), Won = new List<string>() };
            if (log.Won.Contains(id)) return b.Name + " is done.";
            if (log.Taken.Contains(id) || log.Taken.Count >= BountiesSave.MaxBounties) return "Already taken.";
            if (!world.Bodies.Has(ship) || !Dock.At(world, world.Bodies.Get(ship).Pos, out var dock) || dock.Race != b.Race) return "Ask at a " + Speech.NameOf(b.Race) + " station.";
            if (Speech.WhyNot(world, ship, dock) is { } why) return why;
            if (Rank.LevelOf(world, ship) < b.Level) return "From level " + MissionsFeature.Num(b.Level) + ".";
            log.Taken.Add(id);
            logs.Set(ship, log);
            if (o.Track == null) o.Track = MissionsFeature.BountyKey(id);
            return null;
        }

        string GiveBack(int ship, string id, ref Orders o)
        {
            if (!logs.Has(ship) || !logs.Get(ship).Taken.Remove(id)) return "No such bounty.";
            Untrack(ref o, id);
            return null;
        }

        /// <summary>The HUD goes on to the main mission, or the first contract, when it showed the bounty that is gone.</summary>
        void Untrack(ref Orders o, string bounty)
        {
            if (MissionsFeature.BountyId(o.Track) != bounty) return;
            o.Track = MissionsFeature.Current(missions, o) != null ? MissionsFeature.Main : o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
        }

        /// <summary>A bounty beaten this tick (the ships' feature runs before) is off the orders.</summary>
        void WonBounties(Simulation sim)
        {
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (!e.Type.StartsWith(MissionsFeature.BossBeaten, StringComparison.Ordinal) || !orders.Has(e.Entity) || !logs.Has(e.Entity)) continue;
                var id = e.Type.Substring(MissionsFeature.BossBeaten.Length);
                if (!logs.Get(e.Entity).Won.Contains(id)) continue;
                ref var o = ref orders.Get(e.Entity);
                Untrack(ref o, id);
                o.Message = null; o.Version++;
            }
        }

        void LoadBounties(int player, SaveData from)
        {
            if (from.Bounties == null || from.Bounties.IsEmpty) return;
            logs.Set(player, new BountyLog { Taken = new List<string>(from.Bounties.Taken), Won = new List<string>(from.Bounties.Won) });
        }
    }
}
