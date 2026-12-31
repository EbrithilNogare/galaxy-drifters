using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>The named bounties (docs/design/08-progress.md → Named bounties): lairs with a <see cref="LairPlan.Poster"/>. Who offers them asks <see cref="Bounties"/>; which the player has stands in Core's <see cref="BountyLog"/>.
    /// The ship and its escort are there only while the bounty is taken; beaten, it is written down as won and never comes again. Dropped, they go once they hunt nobody and no player would see it; a ship lost by the player keeps it taken.</summary>
    public sealed partial class LairShips : IBounties
    {
        IReadOnlyList<Bounty> posted;

        public IReadOnlyList<Bounty> Bounties => posted;

        static IReadOnlyList<Bounty> Posted(DataSet data)
        {
            var found = new List<Bounty>();
            foreach (var p in data.Get(LairPlan.Topic()))
                if (p.Poster is { } b) found.Add(new Bounty(p.Id, b.Name, b.Race, b.Level, b.Words, p.System, p.At, p.Radius, p.Boss.Model, p.Lode, p.Antimatter));
            return found;
        }

        /// <summary>Lays out the lair of each bounty of this system that is taken and has none yet (a lair costs an entity: a game without bounties numbers its things as before).</summary>
        void Post()
        {
            for (int p = 0; p < plans.Length; p++)
            {
                if (plans[p].Poster == null || !Wanted(plans[p].Id)) continue;
                var laid = false;
                for (int id = 1; id < world.NextId && !laid; id++) laid = lairs.Has(id) && lairs.Get(id).Plan == p;
                if (!laid) Lay(p);
            }
        }

        /// <summary>A player has taken that bounty and not won it.</summary>
        bool Wanted(string bounty)
        {
            var logs = world.Find<BountyLog>();
            if (logs == null) return false;
            for (int id = 1; logs.Count > 0 && id < world.NextId; id++)
                if (logs.Has(id) && logs.Get(id).Taken.Contains(bounty)) return true;
            return false;
        }

        /// <summary>The player beat it: written down as won. False when the player had not taken it.</summary>
        bool Win(int player, string bounty)
        {
            var logs = world.Find<BountyLog>();
            if (logs == null || !logs.Has(player) || !logs.Get(player).Taken.Remove(bounty)) return false;
            logs.Get(player).Won.Add(bounty);
            return true;
        }

        /// <summary>A bounty that was dropped: its ship and escort are gone.</summary>
        void Leave(ref Lair l)
        {
            world.Destroy(l.Boss);
            l.Boss = 0;
            for (int i = 0; i < l.Escort.Length; i++)
            {
                if (l.Escort[i] != 0 && world.Alive(l.Escort[i])) world.Destroy(l.Escort[i]);
                l.Escort[i] = 0; l.EscortBack[i] = 0;
            }
            l.Alarmed = false;
        }
    }
}
