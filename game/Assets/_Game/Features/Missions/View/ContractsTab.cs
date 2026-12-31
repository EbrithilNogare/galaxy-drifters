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

        /// <summary>A zone (data/zones.json) by the name and colour its owner gave the HUD; empty when nobody says.</summary>
        (string name, Color32 colour) Zone(string id)
        {
            return id != null && view.Hud.TryZone(id, out var zone) ? (zone.Name, zone.Color) : ("", Palette.Dim);
        }

        /// <summary>The name of the system the player is in (the feature that lays it out tells the HUD: <c>HudSlots.Here</c>); empty when nobody says.</summary>
        string SystemName() => view.Hud.Here?.Name ?? "";

        int openFrom, openTo;   // where the open row lies in the table (a phone scrolls it into view)

        /// <summary>Returns how far down it reaches (at most top + h): the panel's height on a desktop.</summary>
        int Contracts(in Orders o, int top, int w, int h)
        {
            openFrom = openTo = 0;
            var t = ContractTuning.Of(view.Data);
            var mins = MinutesLeft(o);
            var pays = 0;
            foreach (var j in o.Active) pays += j.Pay;
            int y = top + 38 * z;
            if (big) y = ExchangeHead(t, o, top, w, mins, pays);   // a phone: two lines, the table under them
            else
            {
                Kit.Text(root, t.From + " / " + SystemName(), 0, top, Palette.Dim, z);
                Kit.Text(root, "Contract exchange", 0, top + 13 * z, Palette.White, 2 * z);
                int rx = w;
                rx = Stat(rx, top, "New offers", mins <= 0 ? "now" : "in " + mins + " min", Palette.Normal);
                rx = Stat(rx, top, "Active pays", UiWords.Spaced(pays) + UiWords.LD, Palette.Lode);
                Kit.Text(root, "Slots", rx, top, Palette.Dim, z, 1);
                for (int i = 0; i < t.Slots; i++) Box(root, rx - (t.Slots - i) * 16 * z + 2 * z, top + 12 * z, 13 * z, 7 * z, i < o.Active.Count ? Fill : Line);
            }

            var station = Board();
            var inside = big && station != null;   // a phone scrolls the board and the table's heads with the rows
            if (station != null && !big) y = Wanted(root, station, y, w);

            var route = w >= 560 * z;
            int cJob = 8 * z, cRoute = w * 30 / 100, cZone = route ? w * 54 / 100 : w * 40 / 100, cPays = w * 80 / 100, cVs = w - 8 * z;
            var zones = true;   // the zone column: a phone's table drops it when its words would run into the pay
            if (big)
            {
                cPays = cVs - UiFont.WidthUnits("Vs market", z) - 14 * z;
                var zoneName = Zone("frontier").name;   // the longest
                zones = zoneName.Length > 0 && cZone + 10 * z + UiFont.WidthUnits(zoneName, z) + 8 * z <= cPays - UiFont.WidthUnits("9 999" + UiWords.LD, z);
            }
            if (!inside) y = Heads(root, y);

            var scroll = UiScroll.Make(root, 0, y, w, top + h - y);
            var list = scroll.Content;
            int ly = 0, row = big ? rh : 26;
            if (inside) ly = Heads(list, Wanted(list, station, 0, w));
            for (int i = 0; i < o.Active.Count; i++)
                ly = TableRow(list, o, o.Active[i], -2 - i, ly, row, w, route, zones, cJob, cRoute, cZone, cPays, cVs);
            for (int i = 0; i < o.Offers.Count; i++)
                ly = TableRow(list, o, o.Offers[i], i, ly, row, w, route, zones, cJob, cRoute, cZone, cPays, cVs);
            if (o.Offers.Count == 0) { Kit.Text(list, "Earth has nothing more today. New offers " + (mins <= 0 ? "soon." : "in " + mins + " min."), w / 2f, ly + 10 * z, Palette.Dim, z, .5f); ly += 30 * z; }
            scroll.SetContentHeight(ly);
            if (!big) scroll.Viewport.sizeDelta = new Vector2(w, Mathf.Min(ly, top + h - y));
            if (big && openTo > 0) scroll.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(openTo - (int)scroll.Viewport.rect.height, 0, Mathf.Min(openFrom + row, Mathf.Max(0, ly - (int)scroll.Viewport.rect.height))));   // the open row's keys are in sight (its job line may scroll off)
            return y + Mathf.Min(ly, top + h - y);

            int Heads(Transform parent, int at)
            {
                Kit.Text(parent, "Job", cJob, at, Palette.Dim, z);
                if (route) Kit.Text(parent, "Route", cRoute, at, Palette.Dim, z);
                if (zones) Kit.Text(parent, "Zone", cZone, at, Palette.Dim, z);
                Kit.Text(parent, "Pays", cPays, at, Palette.Dim, z, 1);
                Kit.Text(parent, "Vs market", cVs, at, Palette.Dim, z, 1);
                Box(parent, 0, at + 10 * z, w, 2 * z, Palette.A(Palette.Holo, .25f));
                return at + 14 * z;
            }
        }

        /// <summary>A phone's heading: the title and the slots on one line, the next offers and what the contracts taken pay on the next; returns where the table's heads go.</summary>
        int ExchangeHead(ContractTuning t, in Orders o, int top, int w, int mins, int pays)
        {
            Kit.Text(root, "Contract exchange", 0, top, Palette.White, 2);
            for (int i = 0; i < t.Slots; i++) Box(root, w - (t.Slots - i) * 16 * z + 2 * z, top, 13 * z, 7 * z, i < o.Active.Count ? Fill : Line);
            Kit.Text(root, "Slots", w - t.Slots * 16 * z - 4 * z, top, Palette.Dim, z, 1);
            int y = top + 11 * z;
            var pay = UiWords.Spaced(pays) + UiWords.LD;
            Kit.Text(root, "New offers", 0, y, Palette.Dim, z);
            Kit.Text(root, mins <= 0 ? "now" : "in " + mins + " min", UiFont.WidthUnits("New offers", z) + 8 * z, y, Palette.Normal, z);
            Kit.Text(root, pay, w, y, Palette.Lode, z, 1);
            Kit.Text(root, "Active pays", w - UiFont.WidthUnits(pay, z) - 8 * z, y, Palette.Dim, z, 1);
            return top + 24 * z;
        }

        int Stat(int right, int top, string label, string value, Color32 color)
        {
            int vw = Mathf.Max(UiFont.WidthUnits((value), 2), UiFont.WidthUnits((label), z));
            Kit.Text(root, label, right, top, Palette.Dim, z, 1);
            Kit.Text(root, value, right, top + 12 * z, color, 2, 1);
            return right - vw - 24 * z;
        }

        /// <summary>One row; <paramref name="id"/> is the offer index, or -2 - i for contract i (taken). The open row adds its words and buttons under it.</summary>
        int TableRow(Transform parent, in Orders o, Job j, int id, int y, int row, int w, bool route, bool zones, int cJob, int cRoute, int cZone, int cPays, int cVs)
        {
            var taken = id <= -2;
            var open = offer == id;
            var t = ContractTuning.Of(view.Data);
            var plate = Kit.Rect("Row", parent, 0, y, w, row).gameObject.AddComponent<Image>();
            plate.color = open ? RowOn : taken ? Taken : new Color32(0, 0, 0, 0);
            var rowId = id;
            plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { offer = offer == rowId ? -1 : rowId; wanted = null; Build(); });
            float ty = (row - 7 * z) / 2f - (taken ? 2 * z : 0), jy = ty;
            var job = MissionsFeature.JobName(view.Data, j);
            var dest = j.Delivers ? t.Deliver?.Route(j.To) : null;   // a Deliver contract: where it goes
            var from = dest == null && !j.Hunts ? MissionsView.Source(view, view.Data.Get(MainMission.Topic()), o, j.Resource) : null;   // a Collect contract: where its ore is
            var prey = j.Hunts ? t.OresOf(j.FoeSystem) : null;   // a Hunt contract: where its enemies are (the ores' entry names the system and its zone)
            var ready = Check(o, j);
            if (big)   // a phone: the chip under the job, the other columns on the row's middle
            {
                jy = 3 * z; ty = (row - 7 * z) / 2f;
                Chip(plate.transform, ready, cJob, 12 * z);
                if (taken) Progress(plate.transform, cJob, 23 * z, Mathf.Min(120 * z, (zones ? cZone : cPays - UiFont.WidthUnits("9 999" + UiWords.LD, z)) - cJob - 12 * z), 3 * z, Have(j), Need(j), Aboard(o, id));
            }
            else
            {
                Chip(plate.transform, ready, cJob + UiFont.WidthUnits(job, z) + 8 * z, ty - z);
                if (taken) Progress(plate.transform, cJob, (int)ty + 9 * z, Mathf.Min(120 * z, (route ? cRoute : cZone) - cJob - 12 * z), 3 * z, Have(j), Need(j), Aboard(o, id));
            }
            Kit.Text(plate.transform, job, cJob, jy, Palette.White, z);
            if (route) Kit.Text(plate.transform, dest != null ? t.From + " > " + dest.Name : (prey?.Name ?? from?.Name ?? SystemName()) + " > " + t.From, cRoute, ty, Palette.Normal, z);
            var (zoneName, zoneColour) = Zone(prey?.Zone ?? from?.Zone);
            if (dest != null)   // a delivery names where it goes; a phone has no route column, so the name sits on the chip's line, after the chip
            {
                if (!route) Kit.Text(plate.transform, "> " + dest.Name, cJob + UiFont.WidthUnits(Readiness.Chip(ready, out _), z) + 16 * z, 12 * z + z, Palette.Normal, z);
            }
            else if (!route && (prey ?? from) is { } there && there.System != view.Hud.Here?.Id)   // a phone: where the ore or the enemy is, when it is not here
                Kit.Text(plate.transform, "in " + there.Name, cJob + UiFont.WidthUnits(Readiness.Chip(ready, out _), z) + 16 * z, 12 * z + z, Palette.Normal, z);
            else if (zones && zoneName.Length > 0)
            {
                Box(plate.transform, cZone, (int)ty + z, 6 * z, 6 * z, zoneColour);
                Kit.Text(plate.transform, zoneName, cZone + 10 * z, ty, Palette.Normal, z);
            }
            Kit.Text(plate.transform, UiWords.Spaced(j.Pay) + UiWords.LD, cPays, ty, Palette.Lode, z, 1);
            var worth = Worth(j);
            Kit.Text(plate.transform, worth <= 0 ? "-" : "+" + Mathf.RoundToInt((j.Pay - worth) * 100f / worth) + " %", cVs, ty, worth > 0 && j.Pay > worth ? Palette.Good : Palette.Dim, z, 1);
            Box(parent, 0, y + row - 1, w, 1, Palette.A(Palette.Holo, .1f));
            y += row;
            if (!open) return y;
            openFrom = y - row;

            int bw = 130 * z, bx = big ? cJob : w - bw - 10 * z;   // a phone: the keys under the words, which then have the whole width
            var words = UiWords.WrapChars("\"" + MissionsFeature.Line(view.Data, t, j) + "\"", (big ? w - 2 * cJob : bx - 30 * z) / (UiFont.Advance * z));
            string fix = null;
            foreach (var r in ready) if (r.FixText != null) { fix = fix == null ? r.FixText : fix + " / " + r.FixText; }
            var worst = ReadyState.Ok;
            if (fix != null) Readiness.Chip(ready, out worst);
            var tail = fix == null ? (dest != null ? t.From + " Control / paid on hand-over at " + dest.Station : j.Hunts ? "Earth Station Control / paid when you report at " + t.From : "Earth Station Control / paid when all is handed in") : (worst == ReadyState.Cannot ? "Cannot: " : "Fix: ") + fix;   // the way out takes the place of the sender's line: the row keeps its height, so Accept stays in the frame
            var tailLines = big ? UiWords.WrapChars(tail, (w - 2 * cJob) / (UiFont.Advance * z)) : new System.Collections.Generic.List<string> { tail };
            int lines = Mathf.Min(words.Count, big ? 6 : 3), under = Mathf.Min(tailLines.Count, 3), eh = Mathf.Max(8 * z + (lines + under) * 11 * z + 5 * z, rh + 12 * z);
            if (big) eh += rh + 6 * z;
            var more = Kit.Rect("Open", parent, 0, y, w, eh).gameObject.AddComponent<Image>();
            more.color = RowOn;
            for (int i = 0; i < lines; i++) Kit.Text(more.transform, words[i], cJob, 6 * z + i * 11 * z, Palette.White, z);
            for (int i = 0; i < under; i++) Kit.Text(more.transform, tailLines[i], cJob, 8 * z + (lines + i) * 11 * z, fix == null ? Palette.Dim : StateColour(worst), z);
            int by = big ? eh - rh - 6 * z : (eh - rh) / 2;
            if (taken)
            {
                var index = -2 - id;
                var drop = big ? bx + bw + 10 * z : bx - 90 * z;
                Kit.Button(more.transform, bx, by, bw, rh, "Open", () => { offer = -1; Show(TabActive, MissionsFeature.Contract(index)); }, z);
                Kit.Button(more.transform, drop, by, 84 * z, rh, "Drop", () => { offer = -1; Send(MissionsFeature.DropOf(index)); }, z);
            }
            else
            {
                var full = o.Active.Count >= t.Slots;
                var accept = Kit.Button(more.transform, bx, by, bw, rh, full ? "Slots full" : "Accept / slot " + (o.Active.Count + 1), () => { offer = -1; Send(MissionsFeature.AcceptOf(rowId)); }, z);
                accept.Interactable = !full;
                accept.SetOn(!full);
            }
            openTo = y + eh;
            return y + eh;
        }

        /// <summary>What is picked up for the taken contract of row <paramref name="id"/> (-2 - i).</summary>
        int Aboard(in Orders o, int id) => Picked(o, MissionsFeature.Contract(-2 - id));

        /// <summary>The bar of a contract taken: the pieces handed in; a delivery is half done once its goods are aboard.</summary>
        static int Have(in Job j) => j.Delivers ? (j.Aboard ? 1 : 0) : j.Done;
        static int Need(in Job j) => j.Delivers ? 2 : j.N;

        int Worth(in Job j)
        {
            if (j.Delivers || j.Hunts) return 0;   // goods of the exchange, or enemies: no market price to compare with
            var markets = Sim.World.Find<Market>();
            return markets != null && markets.Has(view.Player) ? MissionsFeature.Worth(view.Data, markets.Get(view.Player), j.Resource, j.N) : 0;
        }
    }
}
