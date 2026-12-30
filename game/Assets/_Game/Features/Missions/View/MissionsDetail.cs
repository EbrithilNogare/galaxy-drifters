using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Events;

namespace GD.Features.Missions.View
{
    /// <summary>The Active tab's right column, the tactical briefing (design 09): five blocks in one fixed order, each with its heading and "None" when it has nothing to say:
    /// Situation (the sender, the relay, Earth's words), Mission (the open step and the progress), Conditions (time limit, zone, level), Support (best ship, where to hand in) and Payment (lode, XP, technology).
    /// The keys Hand in, Set course, Track and Drop sit under Payment. On a phone the same blocks fill a card at size 2 (MissionsDeck.cs).</summary>
    public sealed partial class MissionsScreen
    {
        int t = 1;           // the briefing's text size: 1 on a desktop, 2 on a phone's card
        Transform into;      // where the briefing is drawn: the root, or a card's scroll on a phone

        Transform Pane => into != null ? into : root;

        static readonly string[] Blocks = { "Situation", "Mission", "Conditions", "Support", "Payment" };

        /// <summary>What one order is, read once for its briefing, its title and its keys.</summary>
        sealed class Brief
        {
            public string Key, Station, Resource, Title;
            public bool IsMain, Deliver, Hunt, Carry, Aboard;   // Carry: a Deliver contract
            public MainMission Main;
            public ContractTuning Tuning;
            public DeliverRoute Route;   // where a Deliver contract goes
            public int Index = -1, N, Lode, Antimatter, Left;
        }

        /// <summary>One key under the briefing.</summary>
        sealed class Act
        {
            public string Label;
            public UnityAction Click;
            public bool On, Enabled = true;
        }

        Brief Read(in Orders o, string key)
        {
            var b = new Brief { Key = key, IsMain = key == MissionsFeature.Main, Main = MissionsFeature.Current(view.Data, o), Tuning = ContractTuning.Of(view.Data) };
            MissionsView.Want(view, o, key, out b.Station, out b.Resource, out b.Left);
            b.Deliver = b.IsMain && b.Main.Delivers;
            b.Hunt = b.IsMain && b.Main.Counts;   // no resource, no station, no hand-in: the kills count
            if (!b.IsMain) b.Index = int.Parse(key.Substring(1));
            b.N = b.IsMain ? b.Main.N : o.Active[b.Index].N;
            b.Lode = b.IsMain ? b.Main.Lode : o.Active[b.Index].Pay;
            b.Antimatter = b.IsMain ? b.Main.Antimatter : 0;   // contracts pay none
            if (!b.IsMain)
            {
                var j = o.Active[b.Index];
                b.Carry = j.Delivers; b.Aboard = j.Aboard;
                b.Route = j.Delivers ? b.Tuning.Deliver?.Route(j.To) : null;
                b.Resource = j.Resource;   // Want says none for a delivery's goods (they are not in the hold); the words need it
            }
            b.Title = b.IsMain ? b.Main.Name : b.Carry ? MissionsFeature.JobName(view.Data, o.Active[b.Index]) : b.N + " " + ResName(b.Resource);
            return b;
        }

        int Head(string title, int x, int y, int w)
        {
            Kit.Text(Pane, title, x, y, Palette.Label, t);
            Kit.Rule(Pane, x + UiFont.WidthUnits(title, t) + 6 * t, y + 4 * t, Mathf.Max(0, w - UiFont.WidthUnits(title, t) - 6 * t), .25f);
            return y + 12 * t;
        }

        int Row(string label, string value, int x, int y, int w, Color32? colour = null)
        {
            int lw = UiFont.WidthUnits("Technology", t) + 8 * t;
            Kit.Text(Pane, label, x, y, Palette.Dim, t);
            var lines = UiWords.WrapChars(value, Mathf.Max(8, (w - lw) / (UiFont.Advance * t)));
            for (int i = 0; i < lines.Count; i++) { Kit.Text(Pane, lines[i], x + lw, y, colour ?? Palette.White, t); y += 11 * t; }
            return y;
        }

