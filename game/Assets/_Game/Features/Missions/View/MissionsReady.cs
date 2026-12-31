using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The Fit Check on the Missions screen (docs/design/08-progress.md → Contracts): one chip in words on every row (READY, 1 FIX, SHIP CANNOT; colour only helps) and, in the Support block of the Active detail, one line for every need.
    /// It only warns: no button reads it.</summary>
    public sealed partial class MissionsScreen
    {
        Loadout ship;   // what the ship has, read when the screen is built

        static Color32 StateColour(ReadyState s) => s == ReadyState.Ok ? Palette.Good : s == ReadyState.Fix ? Palette.Amber : Palette.Bad;

        /// <summary>The rows of the main mission (<paramref name="key"/> "m") or a side one ("s:id"), of the contract taken in that slot ("c0") or of a bounty ("b:id").</summary>
        List<ReadyRow> Check(in Orders o, string key)
        {
            if (key == MissionsFeature.Main || MissionsFeature.SideId(key) != null)
            {
                var m = MissionsFeature.Story(view.Data.Get(MainMission.Topic()), o, key);
                if (m == null) return new List<ReadyRow>();
                var needs = Readiness.Of(m, o);
                if ((m.Hunts || m.Kind == MainMission.Find) && view.Hud.Here is { } here && here.Id == MissionsFeature.Leads(m)) needs = needs.There();   // it finishes here: no way left to fly
                return Readiness.Rows(view.Data, needs, ship, m.Resource == null ? 0 : Hold.Count(Sim.World, view.Player, m.Resource), o.MainDone);
            }
            if (MissionsFeature.BountyId(key) is { } id)
            {
                foreach (var b in taken) if (b.Id == id) return Readiness.Rows(view.Data, Readiness.Of(b, view.Hud.JumpsTo?.Invoke(b.System) ?? 0), ship, 0, o.MainDone);
                return new List<ReadyRow>();
            }
            return Check(o, o.Active[int.Parse(key.Substring(1))]);
        }

        /// <summary>The rows of a contract, taken or on offer.</summary>
        List<ReadyRow> Check(in Orders o, in Job j) =>
            Readiness.Rows(view.Data, Readiness.Of(ContractTuning.Of(view.Data), j, view.Hud.Here == null || view.Hud.Here.Id == MissionsView.Home(view)), ship, j.Delivers || j.Hunts ? 0 : Hold.Count(Sim.World, view.Player, j.Resource), o.MainDone);   // a delivery's goods are not in the hold, a hunt needs none

        /// <summary>The chip, left edge at <paramref name="x"/> (right edge when <paramref name="align"/> is 1), top at <paramref name="y"/>.</summary>
        void Chip(Transform parent, List<ReadyRow> rows, float x, float y, float align = 0)
        {
            var text = Readiness.Chip(rows, out var worst);
            var c = StateColour(worst);
            int w = UiFont.WidthUnits(text, z) + 8 * z, left = Mathf.RoundToInt(align == 1 ? x - w : x);
            Box(parent, left, Mathf.RoundToInt(y), w, 9 * z, Palette.A(c, .18f));
            Box(parent, left, Mathf.RoundToInt(y), z, 9 * z, c);
            Kit.Text(parent, text, left + 5 * z, y + z, c, z);
        }

        static ReadyState Worst(List<ReadyRow> rows) { Readiness.Chip(rows, out var worst); return worst; }

        /// <summary>The first row that is not met, in a line ("Fuel cells: have 1 of 2. Buy one at a station or craft one in the Lab"); null when READY.</summary>
        static string FixLine(List<ReadyRow> rows)
        {
            ReadyRow? pick = null;
            foreach (var r in rows) if (r.State == ReadyState.Cannot) { pick = r; break; }
            if (pick == null) foreach (var r in rows) if (r.State == ReadyState.Fix) { pick = r; break; }
            if (pick == null) return null;
            var p = pick.Value;
            return p.What + ": " + (char.IsDigit(p.Have[0]) ? "have " + p.Have + " of " + p.Asks : p.Have) + (p.FixText != null ? ". " + p.FixText : "");
        }
    }
}
