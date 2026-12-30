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

        /// <summary>The rows of the main mission (<paramref name="key"/> "m") or of the contract taken in that slot ("c0").</summary>
        List<ReadyRow> Check(in Orders o, string key)
        {
            if (key == MissionsFeature.Main)
            {
                var m = MissionsFeature.Current(view.Data, o);
                return m == null ? new List<ReadyRow>() : Readiness.Rows(view.Data, Readiness.Of(m, o), ship, m.Resource == null ? 0 : Hold.Count(Sim.World, view.Player, m.Resource), o.MainDone);
            }
            return Check(o, o.Active[int.Parse(key.Substring(1))]);
        }

        /// <summary>The rows of a contract, taken or on offer.</summary>
        List<ReadyRow> Check(in Orders o, in Job j) =>
            Readiness.Rows(view.Data, Readiness.Of(ContractTuning.Of(view.Data), j), ship, j.Delivers ? 0 : Hold.Count(Sim.World, view.Player, j.Resource), o.MainDone);   // a delivery's goods are not in the hold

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

        /// <summary>The first row that is not met, in a line for a phone's card header ("Fuel cells: have 1 of 2. Buy one at a station or craft one in the Lab"); null when READY.</summary>
        static string FixLine(List<ReadyRow> rows)
        {
            ReadyRow? pick = null;
            foreach (var r in rows) if (r.State == ReadyState.Cannot) { pick = r; break; }
            if (pick == null) foreach (var r in rows) if (r.State == ReadyState.Fix) { pick = r; break; }
            if (pick == null) return null;
            var p = pick.Value;
            return p.What + ": " + (char.IsDigit(p.Have[0]) ? "have " + p.Have + " of " + p.Asks : p.Have) + (p.FixText != null ? ". " + p.FixText : "");
        }

        /// <summary>The Payment block in one line, the same words: "5000 LD / XP / technology ???".</summary>
        string PayLine(in Orders o, Brief b)
        {
            var main = b.Main;
            var s = b.Lode > 0 ? b.Lode + UiWords.LD : "No lode";
            if (b.Antimatter > 0) s += " / " + b.Antimatter + UiWords.AM;
            s += " / XP";
            if (b.IsMain && main.GivesName != null) s += " / " + (main.Secret || b.Deliver && o.Progress < 1 ? "technology ???" : main.GivesName);
            return s;
        }

        /// <summary>The text cut with ".." when it is wider than <paramref name="w"/> units at the screen's size.</summary>
        string Cut(string s, int w)
        {
            if (UiFont.WidthUnits(s, z) <= w) return s;
            while (s.Length > 1 && UiFont.WidthUnits(s + "..", z) > w) s = s.Substring(0, s.Length - 1);
            return s.TrimEnd() + "..";
        }

        /// <summary>The Support block's lines: what an order asks, what the ship has and OK / MISSING / CANNOT, with the way out under a line that is not met.</summary>
        int ReadyLines(List<ReadyRow> rows, int x, int y, int w)
        {
            int lw = UiFont.WidthUnits("Technology", t) + 8 * t;
            foreach (var r in rows)
            {
                var c = StateColour(r.State);
                var have = "asks " + r.Asks + "  have " + r.Have;
                var state = r.State == ReadyState.Ok ? "OK" : r.State == ReadyState.Fix ? "MISSING" : "CANNOT";
                Kit.Text(Pane, r.What, x, y, Palette.Dim, t);
                Kit.Text(Pane, have, x + lw, y, Palette.White, t);
                Kit.Text(Pane, state, x + w, y, c, t, 1);
                var stateW = UiFont.WidthUnits(state, t) + 10 * t;
                if (r.FixText == null) { y += 11 * t; continue; }
                var fits = lw + UiFont.WidthUnits(have, t) + 10 * t + UiFont.WidthUnits(r.FixText, t) + stateW <= w;   // the way out shares the line when it fits (the phone has little height), else it goes under
                if (fits) { Kit.Text(Pane, r.FixText, x + w - stateW, y, Palette.Dim, t, 1); y += 11 * t; continue; }
                y += 11 * t;
                foreach (var line in UiWords.WrapChars(r.FixText, Mathf.Max(8, (w - lw) / (UiFont.Advance * t)))) { Kit.Text(Pane, line, x + lw, y, Palette.Dim, t); y += 11 * t; }
            }
            return y;
        }
    }
}
