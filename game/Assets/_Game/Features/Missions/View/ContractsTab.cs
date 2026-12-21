using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Contracts tab, the exchange of design 08: the station and its slots on top, then a table (job, route, zone, pays, against the market) with the contracts taken first and the offers under them;
    /// a press on a row opens it under itself with Earth's words and Accept (or Open and Drop for one taken). A narrow screen drops the route column.</summary>
    public sealed partial class MissionsScreen
    {
        static readonly Color32 Taken = Palette.Hex("#0a1e26c0");

        /// <summary>The zone the contracts are in: the player's place (Core's <see cref="Place"/>, which the system feature writes) by the name and colour the zones' owner gave the HUD (data/zones.json); empty when nobody says.</summary>
        (string name, Color32 colour) Zone()
        {
            var places = view.Driver.Sim?.World.Find<Place>();
            var id = places != null && places.Has(view.Player) ? places.Get(view.Player).Zone : null;
            return id != null && view.Hud.TryZone(id, out var zone) ? (zone.Name, zone.Color) : ("", Palette.Dim);
        }

        /// <summary>The name of the system the player is in (the feature that lays it out tells the HUD: <c>HudSlots.Here</c>); empty when nobody says.</summary>
        string SystemName() => view.Hud.Here?.Name ?? "";

        void Contracts(in Orders o, int top, int w, int h)
        {
            var t = ContractTuning.Of(view.Data);
            Kit.Text(root, t.From + " / " + SystemName(), 0, top, Palette.Dim, z);
            Kit.Text(root, "Contract exchange", 0, top + 13 * z, Palette.White, 2 * z);
            int rx = w;
            var mins = MinutesLeft(o);
            rx = Stat(rx, top, "New offers", mins <= 0 ? "now" : "in " + mins + " min", Palette.Normal);
            var pays = 0;
            foreach (var j in o.Active) pays += j.Pay;
            rx = Stat(rx, top, "Active pays", pays + " LD", Palette.Lode);
            Kit.Text(root, "Slots", rx, top, Palette.Dim, z, 1);
            for (int i = 0; i < t.Slots; i++) Box(root, rx - (t.Slots - i) * 16 * z + 2 * z, top + 12 * z, 13 * z, 7 * z, i < o.Active.Count ? Fill : Line);

            int y = top + 38 * z;
            var route = w >= 560 * z;
            int cJob = 8 * z, cRoute = w * 30 / 100, cZone = route ? w * 54 / 100 : w * 40 / 100, cPays = w * 80 / 100, cVs = w - 8 * z;
            Kit.Text(root, "Job", cJob, y, Palette.Dim, z);
            if (route) Kit.Text(root, "Route", cRoute, y, Palette.Dim, z);
            Kit.Text(root, "Zone", cZone, y, Palette.Dim, z);
            Kit.Text(root, "Pays", cPays, y, Palette.Dim, z, 1);
            Kit.Text(root, "Vs market", cVs, y, Palette.Dim, z, 1);
            y += 10 * z;
            Box(root, 0, y, w, 2 * z, Palette.A(Palette.Holo, .25f));
            y += 4 * z;

            var scroll = UiScroll.Make(root, 0, y, w, top + h - y);
            var list = scroll.Content;
            int ly = 0, row = big ? rh : 26;
            for (int i = 0; i < o.Active.Count; i++)
                ly = TableRow(list, o, o.Active[i], -2 - i, ly, row, w, route, cJob, cRoute, cZone, cPays, cVs);
            for (int i = 0; i < o.Offers.Count; i++)
                ly = TableRow(list, o, o.Offers[i], i, ly, row, w, route, cJob, cRoute, cZone, cPays, cVs);
            if (o.Offers.Count == 0) { Kit.Text(list, "Earth has nothing more today. New offers " + (mins <= 0 ? "soon." : "in " + mins + " min."), w / 2f, ly + 10 * z, Palette.Dim, z, .5f); ly += 30 * z; }
            scroll.SetContentHeight(ly);
        }

        int Stat(int right, int top, string label, string value, Color32 color)
        {
            int vw = Mathf.Max(UiFont.WidthUnits((value), 2), UiFont.WidthUnits((label), z));
            Kit.Text(root, label, right, top, Palette.Dim, z, 1);
            Kit.Text(root, value, right, top + 12 * z, color, 2, 1);
            return right - vw - 24 * z;
        }

        /// <summary>One row; <paramref name="id"/> is the offer index, or -2 - i for contract i (taken). The open row adds its words and buttons under it.</summary>
        int TableRow(Transform parent, in Orders o, Job j, int id, int y, int row, int w, bool route, int cJob, int cRoute, int cZone, int cPays, int cVs)
        {
            var taken = id <= -2;
            var open = offer == id;
            var t = ContractTuning.Of(view.Data);
            var plate = Kit.Rect("Row", parent, 0, y, w, row).gameObject.AddComponent<Image>();
            plate.color = open ? RowOn : taken ? Taken : new Color32(0, 0, 0, 0);
            var rowId = id;
            plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { offer = offer == rowId ? -1 : rowId; Build(); });
            float ty = (row - 7 * z) / 2f - (taken ? 2 * z : 0);
            var job = j.N + " " + ResName(j.Resource);
            Kit.Text(plate.transform, job, cJob, ty, Palette.White, z);
            var ready = Check(o, j);
            Chip(plate.transform, ready, cJob + UiFont.WidthUnits(job, z) + 8 * z, ty - z);
            if (taken) Progress(plate.transform, cJob, (int)ty + 9 * z, Mathf.Min(120 * z, (route ? cRoute : cZone) - cJob - 12 * z), 3 * z, j.Done, j.N);
            if (route) Kit.Text(plate.transform, SystemName() + " > " + t.From, cRoute, ty, Palette.Normal, z);
            var (zoneName, zoneColour) = Zone();
            if (zoneName.Length > 0)
            {
                Box(plate.transform, cZone, (int)ty + z, 6 * z, 6 * z, zoneColour);
                Kit.Text(plate.transform, zoneName, cZone + 10 * z, ty, Palette.Normal, z);
            }
            Kit.Text(plate.transform, j.Pay + " LD", cPays, ty, Palette.Lode, z, 1);
            var worth = Worth(j);
            Kit.Text(plate.transform, worth <= 0 ? "-" : "+" + Mathf.RoundToInt((j.Pay - worth) * 100f / worth) + " %", cVs, ty, worth > 0 && j.Pay > worth ? Palette.Good : Palette.Dim, z, 1);
            Box(parent, 0, y + row - 1, w, 1, Palette.A(Palette.Holo, .1f));
            y += row;
            if (!open) return y;

            int bw = 130 * z, bx = w - bw - 10 * z;
            var words = UiWords.WrapChars("\"" + MissionsFeature.Line(view.Data, t, j) + "\"", (bx - 30 * z) / (UiFont.Advance * z));
            string fix = null;
            foreach (var r in ready) if (r.FixText != null) { fix = fix == null ? r.FixText : fix + " / " + r.FixText; }
            int lines = Mathf.Min(words.Count, 3), eh = Mathf.Max(8 * z + lines * 11 * z + 16 * z, rh + 12 * z);
            var more = Kit.Rect("Open", parent, 0, y, w, eh).gameObject.AddComponent<Image>();
            more.color = RowOn;
            for (int i = 0; i < lines; i++) Kit.Text(more.transform, words[i], cJob, 6 * z + i * 11 * z, Palette.White, z);
            if (fix == null) Kit.Text(more.transform, "Earth Station Control / paid when all is handed in", cJob, 8 * z + lines * 11 * z, Palette.Dim, z);
            else { Readiness.Chip(ready, out var worst); Kit.Text(more.transform, (worst == ReadyState.Cannot ? "Cannot: " : "Fix: ") + fix, cJob, 8 * z + lines * 11 * z, StateColour(worst), z); }   // the way out takes the place of the sender's line: the row keeps its height, so Accept stays in the frame
            int by = (eh - rh) / 2;
            if (taken)
            {
                var index = -2 - id;
                Kit.Button(more.transform, bx, by, bw, rh, "Open", () => { offer = -1; Show(TabActive, MissionsFeature.Contract(index)); }, z);
                Kit.Button(more.transform, bx - 90 * z, by, 84 * z, rh, "Drop", () => { offer = -1; Send(MissionsFeature.DropOf(index)); }, z);
            }
            else
            {
                var full = o.Active.Count >= t.Slots;
                var accept = Kit.Button(more.transform, bx, by, bw, rh, full ? "Slots full" : "Accept / slot " + (o.Active.Count + 1), () => { offer = -1; Send(MissionsFeature.AcceptOf(rowId)); }, z);
                accept.Interactable = !full;
                accept.SetOn(!full);
            }
            return y + eh;
        }

        int Worth(in Job j)
        {
            var markets = Sim.World.Find<Market>();
            return markets != null && markets.Has(view.Player) ? MissionsFeature.Worth(view.Data, markets.Get(view.Player), j.Resource, j.N) : 0;
        }
    }
}