        void Detail(in Orders o, int x, int top, int w, int h)
        {
            var b = Read(o, chosen);
            var y = top;
            if (!big) { Kit.Text(root, Crumb(b), x, y, Palette.Dim, z); y += 11 * z; }
            Kit.Text(root, b.Title, x, y, Palette.White, 2 * z);
            y = Briefing(o, b, x, y + 24 * z, w) + 6 * t;
            var keys = Keys(o, b);
            int gap = 6 * z, bw = Mathf.Min(110 * z, (w - (keys.Count - 1) * gap) / keys.Count), by = Mathf.Min(y, top + h - rh), bx = x;
            foreach (var k in keys)
            {
                var key = Kit.Button(root, bx, by, bw, rh, k.Label, k.Click, z);
                if (!k.Enabled) key.Interactable = false;
                key.SetOn(k.On);
                bx += bw + gap;
            }
        }

        /// <summary>Which order of which kind this is, a small line over its briefing.</summary>
        string Crumb(Brief b) => b.IsMain ? b.Main.Chapter + " / mission " + Number(b.Main) + " of " + view.Data.Get(MainMission.Topic()).Count + " / " + b.Main.Kind : "Contract / " + (b.Carry ? "deliver" : "collect") + " / slot " + (b.Index + 1) + " of " + b.Tuning.Slots;

        int Number(MainMission main)
        {
            var all = view.Data.Get(MainMission.Topic());
            for (int i = 0; i < all.Count; i++) if (main != null && all[i].Id == main.Id) return i + 1;
            return 1;
        }

        /// <summary>The five blocks, from the top of Situation at <paramref name="y"/> down; returns the y under Payment.</summary>
        int Briefing(in Orders o, Brief b, int x, int y, int w) => Terms(o, b, x, Story(o, b, x, y, w), w);

        /// <summary>The system an order leads to: Earth's words need longer the further it is.</summary>
        string Leads(in Orders o, Brief b) => b.IsMain ? MissionsFeature.Leads(b.Main) : b.Carry ? b.Route?.System : MissionsView.Source(view, view.Data.Get(MainMission.Topic()), o, b.Resource)?.System;

