using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.DevTools.Bot
{
    public sealed partial class AiPlayer
    {
        /// <summary>Clicks the next rocks: from where the ship is, the nearest, then the nearest to that one, until the hold would be full or the queue is. A human clicks the best next rock; the bot, (1 - skill) of the time,
        /// starts with the second or third nearest.</summary>
        void Mine()
        {
            var away = AwayNow();
            var only = away != null && away.System == galaxy.Here && Missing(away) > 0 ? away.Resource : null;   // in the mission's system: its ore alone
            var pool = new List<Thing>();
            foreach (var r in v.Rocks) if (r.Amount > 0 && !v.Queued.Contains(r.Id) && (only == null || r.Kind == only)) pool.Add(r);
            if (pool.Count == 0) { readyAt = waitUntil = Now + Simulation.TickRate; return; }   // wait for the field to grow back
            var from = v.Pos;
            var space = v.CargoMax - v.CargoUsed;
            int taken = 0, clicks = 0;
            var first = rng.NextFloat() >= skill && pool.Count > 1;
            while (pool.Count > 0 && clicks < 1 && taken < space)
            {
                pool.Sort((a, b) => (a.Pos - from).Length.CompareTo((b.Pos - from).Length));
                var pick = clicks == 0 && first ? 1 + rng.Next(Math.Min(3, pool.Count - 1)) : 0;
                var rock = pool[pick];
                pool.RemoveAt(pick);
                Send(Pickups.Take, rock.Id);
                gaps += (rock.Pos - from).Length; clicked++;
                taken += rock.Amount; clicks++; from = rock.Pos;
            }
            Begin(Mode.Mining);
            Ui(clicks);
        }
    }
}
