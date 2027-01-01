using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>Missions' View (task missions-slice; design: the "20 UI directions" page, 01 Dispatch Console without its right column, the Contracts tab as 08 Contract Exchange): the Missions screen,
    /// the lines under the HUD's status block that show the tracked order, and the dot on the Missions button while something can be handed in (or loaded) here; while the parts of a delivery are aboard the Map marks their place (<see cref="MapKind.Goal"/>). It only turns presses into the feature's commands.</summary>
    public static class MissionsView
    {
        public const string Screen = "Missions";
        static readonly string[] Compass = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };   // made once: the HUD line asks every frame

        public static void Start(ViewContext view)
        {
            var full = new Vector2(float.PositiveInfinity, float.PositiveInfinity);   // as high as the screen; the lists then take only what they need (ScreenPanel)
            view.Hud.Half(Screen);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<MissionsScreen>().Init(view, big), _ => full);
            view.Hud.About(Screen, "orders");
            var missions = view.Data.Get(MainMission.Topic());   // read once: the HUD asks every frame
            var lines = new List<string>();   // read top down: the first reader fills it for the ones under it
            view.Hud.Line((sim, player) => { Tracked(view, missions, sim, player, lines); return lines.Count > 0 ? lines[0] : ""; });
            for (var g = 1; g <= Goals; g++) { var at = g; view.Hud.Line((sim, player) => at < lines.Count ? lines[at] : "", true); }
            view.Hud.Map((sim, player, into) => GoalMark(view, missions, sim, player, into));
            view.Hud.Flags((sim, player, into) => Flags(view, sim, player, into));
            Comms.Start(view);
            TrailView.Start(view);
            LightsLine.Start(view);
            SoundPlace.Start(view);
            view.Hud.Unlocks((sim, player, into) => Unlocks(view, missions, sim, player, into));
            view.Hud.Wants = (sim, player, into) => Wants(view, missions, sim, player, into);
            var dot = false;   // the HUD asks every frame, and the answer walks every order: it is asked anew ten times a second (edit mode has no clock: every time)
            var due = 0f;
            Simulation asked = null;
            view.Hud.Badge(Screen, (sim, player) =>
            {
                if (sim != asked || !Application.isPlaying || Time.unscaledTime >= due) { dot = CanGiveAny(view, sim, player); asked = sim; due = Time.unscaledTime + DotSeconds; }
                return dot;
            });
        }

        const float DotSeconds = .1f;

        /// <summary>The technologies that ask a level (0: none asked, not listed); one a secret mission gives is ??? until the pilot owns it, as on this screen.</summary>
        static void Unlocks(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<Unlock> into)
        {
            Of(sim, player, out var o);
            foreach (var t in view.Data.Get(Technology.Topic()))
            {
                if (t.Level < 1) continue;
                var secret = false;
                foreach (var m in missions) secret |= m.Secret && m.Gives == t.Id;
                into.Add(new Unlock(t.Level, Screen, secret && !MissionsFeature.Owns(missions, o, t.Id) ? "Technology ???" : t.Name));
            }
        }

        static bool Of(Simulation sim, int player, out Orders o)
        {
            var store = sim?.World.Find<Orders>();
            if (store == null || !store.Has(player)) { o = default; return false; }
            o = store.Get(player);
            return true;
        }

        /// <summary>The tracked order under the HUD's status block (decisions 2026-12-23): its name, then a short line per goal, a count first: "Copper from the Narrows", "125/200 Copper", and once all of it is picked up
        /// "0/200 to Earth Station". The open step of the teaching chain comes before whatever is tracked (decisions 2026-12-18); a step without a check ("rest") leaves the lines to the tracked order. Where to fly for it
        /// is on the Missions screen and the Map. Empty when nothing is tracked; at most <see cref="Goals"/> goals.</summary>
        internal static void Tracked(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<string> into)
        {
            into.Clear();
            if (!Of(sim, player, out var o)) return;
            var step = MissionsFeature.OpenStep(missions, o);
            if (step != null && step.Check != MissionStep.None)
            {
                into.Add(step.Do);
                if (step.Check == MissionStep.Hold) into.Add(Count(Mathf.Min(Hold.Count(sim.World, player, step.Resource), step.N), step.N, Name(view, step.Resource)));
                return;
            }
            if (o.Track == null) return;
            if (MissionsFeature.BountyId(o.Track) is { } wanted)
            {
                foreach (var b in Bounties.Taken(sim, player))
                {
                    if (b.Id != wanted) continue;
                    into.Add("Bounty");
                    Joined("Destroy " + b.Name, "in " + SystemCalled(view, b.System));
                }
                return;
            }
            var main = MissionsFeature.Current(missions, o);
            var orders = o;
            if (MissionsFeature.Story(missions, o, o.Track) is { } story)
            {
                var progress = MissionsFeature.ProgressOf(o, story);
                into.Add(story.Name);
                if (story.Kind == MainMission.Escape) into.Add(progress == 0 ? "0/1 Wake a pack" : "1/1 Get away");
                else if (story.Aimed) into.Add(story.Count(progress, null));
                else if (story.Counts) into.Add(Count(progress, story.N, story.Kind == MainMission.Sell ? Name(view, story.Resource) + " sold" : story.Drives ? story.Prey + " driven off" : MainMission.Foe));
                else if (story.Loads) into.Add(progress < 1 ? "Load " + story.Cargo : "Carry " + story.Cargo + " to " + story.Goal.Who);
                else if (story.Unseen > 0f)
                {
                    into.Add(progress == 0 ? "Fly to the first mark" : Count(progress, story.N, "marks"));
                    if (progress > 0) into.Add("Stay unseen");
                }
                else if (story.Delivers) into.Add(story.Marks.Length > 0 ? Count(progress, story.N, "marks") : "Fly to " + story.Goal.Who);
                else Collecting(story.Resource, story.N, story.N - progress, story.Station);
                return;
            }
            if (!int.TryParse(o.Track.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return;
            var j = o.Active[i];
            var tuning = ContractTuning.Of(view.Data);
            into.Add("Contract");
            if (j.Hunts)
            {
                if (j.Left <= 0) { into.Add("Report to " + tuning.From); return; }
                Joined(Count(j.Done, j.N, MissionsFeature.FoeName(tuning, j)), "in " + MissionsFeature.FoePlace(tuning, j));
                return;
            }
            if (!j.Delivers) { Collecting(j.Resource, j.N, j.Left, tuning.From); return; }
            into.Add(Count(j.Aboard ? j.N : 0, j.N, Name(view, j.Resource) + " loaded"));
            if (j.Aboard) into.Add(Count(0, j.N, "to " + tuning.Deliver?.Route(j.To)?.Name));

            void Joined(string what, string where)   // one line when it can be read at a glance, else two
            {
                if (what.Length + 1 + where.Length <= Glance) into.Add(what + " " + where);
                else { into.Add(what); into.Add(where); }
            }

            void Collecting(string resource, int n, int left, string station)
            {
                var picked = Mathf.Min(Picked(sim, player, missions, main, orders, orders.Track), n);
                into.Add(Count(picked, n, Name(view, resource)));
                if (picked >= n) into.Add(Count(n - left, n, "to " + station));   // all of it is aboard or handed in: where it goes
            }
        }

        /// <summary>A star system as a sentence calls it: "the Burn", "Tessar".</summary>
        internal static string SystemCalled(ViewContext view, string system)
        {
            var name = ContractTuning.Of(view.Data).OresOf(system)?.Name ?? system;
            return name.StartsWith("The ", System.StringComparison.Ordinal) ? "the " + name.Substring(4) : name;
        }

        /// <summary>The most lines for goals under the tracked order's name, and the letters a line may have to be read at a glance.</summary>
        const int Goals = 2, Glance = 34;

        static string Count(int have, int of, string what) => have + "/" + of + " " + what;

        static string Name(ViewContext view, string resource) => Resource.Find(view.Data, resource).Name;

        /// <summary>Where a Collect contract's ore is (<see cref="MissionsSystem.Source"/>), seen from the system the ship is in.</summary>
        internal static SystemOres Source(ViewContext view, IReadOnlyList<MainMission> missions, in Orders o, string ore) =>
            MissionsSystem.Source(ContractTuning.Of(view.Data), missions, o, StartKit.Of(view.Data).SystemId, view.Hud.Here?.Id, ore);

        /// <summary>What the collect orders want, for the cargo window: the tracked one first, then the main mission and the contracts.</summary>
        static void Wants(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<CargoWant> into)
        {
            if (!Of(sim, player, out var o)) return;
            var main = MissionsFeature.Current(missions, o);
            if (main != null && main.Kind == MainMission.Collect) into.Add(new CargoWant(main.Resource, MissionsFeature.Main, Picked(sim, player, missions, main, o, MissionsFeature.Main), main.N));
            for (int i = 0; i < missions.Count; i++)
            {
                if (missions[i].Kind != MainMission.Collect || !MissionsFeature.IsOpen(missions, o, i)) continue;
                var key = MissionsFeature.SideKey(missions[i].Id);
                into.Insert(key == o.Track ? 0 : into.Count, new CargoWant(missions[i].Resource, key, Picked(sim, player, missions, main, o, key), missions[i].N));
            }
            for (int i = 0; i < o.Active.Count; i++)
            {
                var j = o.Active[i];
                if (j.Delivers || j.Hunts) continue;
                var key = MissionsFeature.Contract(i);
                into.Insert(key == o.Track ? 0 : into.Count, new CargoWant(j.Resource, key, Picked(sim, player, missions, main, o, key), j.N));
            }
        }

        internal static int Picked(Simulation sim, int player, IReadOnlyList<MainMission> missions, MainMission main, in Orders o, string order) => PickedUp.Of(main, o, order, res => Held.Count(sim.World, player, res), missions);

        /// <summary>The system Earth Station is in: where a contract is handed in and a delivery is loaded (the system a new game starts in).</summary>
        internal static string Home(ViewContext view) => StartKit.Of(view.Data).SystemId;

        /// <summary>Where the ship is and what it has, for the way of an order (<see cref="TableStops"/>).</summary>
        internal static Bearings Ship(ViewContext view, Simulation sim, int player) => new Bearings(Home(view), view.Hud.Here?.Id, res => Held.Count(sim.World, player, res), Hold.IsFull(sim.World, player), Bounties.Taken(sim, player));

        /// <summary>The Universe map's flags: where the open step of each order is (<see cref="OrderFlags"/>).</summary>
        internal static void Flags(ViewContext view, Simulation sim, int player, List<OrderFlag> into)
        {
            if (!Of(sim, player, out var o)) return;
            OrderFlags.Of(view.Data, o, Ship(view, sim, player), into);
        }

        /// <summary>Whether the system the player is in is the delivery's (the map's sketch knows; with none the place is taken as here).</summary>
        internal static bool InSystem(ViewContext view, MainMission m) => view.Hud.Here == null || view.Hud.Here.Id == m.Goal.SystemId;

        /// <summary>How far the place is and which way, short: "380 cells N" (the map is north up). The distance is to the edge of the place, in tens (fives under a hundred), so it does not flicker.</summary>
        internal static string Away(Vec2 from, Destination to)
        {
            var off = to.At - from;
            var d = Mathf.Max(0f, off.Length - to.Radius);
            var step = d < 100f ? 5 : 10;
            var cells = Mathf.Max(step, Mathf.RoundToInt(d / step) * step);
            var angle = Mathf.Atan2(off.Y, off.X) * Mathf.Rad2Deg;
            return cells + "\u00A0cells\u00A0" + Compass[Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) % 8];
        }

        /// <summary>The Map's marks of the places in the player's system (a <see cref="MapKind.Goal"/>, named after who waits there): the main mission's (a delivery's while the parts are aboard) and every open side one's, tracked or not; and where each bounty of this system flies.</summary>
        static void GoalMark(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<MapMark> into)
        {
            if (!Of(sim, player, out var o)) return;
            foreach (var b in Bounties.Taken(sim, player))
                if (b.System == view.Hud.Here?.Id) into.Add(new MapMark { Pos = b.At, Radius = b.Radius, Kind = MapKind.Goal, Name = b.Name });
            for (var i = 0; i < missions.Count; i++)
                if (missions[i].Goal != null && MissionsFeature.IsOpen(missions, o, i) && InSystem(view, missions[i])) into.Add(new MapMark { Pos = missions[i].Goal.At, Radius = missions[i].Goal.Radius, Kind = MapKind.Goal, Name = missions[i].Goal.Who });
            var m = MissionsFeature.Current(missions, o);
            if (m == null || !(m.Delivers || m.Lair != null || m.Drives) || (m.Loads && o.Progress < 1) || !InSystem(view, m)) return;
            into.Add(new MapMark { Pos = m.To(o.Progress).At, Radius = m.Goal.Radius, Kind = MapKind.Goal, Name = m.Goal.Who });
        }

        /// <summary>True when the ship is over a station where an order it holds cargo for can be handed in (or parts can be loaded).</summary>
        static bool CanGiveAny(ViewContext view, Simulation sim, int player)
        {
            if (!Of(sim, player, out var o)) return false;
            if (CanGive(view, sim, player, o, MissionsFeature.Main)) return true;
            var missions = view.Data.Get(MainMission.Topic());
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Kind == MainMission.Collect && MissionsFeature.IsOpen(missions, o, i) && CanGive(view, sim, player, o, MissionsFeature.SideKey(missions[i].Id))) return true;
            for (int i = 0; i < o.Active.Count; i++) if (CanGive(view, sim, player, o, MissionsFeature.Contract(i))) return true;
            return false;
        }

        /// <summary>The station an order is handed in at, its resource and how many are still wanted; false when there is no such order.</summary>
        internal static bool Want(ViewContext view, in Orders o, string order, out string station, out string resource, out int left)
        {
            var hand = Ask(view, null, 0, o, order);
            station = hand.Station; resource = hand.Resource; left = hand.Left;
            return hand.Exists;
        }

        /// <summary>Whether the Sim would take a hand-in now (<see cref="HandIn.Of"/>).</summary>
        internal static bool CanGive(ViewContext view, Simulation sim, int player, in Orders o, string order) => Ask(view, sim.World, player, o, order).Ok;

        /// <summary>Whether the key of the order answers a press: also when only the room in the hold is missing, because the press then says how much.</summary>
        internal static bool Answers(ViewContext view, Simulation sim, int player, in Orders o, string order) => Ask(view, sim.World, player, o, order).Refusal is HandInRefusal.None or HandInRefusal.NoRoom;

        static HandIn Ask(ViewContext view, World world, int player, in Orders o, string order) =>
            HandIn.Of(world, ContractTuning.Of(view.Data), view.Data.Get(MainMission.Topic()), view.Hud.Here?.Id, player, order, o);

        /// <summary>Where the dock of a station is (for Set course); false when the system has none of that name.</summary>
        internal static bool DockOf(World world, string station, out Vec2 pos)
        {
            for (int id = 1; id < world.NextId; id++)
                if (world.Docks.Has(id) && world.Bodies.Has(id) && world.Docks.Get(id).Name == station) { pos = world.Bodies.Get(id).Pos; return true; }
            pos = default;
            return false;
        }
    }
}