        /// <summary>The first two blocks, Situation and Mission; returns the y under them.</summary>
        int Story(in Orders o, Brief b, int x, int y, int w)
        {
            var main = b.Main;

            // 1 Situation
            y = Head(Blocks[0], x, y, w);
            var words = UiWords.WrapChars("\"" + (b.IsMain ? main.Ask : MissionsFeature.Line(view.Data, b.Tuning, o.Active[b.Index])) + "\"", (w - 4 * t) / (UiFont.Advance * t));
            Kit.Text(Pane, "Earth Station Control / relay " + MissionsFeature.Delay(MissionsFeature.Relay(b.Tuning, Leads(o, b))), x, y, Palette.Dim, t);
            y += 11 * t;
            for (int i = 0; i < words.Count; i++) { Kit.Text(Pane, words[i], x, y, Palette.White, t); y += 11 * t; }
            y += 4 * t;

            // 2 Mission
            y = Head(Blocks[1], x, y, w);
            string say, count; int have, need;
            if (b.Deliver)
            {
                var onWay = !main.Loads || o.Progress >= 1;   // a find has nothing to load
                say = !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load " + main.Cargo + " at " + b.Station : "Carry " + main.Cargo + " to " + main.Goal.Who;
                count = !onWay ? "not loaded" : MissionsView.InSystem(view, main) && Sim.World.Bodies.Has(view.Player) ? MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, main.To(o.Progress)) : "in " + main.Goal.Where;
                have = o.Progress; need = main.Marks.Length > 0 ? main.N : 2;   // half: aboard, full: handed over (the mission is then done)
            }
            else if (b.Carry)
            {
                say = !b.Aboard ? "Load " + b.N + " " + ResName(b.Resource) + " at " + b.Tuning.From : "Carry to " + b.Route?.Station + " in " + b.Route?.Name;
                count = b.Aboard ? "aboard" : "not loaded"; have = b.Aboard ? 1 : 0; need = 2;
            }
            else if (b.Hunt) { say = Capital(main.Objective(b.Resource == null ? null : ResName(b.Resource))); count = main.Kind == MainMission.Escape ? (o.Progress == 0 ? "wake a pack" : "get away") : o.Progress + " / " + b.N; have = o.Progress; need = b.N; }
            else   // two halves, each with its count and bar: pick up, then deliver
            {
                var picked = Picked(o, chosen);
                y = Half("Pick up " + b.N + " " + ResName(b.Resource), picked, b.N, x, y, w) + 4 * t;
                say = "Deliver to " + b.Station; count = (b.N - b.Left) + " / " + b.N; have = b.N - b.Left; need = b.N;
            }
            var cols = Mathf.Max(8, w / (UiFont.Advance * t));
            var sayLines = UiWords.WrapChars(say, cols - count.Length - 2);
            for (int i = 0; i < sayLines.Count; i++) { Kit.Text(Pane, sayLines[i], x, y, Palette.White, t); y += 11 * t; }
            Kit.Text(Pane, count, x + w, y - 11 * t, Palette.ChosenText, t, 1);
            var step = b.IsMain ? MissionsFeature.OpenStep(view.Data, o) : null;
            if (step != null) { foreach (var line in UiWords.WrapChars("Now: " + step.Do, cols)) { Kit.Text(Pane, line, x, y, Palette.Dim, t); y += 11 * t; } }
            Progress(Pane, x, y, w, 4 * t, have, need);
            return y + 8 * t;
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        int Half(string say, int have, int need, int x, int y, int w)
        {
            Kit.Text(Pane, say, x, y, Palette.White, t);
            Kit.Text(Pane, have + " / " + need, x + w, y, have >= need ? Palette.Good : Palette.ChosenText, t, 1);
            Progress(Pane, x, y + 11 * t, w, 4 * t, 0, need, have);
            return y + 17 * t;
        }

