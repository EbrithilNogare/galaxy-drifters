using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The plate of a system on the Galaxy level (decisions: round 5 pick "05 Hex plate", docs/design/03-universe-zones.md → Galaxy): a solid plate pointed left and right beside the star with its name and zone, a row of small plates under it, one fact each
    /// (who holds it, the two ores and how rich the rocks are, the enemies, the rule, how many orders, where it is from you, the jump links), the orders of the system and the way there, and the Jump key (Look closer in the system you are in) with the reason it cannot be pressed.
    /// It stands on the side of the star with the most room, or in its column on a low stage (<see cref="PlacePlate"/>), and takes away the names of the other stars it would touch. A galaxy with no charts is "Unknown star" and a note.</summary>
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

        /// <summary>The names of the stars drawn (and "You are here"), where they stand: the plate takes away those it would touch.</summary>
        readonly List<(UiText text, Rect rect, int system)> starNames = new List<(UiText, Rect, int)>();

        /// <summary>The flags drawn, where they stand: the plate keeps off them where it can.</summary>
        readonly List<Rect> flagRects = new List<Rect>();

        float Fs => big ? 2f : 1f;
        int FactH => Mathf.RoundToInt(UiFont.Cap * Fs + 12);
        static readonly Color32 Solid = Palette.Hex("#06141cff");

        /// <summary>A small plate: a coloured icon (or none) and one fact in <paramref name="ink"/>.</summary>
        Piece Fact(string name, string text, Color32 ink, Color32 edge, string icon = null, Color32? iconInk = null)
        {
            int h = FactH, border = Frames.PlateBorder(h);
            float iconW = icon != null ? h - 4 : 0f, size = Fs;
            var w = Mathf.Max(Frames.PlateMinWidth(h), UiFont.WidthUnits(text, size) + 2 * border + 6 + iconW);
            return new Piece(w, h, (parent, at) =>
            {
                var plate = Kit.Plate(parent, at.X, at.Y, w, h, new FrameStyle(Palette.A(edge, .85f), Solid));
                plate.name = name; plate.raycastTarget = false;   // a tap falls through to the star beneath
                float x = border + 3;
                if (icon != null) { Kit.Icon(plate.transform, icon, x + (h - 8) / 2f, h / 2f, (h - 8f) / Icons.Size).color = iconInk ?? ink; x += h - 4; }
                Kit.Text(plate.transform, text, x, (h - UiFont.Cap * size) / 2f, ink, size);
            }) { Name = name };
        }

        /// <summary>The big plate with the name and, under it, the zone (in its colour) and the kind of system.</summary>
        Piece Head(string name, string line, Color32 lineInk)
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
                if (line.Length > 0) Kit.Text(plate.transform, line, border + 6, pad + UiFont.Cap * ns + pad * .8f, lineInk, fs);
            }, true);
        }

        void SystemPlate(int s)
        {
            var node = plan.Systems[s];
            var gal = plan.Galaxies[plan.GalaxyIndex(node.Galaxy)];
            var list = new List<Piece>();
            if (!Charted(gal))
            {
                list.Add(Head("Unknown star", "", Palette.Dim));
                list.Add(Fact("Fact Uncharted", tune.UnchartedNote, Palette.Dim, Palette.Dim));
            }
            else
            {
                var known = view.Hud.TryZone(node.Zone, out var zone);
                list.Add(Head(node.Name, (known ? zone.Name + "  \u00B7  " : "") + tune.Kind(node.Kind), known ? zone.Color : Palette.Label));
                Facts(list, s, node);
                OrderPlates(list, s);
                Links(list, s);
            }
            list.Add(Actions(s, node));
            PlacePlate(s, list);
        }

        void Facts(List<Piece> list, int s, StarNode node)
        {
            var edge = Palette.Holo;
            if (node.IsHole) list.Add(Fact("Fact Sealed", "The way on is sealed", Palette.LodeText, Palette.Lode));
            else
            {
                list.Add(Fact("Fact Owner", "Held by " + tune.Owner(node.Owner), Palette.Text, edge));
                foreach (var o in node.Ores) list.Add(Fact("Fact Ore " + o, OreName(o), Color32.Lerp(OreColour(o), Palette.White, .45f), OreColour(o), "Ore", OreColour(o)));
                list.Add(Fact("Fact Rich", (big ? "x" : "Rocks x") + node.Rich.ToString("0.#", CultureInfo.InvariantCulture), Palette.GoldText, Palette.Gold));
            }
            var foes = view.Hud.FoesOf(node.Id);
            var danger = SystemFacts.Danger(foes, tune);
            for (var kinds = 2; danger.Length > 0 && kinds > 0 && UiFont.WidthUnits(danger, Fs) + 60 > PlateMaxWidth; kinds--) danger = SystemFacts.Danger(foes, tune, kinds);
            if (danger.Length > 0) list.Add(Fact("Fact Danger", danger, Palette.Bad, Palette.Bad, "Hunt", Palette.Bad));
            if (node.Rule.Length > 0) list.Add(Fact("Fact Dangers", tune.RuleName(node.Rule), Palette.AmberInk, Palette.Amber, RuleIcon(node.Rule), Palette.Amber));
            var orders = orderFlags.FindAll(f => f.System == node.Id).Count;
            if (orders > 0) list.Add(Fact("Fact Orders", orders + (orders == 1 ? " order" : " orders"), Palette.ChosenText, Palette.Chosen));
            if (s == here) list.Add(Fact("Fact Here", "You are here", Palette.Holo, Palette.Holo));
            else
            {
                var jumps = here >= 0 ? MapPlan.Jumps(plan.Route(here, s)) : -1;
                list.Add(Fact("Fact Jumps", jumps < 0 ? "Another galaxy" : jumps + (jumps == 1 ? " jump away" : " jumps away"), jumps < 0 ? Palette.Dim : Palette.Holo, edge));
            }
        }

        /// <summary>The jump links in one plate: the names of the neighbours that fit, "+n" for the rest.</summary>
        void Links(List<Piece> list, int s)
        {
            var text = "";
            var hidden = 0;
            foreach (var n in plan.Neighbours(s))
            {
                if (n < 0) continue;
                var next = text + (text.Length > 0 ? ", " : "") + plan.Systems[n].Name;
                if (text.Length > 0 && UiFont.WidthUnits(next + " +9", Fs) + 60 > PlateMaxWidth) hidden++; else text = next;
            }
            if (text.Length > 0) list.Add(Fact("Fact Links", text + (hidden > 0 ? " +" + hidden : ""), Palette.Menu, Palette.Holo, "Jump", Palette.Dim));
        }

        static string RuleIcon(string rule) => rule == "radiation" ? "Shield" : rule == "heat" ? "Speed" : "Star";

        /// <summary>One plate for each order of the system (three on a desktop, two on a phone) and the way there.</summary>
        void OrderPlates(List<Piece> list, int s)
        {
            var id = plan.Systems[s].Id;
            var local = orderFlags.FindAll(f => f.System == id);
            if (local.Count == 0) return;
            int most = big ? 2 : 3;
            for (var i = 0; i < local.Count && i < most; i++)
            {
                var o = local[i];
                list.Add(Fact("Order " + o.Order, o.Title, o.Tracked ? Palette.White : Palette.Menu, FlagColour(o.Kind), FlagIcon(o.Kind), FlagColour(o.Kind)));
            }
            if (local.Count > most) list.Add(Fact("Fact More", "+" + (local.Count - most) + " more", Palette.Dim, Palette.Dim));
            if (s == here) return;
            var jumps = here >= 0 ? MapPlan.Jumps(plan.Route(here, s)) : -1;
            var words = jumps < 0 ? "No way from here: another galaxy." : "Route: " + jumps + (jumps == 1 ? " jump, 1 fuel cell" : " jumps, " + jumps + " fuel cells");
            list.Add(Fact("Fact Route", words, jumps < 0 ? Palette.Bad : Palette.ChosenText, jumps < 0 ? Palette.Bad : Palette.Chosen));
        }

        /// <summary>The key row: Look closer in the system you are in, else the Jump key that cannot be pressed (yet) and the reason beside it.</summary>
        Piece Actions(int s, StarNode node)
        {
            int bh = big ? tapMin : 28;
            var label = s == here ? "Look closer" : "Jump";
            var kw = Kit.KeyWidth(label, Fs, bh * 2);
            string note = null;
            if (s != here)
            {
                var sim = view.Driver.Sim;
                note = (sim != null ? view.Hud.JumpNote?.Invoke(sim, view.Player, node.Id) : null) ?? tune.JumpNote;   // the jump feature says why; without it the Map's own words
            }
            var lines = note == null ? null : UiWords.Wrap(note, PlateMaxWidth - kw - 6 - 14, Fs);
            var noteW = 0f;
            if (lines != null) foreach (var l in lines) noteW = Mathf.Max(noteW, UiFont.WidthUnits(l, Fs) + 14);
            var lineH = UiFont.Cap * Fs + 2 * Fs;
            var h = Mathf.Max(bh, lines == null ? 0f : lines.Count * lineH + 10);
            return new Piece(note == null ? kw : kw + 6 + noteW, h, (parent, at) =>
            {
                var key = Kit.Button(parent, at.X, at.Y, kw, bh, label, s == here ? (UnityEngine.Events.UnityAction)(() => Show(MapState.System)) : () => { }, Fs);
                if (s != here) key.Interactable = false;
                if (note == null) return;
                var card = Kit.Cut(parent, at.X + kw + 6, at.Y, noteW, h, 4, new FrameStyle(Palette.A(Palette.Bad, .7f), Solid));
                card.name = "Jump note"; card.raycastTarget = false;
                for (var i = 0; i < lines.Count; i++) Kit.Text(card.transform, lines[i], 8, 5 + i * lineH, Palette.Bad, Fs);
            }, true);
        }

        /// <summary>How wide the plate may be (units): its column on a low stage, else wider on a phone, where the text is bigger.</summary>
        float PlateMaxWidth => Low ? MapGeometry.PlateColumn(W, H, Keys).W : big ? Mathf.Min(W * .42f, 340) : Mathf.Min(W * .4f, 340);
    }
}
