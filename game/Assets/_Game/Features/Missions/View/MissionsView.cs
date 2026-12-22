using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>Missions' View (task missions-slice; design: the "20 UI directions" page, 01 Dispatch Console without its right column, the Contracts tab as 08 Contract Exchange): the Missions screen,
    /// the line under the HUD's status block that shows the tracked order, and the dot on the Missions button while something can be handed in (or loaded) here; while the parts of a delivery are aboard the Map marks their place (<see cref="MapKind.Goal"/>). It only turns presses into the feature's commands.</summary>
    public static class MissionsView
    {
        public const string Screen = "Missions";
        static readonly string[] Compass = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };   // made once: the HUD line asks every frame

        public static void Start(ViewContext view)
        {
            var full = new Vector2(float.PositiveInfinity, float.PositiveInfinity);   // the whole panel; the lists then take only what they need (ScreenPanel)
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<MissionsScreen>().Init(view, big), _ => full);
            var missions = view.Data.Get(MainMission.Topic());   // read once: the HUD asks every frame
            view.Hud.Line((sim, player) => Tracked(view, missions, sim, player));
            view.Hud.Map((sim, player, into) => GoalMark(view, missions, sim, player, into));
            view.Hud.Flags((sim, player, into) => Flags(view, sim, player, into));
            Comms.Start(view);
            view.Hud.Unlocks((sim, player, into) => Unlocks(view, missions, sim, player, into));
            view.Hud.Wants = (sim, player, into) => Wants(view, missions, sim, player, into);
            view.Hud.Badge(Screen, (sim, player) => CanGiveAny(view, sim, player));
        }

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

        /// <summary>The HUD line: the open step of the teaching chain whatever is tracked (decisions 2026-12-18): its words and, for a step that counts the hold, the count ("Mine 40 Iron in the belt 12/40");
        /// a step without a check ("rest") leaves the line to the tracked order: "Night shift: pick up 50/115 Iron"; empty when nothing is tracked.</summary>
        static string Tracked(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player)
        {
            var line = TrackedText(view, missions, sim, player);
            return line.Length == 0 ? line : line + Way(view, missions, sim, player);
        }

        /// <summary>When the tracked order's open step is in another system, the way there: " - 4 jumps, 4 cells" (and ", have 1" while the store holds fewer cells than that); nothing when it is here or there is no way.</summary>
        internal static string Way(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player)
        {
            if (view.Hud.JumpsTo == null || !Of(sim, player, out var o)) return "";
            var m = o.Track == null || o.Track == MissionsFeature.Main ? MissionsFeature.Current(missions, o) : null;
            var system = m != null ? OrderFlags.Where(m, o, Home(view), res => Hold.Count(sim.World, player, res)) : o.Track != null ? ContractWhere(view, o) : null;
            var jumps = system == null ? 0 : view.Hud.JumpsTo(system);
            if (jumps < 1) return "";
            if (Perks.Has(sim.World, player, BigPerk.FreeJumps)) return " - " + jumps + (jumps == 1 ? " jump" : " jumps");
            var words = " - " + jumps + (jumps == 1 ? " jump, 1 cell" : " jumps, " + jumps + " cells");
            var cells = sim.World.Find<Cells>();
            return cells != null && cells.Has(player) && cells.Get(player).Count < jumps ? words + ", have " + cells.Get(player).Count : words;
        }

        /// <summary>The system of the tracked contract's open step: the exchange's, or for a delivery with its goods aboard the destination.</summary>
        static string ContractWhere(ViewContext view, in Orders o) =>
            o.Track.Length > 1 && int.TryParse(o.Track.Substring(1), out var i) && i >= 0 && i < o.Active.Count ? OrderFlags.Where(o.Active[i], Home(view)) : Home(view);

        static string TrackedText(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player)
        {
            if (!Of(sim, player, out var o)) return "";
            var step = MissionsFeature.OpenStep(missions, o);
            if (step != null && step.Check != MissionStep.None)
            {
                if (step.Check != MissionStep.Hold) return step.Do;
                return step.Do + " " + Mathf.Min(Hold.Count(sim.World, player, step.Resource), step.N) + "/" + step.N;
            }
            if (o.Track == null) return "";
            if (o.Track == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(missions, o);
                if (m != null && m.Delivers) return m.Name + ": " + Next(view, sim, player, m, o);
                if (m != null && m.Hunts) return m.Name + ": " + Hunt(view, m, o);
                return m == null ? "" : m.Name + ": " + Collecting(view, sim, player, m, o, MissionsFeature.Main, m.Resource, m.N, m.N - o.Progress, m.Station) + Mine(view, sim, player, m, o);
            }
            if (!int.TryParse(o.Track.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return "";
            var j = o.Active[i];
            if (j.Delivers)
            {
                var t = ContractTuning.Of(view.Data);
                var goods = j.N + " " + Resource.Find(view.Data, j.Resource).Name;
                return j.Aboard ? "Contract  carry " + goods + " to " + t.Deliver?.Route(j.To)?.Name : "Contract  load " + goods + " at " + t.From;
            }
            return "Contract: " + Collecting(view, sim, player, MissionsFeature.Current(missions, o), o, o.Track, j.Resource, j.N, j.Left, ContractTuning.Of(view.Data).From);
        }

        /// <summary>The open half of a collect order in words: "pick up 5/200 Copper" until all of it is aboard or handed in, then "bring 200 Copper to Earth Station".</summary>
        static string Collecting(ViewContext view, Simulation sim, int player, MainMission main, in Orders o, string order, string resource, int n, int left, string station)
        {
            var picked = Picked(sim, player, main, o, order);
            var name = Resource.Find(view.Data, resource).Name;
            return picked < n ? "pick up " + picked + "/" + n + " " + name : "bring " + left + " " + name + " to " + station;
        }

        /// <summary>What the collect orders want, for the cargo window: the tracked one first, then the main mission and the contracts.</summary>
        static void Wants(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<CargoWant> into)
        {
            if (!Of(sim, player, out var o)) return;
            var main = MissionsFeature.Current(missions, o);
            if (main != null && main.Kind == MainMission.Collect) into.Add(new CargoWant(main.Resource, MissionsFeature.Main, Picked(sim, player, main, o, MissionsFeature.Main), main.N));
            for (int i = 0; i < o.Active.Count; i++)
            {
                var j = o.Active[i];
                if (j.Delivers) continue;
                var key = MissionsFeature.Contract(i);
                into.Insert(key == o.Track ? 0 : into.Count, new CargoWant(j.Resource, key, Picked(sim, player, main, o, key), j.N));
            }
        }

        internal static int Picked(Simulation sim, int player, MainMission main, in Orders o, string order) => PickedUp.Of(main, o, order, res => Hold.Count(sim.World, player, res));

        /// <summary>Where a collect mission's resource is when the hold has not enough of it and the ship is not there: ", mine it in The Narrows"; otherwise nothing.</summary>
        internal static string Mine(ViewContext view, Simulation sim, int player, MainMission m, in Orders o)
        {
            if (m.PlaceSystem == null || (view.Hud.Here != null && view.Hud.Here.Id == m.PlaceSystem) || Hold.Count(sim.World, player, m.Resource) >= m.N - o.Progress) return "";
            return ", mine it in " + m.PlaceWhere;
        }

        /// <summary>The system Earth Station is in: where a contract is handed in and a delivery is loaded (the system a new game starts in).</summary>
        internal static string Home(ViewContext view) => StartKit.Of(view.Data).SystemId;

        /// <summary>The Galaxy map's flags: where the open step of each order is (<see cref="OrderFlags"/>).</summary>
        internal static void Flags(ViewContext view, Simulation sim, int player, List<OrderFlag> into)
        {
            if (!Of(sim, player, out var o)) return;
            OrderFlags.Of(view.Data, Home(view), o, res => Hold.Count(sim.World, player, res), into);
        }

        /// <summary>A hunt in words for the HUD: "destroy 5 Wakeful in The Sieve (2/5)" there; elsewhere the way is added: "destroy 5 Wakeful (2/5), go to The Sieve".</summary>
        internal static string Hunt(ViewContext view, MainMission m, in Orders o)
        {
            var count = " (" + o.Progress + "/" + m.N + ")";
            return view.Hud.Here == null || view.Hud.Here.Id == m.PlaceSystem ? m.Objective() + " in " + m.PlaceWhere + count : m.Objective() + count + ", go to " + m.PlaceWhere;
        }

        /// <summary>What to do next for a delivery, in words for the HUD: load at the station, then carry it to the place with the way there ("carry the parts to the miners, 380 cells N"), or, in another system, which one.</summary>
        internal static string Next(ViewContext view, Simulation sim, int player, MainMission m, in Orders o)
        {
            if (m.Loads && o.Progress < 1) return "load " + m.Cargo + " at " + m.Station;
            var words = m.Loads ? "carry " + m.Cargo + " to " + m.Goal.Who : "fly to " + m.Goal.Who;
            if (!InSystem(view, m)) return words + " in " + m.Goal.Where;
            return sim.World.Bodies.Has(player) ? words + ", " + Away(sim.World.Bodies.Get(player).Pos, m.Goal) : words;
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
            return cells + " cells " + Compass[Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) % 8];
        }

        /// <summary>The Map's mark of the place while the parts are aboard and the player is in its system (a <see cref="MapKind.Goal"/>, named after who waits there).</summary>
        static void GoalMark(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player, List<MapMark> into)
        {
            if (!Of(sim, player, out var o)) return;
            var m = MissionsFeature.Current(missions, o);
            if (m == null || !m.Delivers || (m.Loads && o.Progress < 1) || !InSystem(view, m)) return;
            into.Add(new MapMark { Pos = m.Goal.At, Radius = m.Goal.Radius, Kind = MapKind.Goal, Name = m.Goal.Who });
        }

        /// <summary>True when the ship is over a station where an order it holds cargo for can be handed in (or parts can be loaded).</summary>
        static bool CanGiveAny(ViewContext view, Simulation sim, int player)
        {
            if (!Of(sim, player, out var o)) return false;
            if (CanGive(view, sim, player, o, MissionsFeature.Main)) return true;
            for (int i = 0; i < o.Active.Count; i++) if (CanGive(view, sim, player, o, MissionsFeature.Contract(i))) return true;
            return false;
        }

        /// <summary>The station an order is handed in at, its resource and how many are still wanted; false when there is no such order.</summary>
        internal static bool Want(ViewContext view, in Orders o, string order, out string station, out string resource, out int left)
        {
            station = resource = null; left = 0;
            if (order == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(view.Data, o);
                if (m == null) return false;
                station = m.Station; resource = m.Resource; left = m.N - o.Progress;   // a delivery has no resource: left is 1 until the parts are aboard
                return true;
            }
            if (!int.TryParse(order.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return false;
            var t = ContractTuning.Of(view.Data);
            station = t.From; resource = o.Active[i].Resource; left = o.Active[i].Left;
            if (o.Active[i].Delivers)   // goods of the exchange: loaded at its dock, handed over at the destination's; no resource in the hold
            {
                var route = t.Deliver?.Route(o.Active[i].To);
                if (o.Active[i].Aboard && route != null) station = route.Station;
                resource = null;
            }
            return true;
        }

        /// <summary>The same test the Sim makes before a hand-in: docked at the order's station with some of its resource in the hold.</summary>
        internal static bool CanGive(ViewContext view, Simulation sim, int player, in Orders o, string order)
        {
            if (!Want(view, o, order, out var station, out var resource, out var left) || left <= 0 || !sim.World.Bodies.Has(player)) return false;
            if (!Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out var dock) || dock.Name != station) return false;
            return resource == null || Hold.Count(sim.World, player, resource) > 0;   // a delivery's parts are not in the hold
        }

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