        /// <summary>The other three blocks, Conditions, Support and Payment; returns the y under Payment.</summary>
        int Terms(in Orders o, Brief b, int x, int y, int w)
        {
            var main = b.Main;

            // 3 Conditions
            y = Head(Blocks[2], x, y, w);
            var found = b.IsMain && main.Salvaged ? Resource.Find(view.Data, main.Resource).Where : null;   // salvage: who carries it
            var zone = b.IsMain ? found ?? main.Where : b.Route != null ? b.Route.Name : MissionsView.Source(view, view.Data.Get(MainMission.Topic()), o, b.Resource)?.Name;
            y = Row("Time", "No time limit", x, y, w);
            y = zone != null ? Row("Zone", zone + (b.Hunt && main.Kind != MainMission.Sell ? ", enemies" : b.Deliver || b.Carry ? ", the way there" : found != null ? "" : ", ore"), x, y, w) : Row("Zone", "None", x, y, w, Palette.Dim);
            var needs = b.IsMain ? Readiness.Of(main, o) : Readiness.Of(b.Tuning, o.Active[b.Index]);
            var lv = System.Math.Max(needs.Level, b.IsMain ? main.Rec : b.Tuning.Rec);
            y = lv > 0 ? Row("Level", "Level " + lv, x, y, w) : Row("Level", "None", x, y, w, Palette.Dim);
            y += 4 * t;

            // 4 Support
            y = Head(Blocks[3], x, y, w);
            var best = b.IsMain ? main.BestShip : b.Tuning.BestShip;
            y = best.Length > 0 ? Row("Best ship", best, x, y, w) : Row("Best ship", "Any", x, y, w);
            var ready = Check(o, b.Key);
            if (b.Hunt) y = Row("Hand in", main.Kind == MainMission.Sell ? "Sell at any station" : main.Drives ? "None, it counts by itself" : main.Hunts ? "None, kills count" : "None, get away", x, y, w, Palette.Dim);
            else if (b.Deliver) y = Row("Hand in", (main.Loads ? b.Station + ", then " : "") + main.Goal.Who, x, y, w);
            else if (b.Carry) y = Row("Hand in", b.Tuning.From + ", then " + b.Route?.Station, x, y, w);
            else
            {
                y = Row("Hand in", b.Station, x, y, w);
                var held = Held.Count(Sim.World, view.Player, b.Resource);
                y = Row(b.IsMain && main.Salvaged ? "In salvage" : "In the hold", held + " " + ResName(b.Resource), x, y, w, held > 0 ? Palette.Good : Palette.Dim);
            }
            y = ReadyLines(ready, x, y, w);
            y += 4 * t;

            // 5 Payment
            y = Head(Blocks[4], x, y, w);
            var gift = b.IsMain ? main.GivesName : null;
            int vx = x + UiFont.WidthUnits("Technology", t) + 8 * t;
            Kit.Text(Pane, "Lode", x, y + 2 * t, Palette.Dim, t);
            if (b.Lode > 0) Kit.Text(Pane, b.Lode + UiWords.LD, vx, y, Palette.Lode, 2 * t); else Kit.Text(Pane, "None", vx, y + 2 * t, Palette.Dim, t);
            y += 19 * t;
            y = b.Antimatter > 0 ? Row("Antimatter", "+" + b.Antimatter, x, y, w, Palette.AntimatterText) : Row("Antimatter", "None", x, y, w, Palette.Dim);
            var xp = b.IsMain ? main.Xp : b.Tuning.Xp;
            y = xp > 0 ? Row("XP", "+" + xp, x, y, w, Palette.Good) : Row("XP", "None", x, y, w, Palette.Dim);
            if (b.IsMain && main.Extra != null) y = Row("Also", main.Extra, x, y, w, Palette.Good);
            return gift == null ? Row("Technology", "None", x, y, w, Palette.Dim) : Row("Technology", main.Secret || b.Deliver && o.Progress < 1 ? "???" : gift, x, y, w, Palette.Good);
        }

        /// <summary>The keys of an order, in their order: Hand in (Load), Set course, Track, Drop. A hunt has nothing to hand in: its kills count by themselves.</summary>
        List<Act> Keys(in Orders o, Brief b)
        {
            var keys = new List<Act>();
            var key = b.Key; var hunt = b.Hunt; var station = b.Station; var index = b.Index;
            var main = b.Main; var deliver = b.Deliver;
            if (!hunt)
            {
                var can = MissionsView.Answers(view, Sim, view.Player, o, key);
                keys.Add(new Act { Label = deliver && main.Loads || b.Carry && !b.Aboard ? "Load" : b.Carry ? "Hand over" : "Hand in", Click = () => Send(MissionsFeature.GiveOf(key)), Enabled = can, On = can });
            }
            var toPlace = deliver && (!main.Loads || o.Progress >= 1) && MissionsView.InSystem(view, main);   // the parts are aboard: the miners, else the station first
            var place = toPlace ? main.To(o.Progress).At : (Vec2?)null;
            keys.Add(new Act { Label = "Set course", Click = () => SetCourse(key, place, hunt ? null : station) });
            var tracked = o.Track == key;
            var taking = b.IsMain && MissionsFeature.OpenStep(view.Data, o)?.Check == MissionStep.Took;   // the chain's first step: the key that takes the order says so
            keys.Add(new Act { Label = tracked ? "On HUD" : taking ? "Take" : "Track", Click = () => Send(MissionsFeature.TrackOf(tracked ? null : key)), On = tracked });
            if (b.IsMain && MissionsFeature.OpenStep(view.Data, o) != null) keys.Add(new Act { Label = "Skip lesson", Click = () => Send(MissionsFeature.Skip) });   // a teaching step is open: the comms card's Skip, kept here
            if (!b.IsMain) keys.Add(new Act { Label = "Drop", Click = () => Send(MissionsFeature.DropOf(index)) });
            return keys;
        }
    }
}
