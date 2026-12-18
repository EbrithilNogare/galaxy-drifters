using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>Missions' View (task missions-slice; design: the "20 UI directions" page, 01 Dispatch Console without its right column, the Contracts tab as 08 Contract Exchange): the Missions screen,
    /// the line under the HUD's status block that shows the tracked order, and the dot on the Missions button while something can be handed in here. It only turns presses into the feature's commands.</summary>
    public static class MissionsView
    {
        public const string Screen = "Missions";

        public static void Start(ViewContext view)
        {
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<MissionsScreen>().Init(view, big));
            var missions = view.Data.Get(MainMission.Topic());   // read once: the HUD asks every frame
            view.Hud.Line((sim, player) => Tracked(view, missions, sim, player));
            Comms.Start(view);
            view.Hud.Badge(Screen, (sim, player) => CanGiveAny(view, sim, player));
        }

        static bool Of(Simulation sim, int player, out Orders o)
        {
            var store = sim?.World.Find<Orders>();
            if (store == null || !store.Has(player)) { o = default; return false; }
            o = store.Get(player);
            return true;
        }

        /// <summary>The HUD line: the open step of the teaching chain whatever is tracked (decisions 2026-12-18): its words and, for a step that counts the hold, the count ("Mine 40 Iron in the belt 12/40");
        /// a step without a check ("rest") leaves the line to the tracked order: "Night shift  120/300 Iron"; empty when nothing is tracked.</summary>
        static string Tracked(ViewContext view, IReadOnlyList<MainMission> missions, Simulation sim, int player)
        {
            if (!Of(sim, player, out var o)) return "";
            var step = MissionsFeature.OpenStep(missions, o);
            if (step != null && step.Check != MissionStep.None)
            {
                if (step.Check != MissionStep.Hold) return step.Do;
                var holds = sim.World.Find<Hold>();
                var have = holds != null && holds.Has(player) ? holds.Get(player).Items.Of(step.Resource) : 0;
                return step.Do + " " + Mathf.Min(have, step.N) + "/" + step.N;
            }
            if (o.Track == null) return "";
            if (o.Track == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(missions, o);
                return m == null ? "" : m.Name + "  " + o.Progress + "/" + m.N + " " + Resource.Find(view.Data, m.Resource).Name;
            }
            if (!int.TryParse(o.Track.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return "";
            var j = o.Active[i];
            return "Contract  " + j.Done + "/" + j.N + " " + Resource.Find(view.Data, j.Resource).Name;
        }

        /// <summary>True when the ship is over a station where an order it holds cargo for can be handed in.</summary>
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
                station = m.Station; resource = m.Resource; left = m.N - o.Progress;
                return true;
            }
            if (!int.TryParse(order.Substring(1), out var i) || i < 0 || i >= o.Active.Count) return false;
            station = ContractTuning.Of(view.Data).From; resource = o.Active[i].Resource; left = o.Active[i].Left;
            return true;
        }

        /// <summary>The same test the Sim makes before a hand-in: docked at the order's station with some of its resource in the hold.</summary>
        internal static bool CanGive(ViewContext view, Simulation sim, int player, in Orders o, string order)
        {
            if (!Want(view, o, order, out var station, out var resource, out var left) || left <= 0 || !sim.World.Bodies.Has(player)) return false;
            if (!Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out var dock) || dock.Name != station) return false;
            var holds = sim.World.Find<Hold>();
            return holds != null && holds.Has(player) && holds.Get(player).Items.Of(resource) > 0;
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
