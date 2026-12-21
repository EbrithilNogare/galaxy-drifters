using GD.Features.Map.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>The ten system labels. Every one says the same things: name, star, kind, zone (its colour and first rule), ores and richness, ships now, the station, and the jumps from you.</summary>
    public static partial class SysLabelR5
    {
        static readonly FrameStyle Glass = FrameStyle.Screen;   // solid: the stars and names behind a label never show through it

        /// <summary>01 Marker brackets: the ship marker's four corners round the star (the GUI's "this one"), the words beside it on the map itself with a dark rim, no panel.</summary>
        static void MarkerBrackets(C c)
        {
            var p = c.P; float k = c.Ts, b = 30 * k, x = c.S.x - b / 2f - 250 * k, y = c.S.y - 100 * k;
            Kit.Brackets(p, c.S.x - b / 2f, c.S.y - b / 2f, (int)b, (int)b, (int)(8 * k), Palette.Chosen, c.Big ? 2 : 1);
            LabMenuR5.Elbow(p, new Vector2(x + 236 * k, y + 8 * k), new Vector2(c.S.x - b / 2f + 1, c.S.y - b / 2f), Palette.A(Palette.Chosen, .7f), true);
            T(c, p, c.F.Name.ToUpperInvariant(), x, y, Palette.ChosenText, 1.8f, 0, TextLook.Rim);
            y += 18 * k;
            T(c, p, c.F.Zone, x, y, c.F.ZoneColour, 1, 0, TextLook.Rim);
            T(c, p, c.F.Star + ", " + c.F.Kind, x + UiFont.WidthUnits(c.F.Zone, k) + 8 * k, y, Palette.Menu, 1, 0, TextLook.Rim);
            y += 12 * k;
            OreDots(c, p, x, y);
            y += 12 * k;
            T(c, p, ShipsLine(c.F) + "  ·  " + c.F.Station + "  ·  " + JumpsLine(c), x, y, Palette.Dim, 1, 0, TextLook.Rim);
            y += 14 * k;
            Key(c, p, x, y, UiFont.WidthUnits("Look closer", k) + 24 * k, "Look closer");
        }

        /// <summary>02 Ring readout: a thin ring round the star, the zone's colour as an arc on it, and one fact at each hour: the name at twelve, ores at three, ships and station at six, the zone at nine.</summary>
        static void RingReadout(C c)
        {
            var p = c.P; float k = c.Ts, r = 46 * k;
            LabMenuR5.Img(p, Frames.Ring(.03f), c.S.x - r, c.S.y - r, r * 2, r * 2, Palette.A(Palette.Holo, .7f));
            var arc = LabMenuR5.Img(p, Frames.Ring(.08f), c.S.x - r, c.S.y - r, r * 2, r * 2, c.F.ZoneColour, Image.Type.Filled);
            arc.fillMethod = Image.FillMethod.Radial360; arc.fillOrigin = (int)Image.Origin360.Left; arc.fillAmount = .25f; arc.fillClockwise = true;
            for (var i = 0; i < 4; i++) { var a = i * Mathf.PI / 2f; LabMenuR5.Dot(p, c.S.x + Mathf.Cos(a) * r, c.S.y + Mathf.Sin(a) * r, 5 * k, Palette.Holo); }
            T(c, p, c.F.Name.ToUpperInvariant(), c.S.x, c.S.y - r - 46 * k, Palette.ChosenText, 1.8f, .5f, TextLook.Rim);
            T(c, p, c.F.Star, c.S.x, c.S.y - r - 32 * k, Palette.Dim, .9f, .5f, TextLook.Rim);
            T(c, p, c.F.Zone, c.S.x, c.S.y - r - 19 * k, c.F.ZoneColour, .9f, .5f, TextLook.Rim);
            OreDots(c, p, c.S.x + r + 8 * k, c.S.y + 6 * k);
            T(c, p, ShipsLine(c.F) + "  ·  " + c.F.Station + "  ·  " + c.F.Kind, c.S.x, c.S.y + r + 8 * k, Palette.Text, 1, .5f, TextLook.Rim);
            T(c, p, JumpsLine(c) + "  ·  " + c.F.Rule, c.S.x, c.S.y + r + 20 * k, Palette.Holo, .9f, .5f, TextLook.Rim);
        }

        /// <summary>03 Pinned ticket: a pin with a corner from the star up to a ticket in the empty sky, its top the name and zone, a torn line, then the facts in rows.</summary>
        static void PinnedTicket(C c)
        {
            var p = c.P; float k = c.Ts, w = 230 * k, h = 128 * k, x = c.S.x - w - 40 * k, y = c.S.y - 60 * k - h;   // in the empty sky up and left, over no star
            LabMenuR5.Elbow(p, new Vector2(c.S.x, c.S.y - 12 * k), new Vector2(x + w / 2f, y + h), Palette.A(Palette.Chosen, .8f), false);
            LabMenuR5.Panel(p, x, y, w, h, Glass, 4);
            LabMenuR5.Fill(p, x + w / 2f - 6 * k, y + h - 4 * k, 12 * k, 8 * k, Palette.Chosen);
            T(c, p, c.F.Name.ToUpperInvariant(), x + 10 * k, y + 10 * k, Palette.Ink, 1.6f);
            LabMenuR5.Fill(p, x + w - 80 * k, y + 10 * k, 70 * k, 13 * k, Palette.A(c.F.ZoneColour, .25f));
            T(c, p, c.F.Zone, x + w - 45 * k, y + 13 * k, c.F.ZoneColour, .9f, .5f);
            var ty = y + 32 * k;
            for (var i = 0; i < (int)(w / (3 * k)) - 2; i += 2) LabMenuR5.Fill(p, x + 4 * k + i * 3 * k, ty, 3 * k, 1, Palette.A(Palette.Holo, .5f));
            LabMenuR5.Dot(p, x, ty, 8 * k, Palette.Hex("#03070b")); LabMenuR5.Dot(p, x + w, ty, 8 * k, Palette.Hex("#03070b"));
            ty += 8 * k;
            void Row(string a, string b, Color32 col) { T(c, p, a, x + 10 * k, ty, Palette.Label, .9f); T(c, p, b, x + w - 10 * k, ty, col, .9f, 1); ty += 12 * k; }
            Row("Star", c.F.Star + ", " + c.F.Kind, Palette.Text);
            T(c, p, "Ore", x + 10 * k, ty, Palette.Label, .9f); OreDots(c, p, x + 60 * k, ty, .9f); ty += 12 * k;
            Row("Ships", c.F.Ships.ToString(), Palette.Text);
            Row("Station", c.F.Station, Palette.Text);
            Row("Jumps", JumpsLine(c), Palette.Holo);
            Row("Links", LinksLine(c), Palette.Dim);
        }

        /// <summary>04 Side panel: the facts in a panel at the right edge of the map, under the zoom keys, tied to the star by a leader line with a corner; the map stays clear round the star.</summary>
        static void SidePanel(C c)
        {
            var p = c.P; float k = c.Ts, w = (c.Big ? 300 : 250) * k / (c.Big ? 1.25f : 1f), x = c.W - w - 12, y = (c.Big ? 3 * 62 + 10 : 3 * 32 + 30), pad = 12 * k;
            float h = c.Big ? c.H - y - 80 : 236;
            LabMenuR5.Elbow(p, new Vector2(c.S.x + 16 * k, c.S.y), new Vector2(x, y + 24 * k), Palette.A(Palette.Chosen, .8f), true);
            LabMenuR5.Dot(p, c.S.x + 16 * k, c.S.y, 5 * k, Palette.Chosen);
            var panel = LabMenuR5.Panel(p, x, y, w, h, Glass, 6);
            float ty = y + pad;
            T(c, p, c.F.Name.ToUpperInvariant(), x + pad, ty, Palette.Ink, 1.6f);
            Kit.Banner(p, "You are here", x + w - pad - (UiFont.WidthUnits("You are here", k * .9f) + 14 * k * .9f) / 2f, ty - 2, Palette.Holo, k * .9f);
            ty += 18 * k;
            T(c, p, c.F.Star + ", " + c.F.Kind + ", " + c.F.Galaxy, x + pad, ty, Palette.Label); ty += 13 * k;
            T(c, p, c.F.Zone, x + pad, ty, c.F.ZoneColour); T(c, p, "held by " + c.F.Owner, x + w - pad, ty, Palette.Dim, .9f, 1); ty += 11 * k;
            T(c, p, c.F.Rule, x + pad, ty, Palette.Dim, .9f); ty += 15 * k;
            OreDots(c, p, x + pad, ty); ty += 14 * k;
            T(c, p, ShipsLine(c.F) + "  ·  " + c.F.Station, x + pad, ty, Palette.Text); ty += 12 * k;
            T(c, p, "Links: " + LinksLine(c), x + pad, ty, Palette.Dim, .9f); ty += 16 * k;
            Key(c, p, x + pad, ty, w - 2 * pad, "Look closer");
            h = ty + c.Tap + pad - y;
            panel.rectTransform.sizeDelta = new Vector2(w, h);
            Kit.Brackets(p, x - 2, y - 2, (int)w + 4, (int)h + 4, (int)(8 * k), Palette.A(Palette.Holo, .8f), c.Big ? 2 : 1);
        }

        /// <summary>05 Hex plate: a plate pointed left and right beside the star (the achievements' plate shape) with the name and zone, and under it a row of small plates, one fact each.</summary>
        static void HexPlate(C c)
        {
            var p = c.P; float k = c.Ts; int ph = (int)(34 * k); float w = 210 * k, x = c.S.x + 52 * k, y = c.S.y - 2 * k;
            Kit.Plate(p, x, y, w, ph, new FrameStyle(Palette.Chosen, Palette.Hex("#2e1a0aff")));
            T(c, p, c.F.Name.ToUpperInvariant(), x + 16 * k, y + 7 * k, Palette.ChosenText, 1.4f);
            T(c, p, c.F.Zone + "  ·  " + c.F.Kind, x + 16 * k, y + 21 * k, c.F.ZoneColour, .8f);
            LabMenuR5.HLine(p, c.S.x + 10 * k, x + 4 * k, c.S.y, Palette.A(Palette.Chosen, .8f));
            int sh = (int)(24 * k); float sx = x + 6 * k, sy = y + ph + 4 * k;
            void Small(string a, Color32 col) { var sw = UiFont.WidthUnits(a, k * .85f) + 20 * k; Kit.Plate(p, sx, sy, sw, sh, Glass); T(c, p, a, sx + sw / 2f, sy + (sh - 7 * k * .85f) / 2f, col, .85f, .5f); sx += sw + 3 * k; }
            foreach (var (n, col) in c.F.Ores) Small(n, Color32.Lerp(col, Palette.White, .45f));
            Small(c.F.RichText, Palette.Gold);
            sx = x + 6 * k; sy += sh + 3 * k;
            Small(ShipsLine(c.F), Palette.Text); Small(c.F.Station, Palette.Text); Small(JumpsLine(c), Palette.Holo);
        }
    }
}
