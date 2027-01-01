using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Garage.Sim;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>What the Garage screen keeps while it is open, across the rebuilds the screen makes of itself (a change of the hangar, a resize makes a new <see cref="GarageScreen"/>): the repairs being played, which classes were lost when it last looked, and the line about the loss
    /// that opened it. All of it is forgotten when the last screen closes, so a screen opened later shows no animation and no old news. A repair is noticed when a class that was lost is owned (the Sim repairs at once); it starts then and runs on the Sim's clock
    /// (<see cref="Simulation.TickRate"/> ticks to the second: a stopped clock stops it), whatever the screen does meanwhile.</summary>
    static class GarageLoss
    {
        static readonly Dictionary<string, float> Repairs = new Dictionary<string, float>();
        static readonly HashSet<string> LostSeen = new HashSet<string>();
        static string noticeClass, notice;
        static int open, noticeVersion;

        /// <summary>A screen was made / went: the last to go clears everything.</summary>
        public static void Opened() => open++;

        public static void Closed()
        {
            if (--open <= 0) Forget();
        }

        public static void Forget()
        {
            Repairs.Clear(); LostSeen.Clear(); noticeClass = notice = null; why = null; open = 0; noticeVersion = 0;
        }

        /// <summary>When the repair of the class began (seconds of the Sim's clock), or -1.</summary>
        public static float StartOf(string id) => Repairs.TryGetValue(id, out var s) ? s : -1f;

        public static bool Repairing(string id) => Repairs.ContainsKey(id);

        public static void Done(string id) => Repairs.Remove(id);

        /// <summary>Why that ship was lost, as long as the line about it is true (<see cref="ShipLoss.Why"/>).</summary>
        static (string who, string how, string tip)? why;
        public static (string who, string how, string tip)? Why(string id, int version) => Shown(id, version) == null ? null : why;

        static readonly List<string> Over = new List<string>();

        /// <summary>Forgets every repair begun <paramref name="seconds"/> or more before <paramref name="now"/>, whichever class the screen shows.</summary>
        public static void Expire(float now, float seconds)
        {
            Over.Clear();
            foreach (var r in Repairs) if (now - r.Value >= seconds) Over.Add(r.Key);
            foreach (var id in Over) Repairs.Remove(id);
        }

        public static string NoticeFor(string id) => id != null && id == noticeClass ? notice : null;

        /// <summary>The line while it is still true: the hangar (its <paramref name="version"/>: every deal changes it) is as the loss left it.</summary>
        public static string Shown(string id, int version) => version == noticeVersion ? NoticeFor(id) : null;

        /// <summary>Looks at the hangar: a class that was lost the last time and is owned now has been repaired; its animation begins at <paramref name="now"/> unless <paramref name="seconds"/> is 0.</summary>
        public static void Track(Hangar g, List<ShipClass> classes, float now, float seconds)
        {
            foreach (var c in classes)
            {
                if (g.HasLost(c.Id)) { LostSeen.Add(c.Id); continue; }
                if (LostSeen.Remove(c.Id) && g.Owns(c.Id) && seconds > 0f) Repairs[c.Id] = now;
            }
        }

        /// <summary>The loss is over (<see cref="ShipLoss.Settled"/>): the Garage opens on the class that was lost, with a line about it, in the game's plain voice. A free ship that is lost comes back by itself, so its line says that.</summary>
        public static void Offer(ViewContext view, LostShip lost)
        {
            var sim = view.Driver.Sim;
            if (sim == null || ScreenRemote.Open == null || !sim.World.Ships.Has(view.Player)) return;
            var hangars = sim.World.Find<Hangar>();
            var ship = Ships.Find(view.Data, lost.Class);
            if (hangars == null || !hangars.Has(view.Player) || ship == null) return;
            var g = hangars.Get(view.Player);
            string line;
            var hold = sim.World.Find<Hold>();   // the loss empties it but for what lay in a vault
            var saved = hold != null && hold.Has(view.Player) ? hold.Get(view.Player).Items.Total : 0;
            if (g.HasLost(lost.Class)) line = "Your " + ship.Name + (saved > 0 ? " was lost. Its vault saved " + saved.ToString(System.Globalization.CultureInfo.InvariantCulture) + " pieces of cargo." : " was lost with its cargo.");
            else if (g.Owns(lost.Class) && sim.World.Ships.Get(view.Player).Class == lost.Class) line = "Your " + ship.Name + " was lost. A new one is ready.";
            else return;   // the Sim says otherwise (a game loaded meanwhile): nothing to tell
            noticeClass = lost.Class; notice = line; noticeVersion = g.Version; why = view.Loss.Why;
            ScreenRemote.Open(GarageView.Screen, -1f, lost.Class);
        }
    }
}
