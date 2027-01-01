using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The plate of a system on the Universe (the user's picks "05 Hex plate" and "Four answers", docs/design/03-universe-zones.md → Map screen): a solid plate pointed left and right beside the star with its
    /// name and zone, under it one card whose lines answer what a player asks (can I go, what is there, who is there, what do I have to do) and two keys: Set course (<see cref="SetCourse"/>; Look closer in the system you
    /// are in) and More, which opens who holds it, the kinds of enemies, the kind of system and the jump links. White says it, grey explains it, orange is yours, red only where they attack on sight.
    /// It stands on the side of the star with the most room, or in its column on a low stage (<see cref="PlacePlate"/>), and takes away the names of the other stars it would touch.</summary>
    public sealed partial class MapScreen
    {
        /// <summary>One thing of a plate: its size and how it draws itself at its place (<see cref="X"/>, <see cref="Y"/> in the plate's box) in a parent.</summary>
        sealed class Piece
        {
            public float X, Y;
            public readonly float W, H;
            public readonly bool Own;
            public string Name = "";
            public readonly Action<Transform, Piece> Draw;
            public Piece(float w, float h, Action<Transform, Piece> draw, bool own = false) { W = w; H = h; Draw = draw; Own = own; }
        }

        /// <summary>Pictures and tests: every galaxy is charted (the data's Ember Reach is not yet, and its Kilns have a rule to show).</summary>
        public bool SeeAll { get; set; }

        bool Charted(Galaxy g) => SeeAll || g.Charted;

        /// <summary>The flags drawn, where they stand: the plate keeps off them where it can.</summary>
        readonly List<Rect> flagRects = new List<Rect>();

        float Fs => big ? 2f : 1f;
        static readonly Color32 Solid = Palette.Hex("#06141cff");

        /// <summary>One line of the card: an icon (or a grey word) at the left, what it says, and what explains it at the right end.</summary>
        sealed class Line
        {
            public string Name, Icon, Label = "", Text, Right = "";
            public Color32 Ink = Palette.White, RightInk = Palette.Dim, IconInk = Palette.Label;
            /// <summary>The first line of a group: a thin rule stands over it.</summary>
            public bool Group;
            /// <summary>It begins at the card's edge, with no room for an icon.</summary>
            public bool Flush;
            /// <summary>What goes first when the card is too tall for the stage (0: never).</summary>
            public int Spare;
        }

        /// <summary>The big plate with the name and, under it, the zone in grey.</summary>
        Piece Head(string name, string line)
        {
            float ns = big ? 2.6f : 1.5f, fs = Fs, pad = big ? 8 : 6;
            var h = Mathf.RoundToInt(UiFont.Cap * ns + pad * 2 + (line.Length > 0 ? UiFont.Cap * fs + pad * .8f : 0f));
            var border = Frames.PlateBorder(h);
            var w = Mathf.Max(UiFont.WidthUnits(name, ns), UiFont.WidthUnits(line, fs)) + 2 * border + 12;
            return new Piece(w, h, (parent, at) =>
            {
                var plate = Kit.Plate(parent, at.X, at.Y, w, h, new FrameStyle(Palette.Chosen, Palette.Hex("#2e1a0aff")));
                plate.name = "Plate"; plate.raycastTarget = false;
                Kit.Text(plate.transform, name, border + 6, pad, Palette.ChosenText, ns);
                if (line.Length > 0) Kit.Text(plate.transform, line, border + 6, pad + UiFont.Cap * ns + pad * .8f, Palette.Label, fs);
            }, true);
        }

        void SystemPlate(int s)
        {
            var node = plan.Systems[s];
            var charted = Charted(plan.Galaxies[plan.GalaxyIndex(node.Galaxy)]);
            var route = here >= 0 && s != here ? plan.Route(here, s) : null;
            var next = route != null && route.Length > 1 ? plan.Systems[route[1]].Id : null;   // the neighbour the way there begins with
            var lines = new List<Line>();
            if (!charted) lines.Add(new Line { Name = "Uncharted", Text = tune.UnchartedNote, Ink = Palette.Dim });
            else if (st.Goods && Goods(lines, node)) { }
            else
            {
                Answers(lines, s, node, next, route);
                if (st.More && !big) More(lines, s, node);
            }
            var list = new List<Piece> { Head(charted ? node.Name : "Unknown star", charted && view.Hud.TryZone(node.Zone, out var zone) ? zone.Name : "") };
            var keys = Actions(s, charted, next);
            float room = H - 16f - list[0].H - (keys == null ? 0f : keys.H) - 8f;
            var over = new List<Line>();
            Fit(lines, room, over);
            if (big && charted && st.More && !st.Goods)   // a phone has no room for both: More turns the card over, first to what the front had no room for
            {
                lines = over;
                foreach (var l in lines) l.Group = false;
                More(lines, s, node);
                Fit(lines, room, null);
            }
            list.Add(LinesCard(lines, keys == null ? 0f : keys.W));
            if (keys != null) list.Add(keys);
            PlacePlate(s, list);
        }

        /// <summary>What a player asks of a system: the way there, what is there, who is there, what do I have to do there.</summary>
        void Answers(List<Line> into, int s, StarNode node, string next, int[] route)
        {
            var sim = view.Driver.Sim;
            if (s == here) into.Add(new Line { Name = "Here", Icon = "Jump", Text = "You are here" });
            else if (next == null) into.Add(new Line { Name = "Jumps", Icon = "Jump", Text = "Another galaxy", Ink = Palette.Dim });
            else
            {
                var jumps = MapPlan.Jumps(route);
                var free = sim != null && Perks.Has(sim.World, view.Player, BigPerk.FreeJumps);
                var way = new Line { Name = "Jumps", Icon = "Jump", Text = jumps + (jumps == 1 ? " jump" : " jumps"), Right = free ? "" : jumps + (jumps == 1 ? " fuel cell" : " fuel cells") };
                into.Add(way);
                var why = sim != null ? view.Hud.JumpNote?.Invoke(sim, view.Player, next) : null;
                if (big && why != null && why.IndexOfAny(new[] { '.', ':' }) is var end && end > 0) why = why.Substring(0, end);   // a phone has room for its first words, beside the jumps when they fit
                if (big && why != null && IconRoom + UiFont.WidthUnits(way.Text, Fs) + 8f * Fs + UiFont.WidthUnits(why, Fs) <= PlateMaxWidth - 2f * CardPad) { way.Right = why; why = null; }
                if (!big && !free && sim?.World.Find<Cells>() is { } cells && cells.Has(view.Player)) way.Right += ", you have " + cells.Get(view.Player).Count;
                if (why != null) foreach (var words in UiWords.Wrap(why, PlateMaxWidth - 2 * CardPad - IconRoom, Fs)) into.Add(new Line { Name = "Why", Text = words, Ink = Palette.Dim });
            }
            if (node.IsHole)   // where it leads and what opens it
            {
                var icon = "Lock";
                foreach (var words in UiWords.Wrap(node.Hole, PlateMaxWidth - 2 * CardPad - IconRoom, Fs)) { into.Add(new Line { Name = "Hole", Icon = icon, Text = words }); icon = null; }
            }
            else if (node.Ores.Length > 0)
            {
                var ores = "";
                foreach (var o in node.Ores) ores += (ores.Length > 0 ? ", " : "") + OreName(o);
                into.Add(new Line { Name = "Ores", Icon = "Ore", Text = ores, Right = (big ? "x" : "rocks x") + node.Rich.ToString("0.#", CultureInfo.InvariantCulture), Spare = 2 });
            }
            var stations = view.Hud.StationsOf(node.Id);
            if (stations != null)   // null: a system the game cannot build yet, so nothing is known of who lives there
            {
                if (stations.Length > 0) into.Add(new Line { Name = "Station", Icon = "Dock", Text = string.Join(", ", stations), Spare = 3 });
                var who = SystemFacts.Who(view.Hud.FoesOf(node.Id), tune);
                var red = who.Length > 0 && tune.AttackOnSight(node.Zone);
                into.Add(new Line { Name = "Foes", Icon = "Hunt", Text = who.Length > 0 ? who : "Nobody hostile", Right = who.Length > 0 ? tune.FoeWord(node.Zone, big) : tune.QuietWord(node.Zone),
                    Ink = red ? Palette.Bad : Palette.White, RightInk = red ? Palette.Bad : Palette.Dim, IconInk = red ? Palette.Bad : Palette.Label });
            }
            if (node.Rule.Length > 0) into.Add(new Line { Name = "Rule", Icon = RuleIcon(node.Rule), Text = tune.RuleName(node.Rule) });
            var local = orderFlags.FindAll(f => f.System == node.Id);
            int most = big ? 2 : 3;
            for (var i = 0; i < local.Count && i < most; i++)
                into.Add(new Line { Name = "Order " + local[i].Order, Icon = FlagIcon(local[i].Kind), Text = local[i].Title, Ink = Palette.ChosenText, IconInk = Palette.Chosen, Group = i == 0, Spare = i == 0 ? 0 : 1 });
            if (local.Count > most) into[into.Count - 1].Right = "+" + (local.Count - most) + " more";
        }

        /// <summary>What waits behind More.</summary>
        void More(List<Line> into, int s, StarNode node)
        {
            void Add(string label, string text) { if (text.Length > 0) into.Add(new Line { Name = label, Label = label, Text = text, Group = label == "Held by" && into.Count > 0, Spare = 4 }); }
            Add("Held by", tune.Owner(node.Owner));
            if (view.Hud.TryZone(node.Zone, out var zone))
            {
                var name = zone.Name;
                foreach (var words in UiWords.Wrap(zone.Rule, PlateMaxWidth - 2 * CardPad - LabelRoom, Fs)) { Add(name, words); name = " "; }
            }
            var label = "Who";
            foreach (var words in UiWords.Wrap(SystemFacts.Danger(view.Hud.FoesOf(node.Id), tune), PlateMaxWidth - 2 * CardPad - LabelRoom, Fs)) { Add(label, words); label = " "; }
            Add("Kind", tune.Kind(node.Kind));
            Add("Jumps to", LinkNames(s));
        }

        /// <summary>The names of the neighbours that fit in a line, "+n" for the rest.</summary>
        string LinkNames(int s)
        {
            var text = "";
            var hidden = 0;
            foreach (var n in plan.Neighbours(s))
            {
                if (n < 0) continue;
                var more = text + (text.Length > 0 ? ", " : "") + plan.Systems[n].Name;
                if (text.Length > 0 && UiFont.WidthUnits(more + " +9", Fs) > PlateMaxWidth - 2 * CardPad - LabelRoom) hidden++; else text = more;
            }
            return text + (hidden > 0 ? " +" + hidden : "");
        }

        static string RuleIcon(string rule) => rule == "radiation" ? "Shield" : rule == "heat" ? "Speed" : "Star";

        float CardPad => big ? 8f : 10f;
        float LineH => UiFont.Cap * Fs + (big ? 9f : 10f);
        float IconRoom => UiFont.Cap * Fs + (big ? 14f : 14f);
        float LabelRoom => UiFont.WidthUnits("Jumps to", Fs) + 12f * Fs;
        const float GroupGap = 6f;

        float CardHeight(List<Line> lines)
        {
            var h = 2f * CardPad + lines.Count * LineH;
            foreach (var l in lines) if (l.Group) h += GroupGap;
            return h;
        }

        /// <summary>Takes away the lines the player misses least until the card is no higher than <paramref name="room"/>, into <paramref name="over"/> (null: gone) in their order.</summary>
        void Fit(List<Line> lines, float room, List<Line> over)
        {
            var all = lines.ToArray();
            while (CardHeight(lines) > room)
            {
                int at = -1;
                for (var i = 0; i < lines.Count; i++) if (lines[i].Spare > 0 && (at < 0 || lines[i].Spare >= lines[at].Spare)) at = i;
                if (at < 0) break;
                lines.RemoveAt(at);
            }
            if (over != null) foreach (var l in all) if (!lines.Contains(l)) over.Add(l);
        }

        /// <summary>A text cut to a width, with dots when it does not fit.</summary>
        static string Cut(string text, float width, float size)
        {
            if (UiFont.WidthUnits(text, size) <= width) return text;
            var n = text.Length;
            while (n > 1 && UiFont.WidthUnits(text.Substring(0, n).TrimEnd() + "...", size) > width) n--;
            return text.Substring(0, n).TrimEnd() + "...";
        }

        /// <summary>The card of the lines, as wide as the widest of them (at least <paramref name="atLeast"/>, the keys under it); an explanation with no room beside its line is left out.</summary>
        Piece LinesCard(List<Line> lines, float atLeast)
        {
            float fs = Fs, gap = 8f * fs, inner = atLeast - 2f * CardPad, most = PlateMaxWidth - 2f * CardPad;
            float Start(Line l) => l.Flush ? 0f : l.Label.Length > 0 ? LabelRoom : IconRoom;
            foreach (var l in lines)
            {
                float text = Start(l) + UiFont.WidthUnits(l.Text, fs), all = text + (l.Right.Length > 0 ? gap + UiFont.WidthUnits(l.Right, fs) : 0f);
                inner = Mathf.Max(inner, all <= most ? all : Mathf.Min(text, most));
            }
            float w = inner + 2f * CardPad, h = CardHeight(lines);
            return new Piece(w, h, (parent, at) =>
            {
                var card = Kit.Cut(parent, at.X, at.Y, w, h, 6, new FrameStyle(Palette.A(Palette.Holo, .55f), Solid));
                card.name = "Answers"; card.raycastTarget = false;   // a tap falls through to the star beneath
                var y = CardPad;
                foreach (var l in lines)
                {
                    if (l.Group)
                    {
                        var rule = Kit.Rect("Group", card.transform, CardPad, y + GroupGap / 2f - 1f, inner, big ? 1f : 1.5f).gameObject.AddComponent<Image>();
                        rule.color = Palette.A(Palette.Holo, .35f); rule.raycastTarget = false;
                        y += GroupGap;
                    }
                    var row = Kit.Rect("Line " + l.Name, card.transform, CardPad, y, inner, LineH);
                    float ty = (LineH - UiFont.Cap * fs) / 2f, x = Start(l), side = UiFont.Cap * fs + 5f;
                    if (l.Icon != null) Kit.Icon(row, l.Icon, side / 2f, LineH / 2f, side / Icons.Size).color = l.IconInk;
                    if (l.Label.Length > 0) Kit.Text(row, l.Label, 0f, ty, Palette.Label, fs);
                    Kit.Text(row, Cut(l.Text, inner - x, fs), x, ty, l.Ink, fs);
                    if (l.Right.Length > 0 && x + UiFont.WidthUnits(l.Text, fs) + gap / 2f + UiFont.WidthUnits(l.Right, fs) <= inner + 1f) Kit.Text(row, l.Right, inner, ty, l.RightInk, fs, 1f);
                    y += LineH;
                }
            }, true);
        }

        /// <summary>The keys under the card: Look closer in the system you are in, Jump there where the skill Earth and back leads, else Set course (dimmed while no jump arc leads that way), Goods where a station sells something (MapGoods.cs), and More; null when there is nothing to press.</summary>
        Piece Actions(int s, bool charted, string next)
        {
            int bh = big ? tapMin : 28;
            var sim = view.Driver.Sim;
            var far = sim != null && s != here && view.Hud.FarJump?.Invoke(sim, view.Player) == plan.Systems[s].Id;   // the skill Earth and back leads there
            var go = s == here ? "Look closer" : far ? "Jump there" : next != null && view.Hud.JumpCourse != null ? "Set course" : null;
            var more = charted ? st.More ? "Less" : "More" : null;
            var sells = charted && Sells(plan.Systems[s]) ? "Goods" : null;
            if (go == null && more == null) return null;
            var course = next != null && sim != null ? view.Hud.JumpCourse?.Invoke(sim, view.Player, next) : null;   // no jump feature: no key
            float gw = go == null ? 0f : Kit.KeyWidth(go, Fs, bh * 2), mw = more == null ? 0f : Mathf.Max(Kit.KeyWidth("More", Fs, bh), Kit.KeyWidth("Less", Fs, bh)), sw = sells == null ? 0f : Kit.KeyWidth(sells, Fs, bh) + 6f, gap = go != null && more != null ? 6f : 0f;
            return new Piece(gw + gap + sw + mw, bh, (parent, at) =>
            {
                if (go != null)
                {
                    var key = Kit.Button(parent, at.X, at.Y, (int)gw, bh, go, s == here ? (UnityEngine.Events.UnityAction)(() => Show(MapState.System)) : far ? FarJump : () => SetCourse(next), Fs);
                    key.Interactable = s == here || far || course.HasValue;
                    key.SetOn(key.Interactable);
                }
                if (sells != null) Kit.Button(parent, at.X + gw + gap, at.Y, (int)(sw - 6f), bh, sells, () => { st.Goods = !st.Goods; st.More = false; Build(); }, Fs).SetOn(st.Goods);
                if (more != null) Kit.Button(parent, at.X + gw + gap + sw, at.Y, (int)mw, bh, more, () => { st.More = !st.More; st.Goods = false; Build(); }, Fs);
            }, true);
        }

        /// <summary>Starts the jump of the skill Earth and back and closes the Map: the jump panel shows the charge.</summary>
        void FarJump() { view.Hud.FarPress?.Invoke(); ScreenRemote.Open?.Invoke("", -1f, null); }

        /// <summary>Sends the ship to the jump arc that faces the neighbour <paramref name="next"/> (a flight order as a tap gives it: any press on space ends it) and shows the course on the chart of the system you are in.</summary>
        void SetCourse(string next)
        {
            var sim = view.Driver.Sim;
            if (sim == null || !(view.Hud.JumpCourse?.Invoke(sim, view.Player, next) is { } to)) return;
            sim.Send(new Command(Commands.MoveTo, view.Player, to));
            Show(MapState.System);
        }

        /// <summary>How wide the plate may be (units): its column on a low stage, else wider on a phone, where the text is bigger.</summary>
        float PlateMaxWidth => Low ? MapGeometry.PlateColumn(W, H, Keys).W : big ? Mathf.Min(W * .42f, 340) : Mathf.Min(W * .4f, 340);
    }
}
