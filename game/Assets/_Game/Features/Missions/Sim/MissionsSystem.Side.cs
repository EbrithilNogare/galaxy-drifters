using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The bosses the pilot knows to be away, on the player's ship: each lair's id and the second its boss fell (data/lairs.json says for how long), from the save and from the player's own kills. Only the screens read it,
    /// to say why a hunt for that boss has nobody to hunt; whether the boss is there is the lairs' own business.</summary>
    public struct Fallen
    {
        public List<LairDeath> Bosses;

        internal static ulong Hash(ulong h, in Fallen f)
        {
            foreach (var d in f.Bosses) h = SimHash.Mix(SimHash.Text(h, d.Lair), (ulong)d.At);
            return h;
        }

        /// <summary>The second that lair's boss fell; -1: not known to have.</summary>
        public readonly long At(string lair)
        {
            for (int i = 0; Bosses != null && i < Bosses.Count; i++) if (Bosses[i].Lair == lair) return Bosses[i].At;
            return -1;
        }
    }

    /// <summary>The side stories (docs/design/08-progress.md → Side missions): each of their missions that is open (<see cref="MissionsFeature.IsOpen"/>) finishes by itself at its event (a collect by its last hand-in, <see cref="GiveSide"/>),
    /// beside whatever the main mission is, whose progress, teaching chain and place in the list it never touches.</summary>
    public sealed partial class MissionsSystem
    {
        Store<Fallen> fallen;

        void Sides(Simulation sim, int ship, ref Orders o)
        {
            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
                if (!m.Side || !MissionsFeature.IsOpen(missions, o, i) || !Met(sim, ship, m)) continue;
                FinishSide(sim, ship, m, ref o);
                return;   // one a tick: the next of the story is judged by the next tick's events
            }
        }

        /// <summary>A find: the ship is inside its place, and is let in when it asks a quiet one. A hunt: the player beat its lair's boss or destroyed its one enemy, or (of those nobody can kill) one fell apart, in its system in this tick.
        /// A boss beaten before the mission opened does not count: nothing is remembered of it. A collect is never met by itself.</summary>
        bool Met(Simulation sim, int ship, MainMission m)
        {
            if (m.Delivers) return m.Goal.SystemId == system && sim.World.Bodies.Has(ship) && LetsIn(sim, ship, m) && m.Goal.Holds(sim.World.Bodies.Get(ship).Pos);
            if (m.Kind == MainMission.Collect || m.PlaceSystem != system) return false;
            if (m.Drives)
            {
                for (int i = 0; i < sim.Events.Count; i++) if (sim.Events.Items[i].Type == ShipEvents.FellApart) return true;
                return false;
            }
            var said = m.Lair != null ? MissionsFeature.BossBeaten : MissionsFeature.Killed;
            var what = m.Lair ?? m.Kill;
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (e.Entity == ship && e.Type.StartsWith(said, StringComparison.Ordinal) && string.CompareOrdinal(e.Type, said.Length, what, 0, int.MaxValue) == 0) return true;
            }
            return false;
        }

        /// <summary>The pieces handed in for a side collect are its own (<see cref="Orders.Parts"/>), never the main mission's; the last ones finish it.</summary>
        string GiveSide(Simulation sim, int ship, MainMission m, int take, ref Orders o)
        {
            var have = MissionsFeature.ProgressOf(o, m) + take;
            o.Parts.RemoveAll(p => p.Id == m.Id);
            if (have < m.N) o.Parts.Add(new SavedFind(m.Id, have));
            else FinishSide(sim, ship, m, ref o);
            return null;
        }

        /// <summary>Written down, paid and said, like a main one. The HUD that showed it goes on to the story's next mission, else back to the main one or the first contract; the last of a story says the story is done.</summary>
        void FinishSide(Simulation sim, int ship, MainMission done, ref Orders o)
        {
            o.SideDone.Add(done.Id);
            Reward(sim, ship, done, ref o);
            MainMission next = null;
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Side && missions[i].Arc == done.Arc && MissionsFeature.IsOpen(missions, o, i)) { next = missions[i]; break; }
            if (MissionsFeature.SideId(o.Track) == done.Id)
                o.Track = next != null ? MissionsFeature.SideKey(next.Id) : MissionsFeature.Current(missions, o) != null ? MissionsFeature.Main : o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
            if (Whole(o, done.Arc)) sim.Emit(new Event(MissionsFeature.ThreadDoneOf(done.Arc), ship));
            o.Message = null; o.Version++;
        }

        /// <summary>Whether that side story is finished: every mission of it done, and the last of them ends it (<see cref="MainMission.More"/>: it goes on).</summary>
        bool Whole(in Orders o, string story)
        {
            MainMission last = null;
            for (int i = 0; i < missions.Count; i++)
            {
                if (!missions[i].Side || missions[i].Arc != story) continue;
                if (!MissionsFeature.Done(o, missions[i].Id)) return false;
                last = missions[i];
            }
            return last != null && !last.More;
        }

        /// <summary>Says every side story that is done (after a load: a paint won with it arrives in a save that has the story done already).</summary>
        void SayThreads(Simulation sim, int ship, in Orders o)
        {
            for (int i = 0; i < missions.Count; i++)
            {
                if (!missions[i].Side) continue;
                var said = false;
                for (int k = 0; k < i; k++) said |= missions[k].Side && missions[k].Arc == missions[i].Arc;
                if (!said && Whole(o, missions[i].Arc)) sim.Emit(new Event(MissionsFeature.ThreadDoneOf(missions[i].Arc), ship));
            }
        }

        /// <summary>A boss the player beat in this tick is noted, whatever the orders say.</summary>
        void NoteFallen(Simulation sim)
        {
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                if (!e.Type.StartsWith(MissionsFeature.BossBeaten, StringComparison.Ordinal) || !orders.Has(e.Entity)) continue;
                var lair = e.Type.Substring(MissionsFeature.BossBeaten.Length);
                var bosses = fallen.Has(e.Entity) ? fallen.Get(e.Entity).Bosses : new List<LairDeath>();
                bosses.RemoveAll(d => d.Lair == lair);
                bosses.Add(new LairDeath(lair, WallClock.Second(sim)));
                fallen.Set(e.Entity, new Fallen { Bosses = bosses });
            }
        }

        void LoadFallen(Simulation sim, int player, SaveData from)
        {
            if (from.Lairs == null || from.Lairs.Count == 0) return;
            var bosses = new List<LairDeath>();
            foreach (var d in from.Lairs) bosses.Add(new LairDeath(d.Lair, Math.Min(d.At, WallClock.Second(sim))));   // a death in the future: the clock was set back, it counts as one just now, as for his lair
            fallen.Set(player, new Fallen { Bosses = bosses });
        }
    }
}
