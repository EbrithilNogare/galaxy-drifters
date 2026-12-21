using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The Active tab's right column, the tactical briefing (design 09): five blocks in one fixed order, each with its heading and "None" when it has nothing to say:
    /// Situation (the sender, the relay, Earth's words), Mission (the open step and the progress), Conditions (time limit, zone, level), Support (best ship, where to hand in) and Payment (lode, XP, technology).
    /// The buttons Hand in, Set course, Track and Drop sit under Payment.</summary>
    public sealed partial class MissionsScreen
    {
        const int t = 1;   // the briefing is small text on a phone too (it holds five blocks); only the title and the buttons are finger-sized

        static readonly string[] Blocks = { "Situation", "Mission", "Conditions", "Support", "Payment" };

        int Head(string title, int x, int y, int w)
        {
            Kit.Text(root, title, x, y, Palette.Label, t);
            Kit.Rule(root, x + UiFont.WidthUnits(title, t) + 6 * t, y + 4 * t, Mathf.Max(0, w - UiFont.WidthUnits(title, t) - 6 * t), .25f);
            return y + 12 * t;
        }

        int Row(string label, string value, int x, int y, int w, Color32? colour = null)
        {
            int lw = UiFont.WidthUnits("Technology", t) + 8 * t;
            Kit.Text(root, label, x, y, Palette.Dim, t);
            var lines = UiWords.WrapChars(value, Mathf.Max(8, (w - lw) / (UiFont.Advance * t)));
            for (int i = 0; i < lines.Count; i++) { Kit.Text(root, lines[i], x + lw, y, colour ?? Palette.White, t); y += 11 * t; }
            return y;
        }

        int None(int x, int y)
        {
            Kit.Text(root, "None", x, y, Palette.Dim, t);
            return y + 11 * t;
        }

        void Detail(in Orders o, int x, int top, int w, int h)
        {
            var isMain = chosen == MissionsFeature.Main;
            var main = MissionsFeature.Current(view.Data, o);
            var tuning = ContractTuning.Of(view.Data);
            MissionsView.Want(view, o, chosen, out var station, out var resource, out var left);
            var deliver = isMain && main.Delivers;
            var hunt = isMain && main.Hunts;   // no resource, no station, no hand-in: the kills count
            int index = isMain ? -1 : int.Parse(chosen.Substring(1)), n = isMain ? main.N : o.Active[index].N, lode = isMain ? main.Lode : o.Active[index].Pay;
            var all = view.Data.Get(MainMission.Topic());
            int number = 1;
            for (int i = 0; i < all.Count; i++) if (main != null && all[i].Id == main.Id) number = i + 1;
            var y = top;
            if (!big) { Kit.Text(root, isMain ? "Milky Way / mission " + number + " of " + all.Count + " / " + main.Kind : "Contract / collect / slot " + (index + 1) + " of " + tuning.Slots, x, y, Palette.Dim, z); y += 11 * z; }
            Kit.Text(root, isMain ? main.Name : n + " " + ResName(resource), x, y, Palette.White, 2 * z);
            y += 24 * z;
            
            // 1 Situation
            y = Head(Blocks[0], x, y, w);
            var words = UiWords.WrapChars("\"" + (isMain ? main.Ask : MissionsFeature.Line(view.Data, tuning, o.Active[index])) + "\"", (w - 4 * t) / (UiFont.Advance * t));
            Kit.Text(root, "Earth Station Control / relay 0.4 s", x, y, Palette.Dim, t);
            y += 11 * t;
            for (int i = 0; i < words.Count; i++) { Kit.Text(root, words[i], x, y, Palette.White, t); y += 11 * t; }
            y += 4 * t;

            // 2 Mission
            y = Head(Blocks[1], x, y, w);
            string say, count; int have, need;
            if (deliver)
            {
                var onWay = !main.Loads || o.Progress >= 1;   // a find has nothing to load
                say = !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load " + main.Cargo + " at " + station : "Carry " + main.Cargo + " to " + main.Goal.Who;
                count = !onWay ? "not loaded" : MissionsView.InSystem(view, main) && Sim.World.Bodies.Has(view.Player) ? MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, main.Goal) : "in " + main.Goal.Where;
                have = o.Progress; need = 2;   // half: aboard, full: handed over (the mission is then done)
            }
            else if (hunt) { say = "Destroy " + n + " " + MainMission.Foe; count = o.Progress + " / " + n; have = o.Progress; need = n; }
            else { say = "Bring " + n + " " + ResName(resource) + " to " + station; count = (n - left) + " / " + n; have = n - left; need = n; }
            var cols = Mathf.Max(8, w / (UiFont.Advance * t));
            var sayLines = UiWords.WrapChars(say, cols - count.Length - 2);
            for (int i = 0; i < sayLines.Count; i++) { Kit.Text(root, sayLines[i], x, y, Palette.White, t); y += 11 * t; }
            Kit.Text(root, count, x + w, y - 11 * t, Palette.ChosenText, t, 1);
            var step = isMain ? MissionsFeature.OpenStep(view.Data, o) : null;
            if (step != null) { foreach (var line in UiWords.WrapChars("Now: " + step.Do, cols)) { Kit.Text(root, line, x, y, Palette.Dim, t); y += 11 * t; } }
            Progress(root, x, y, w, 4 * t, have, need);
            y += 8 * t;

            // 3 Conditions
            y = Head(Blocks[2], x, y, w);
            var zone = isMain ? main.Where : null;
            y = Row("Time", "No time limit", x, y, w);
            y = zone != null ? Row("Zone", zone + (hunt ? ", enemies" : deliver ? ", the way there" : ", ore"), x, y, w) : Row("Zone", "None", x, y, w, Palette.Dim);
            var needs = isMain ? Readiness.Of(main, o) : Readiness.Of(tuning, o.Active[index]);
            y = needs.Level > 0 ? Row("Level", "Level " + needs.Level, x, y, w) : Row("Level", "None", x, y, w, Palette.Dim);
            y += 4 * t;

            // 4 Support
            y = Head(Blocks[3], x, y, w);
            y = Row("Best ship", "Any", x, y, w);
            var ready = Check(o, chosen);
            if (hunt) y = Row("Hand in", "None, kills count", x, y, w, Palette.Dim);
            else if (deliver) y = Row("Hand in", (main.Loads ? station + ", then " : "") + main.Goal.Who, x, y, w);
            else
            {
                y = Row("Hand in", station, x, y, w);
                var held = Hold.Count(Sim.World, view.Player, resource);
                y = Row("In the hold", held + " " + ResName(resource), x, y, w, held > 0 ? Palette.Good : Palette.Dim);
            }
            y = ReadyLines(ready, x, y, w);
            y += 4 * t;

            // 5 Payment
            y = Head(Blocks[4], x, y, w);
            var gift = isMain ? main.GivesName : null;
            Kit.Text(root, "Lode", x, y + 2 * t, Palette.Dim, t);
            if (lode > 0) Kit.Text(root, lode + " LD", x + UiFont.WidthUnits("Technology", t) + 8 * t, y, Palette.Lode, 2 * t); else Kit.Text(root, "None", x + UiFont.WidthUnits("Technology", t) + 8 * t, y + 2 * t, Palette.Dim, t);
            y += 19 * t;
            y = Row("XP", "Yes", x, y, w);
            y = gift == null ? Row("Technology", "None", x, y, w, Palette.Dim) : Row("Technology", deliver && o.Progress < 1 ? "???" : gift, x, y, w, Palette.Good);
            y += 6 * t;

            int count2 = hunt ? 1 : isMain ? 3 : 4, perRow = count2, gap = 6 * z, bw = Mathf.Min(110 * z, (w - (perRow - 1) * gap) / perRow);
            int rows = (count2 + perRow - 1) / perRow, by = Mathf.Min(y, top + h - rows * rh - (rows - 1) * gap), bx = x, put = 0;
            var key = chosen;
            void Next() { put++; bx += bw + gap; if (put % perRow == 0) { bx = x; by += rh + gap; } }
            if (!hunt)   // a hunt has nothing to hand in and no point to fly to: its kills count by themselves
            {
                var give = Kit.Button(root, bx, by, bw, rh, deliver && main.Loads ? "Load" : "Hand in", () => Send(MissionsFeature.GiveOf(key)), z);
                give.Interactable = MissionsView.CanGive(view, Sim, view.Player, o, key);
                give.SetOn(give.Interactable);
                Next();
                var toPlace = deliver && (!main.Loads || o.Progress >= 1) && MissionsView.InSystem(view, main);   // the parts are aboard: the miners, else the station first
                Kit.Button(root, bx, by, bw, rh, "Set course", () => { if (toPlace) Sim.Send(new Command(Commands.MoveTo, view.Player, main.Goal.At)); else Course(station); }, z);
                Next();
            }
            var tracked = o.Track == key;
            var taking = isMain && MissionsFeature.OpenStep(view.Data, o)?.Check == MissionStep.Took;   // the chain's first step: the key that takes the order says so
            Kit.Button(root, bx, by, bw, rh, tracked ? "On HUD" : taking ? "Take" : "Track", () => Send(MissionsFeature.TrackOf(tracked ? null : key)), z).SetOn(tracked);
            Next();
            if (!isMain) Kit.Button(root, bx, by, bw, rh, "Drop", () => Send(MissionsFeature.DropOf(index)), z);
        }
    }
}
