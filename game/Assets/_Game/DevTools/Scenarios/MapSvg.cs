using System;
using System.Globalization;
using System.Text;
using GD.Data;

namespace GD.DevTools.Scenarios
{
    /// <summary>A top-down drawing of a state document, for the AI to look at (tools/play.js turns it into a PNG): a grid in grid cells, the Sim's unit
    /// (x right, y up), every entity with a body as a dot with its number, a line for its heading (the state's <c>heading</c> in
    /// radians once the Sim has one; until then the direction it moves in) and an arrow for where its velocity takes it in one second.
    /// It draws what the state holds, so it grows with the Sim: more kinds of things get their own look as features add them.</summary>
    public static class MapSvg
    {
        const int Size = 800, Margin = 50;

        public static string Draw(Json state, string title)
        {
            double reach = 10;   // the half-width of the picture in cells: at least 10, enough for every body and where it goes in a second
            foreach (var e in state.Need("entities").Items)
            {
                if (e["pos"] == null) continue;
                var p = e["pos"].Items;
                var v = e["vel"] == null ? null : e["vel"].Items;
                reach = Math.Max(reach, Math.Max(Math.Abs(Num(p[0])), Math.Abs(Num(p[1]))) * 1.15);
                if (v != null) reach = Math.Max(reach, Math.Max(Math.Abs(Num(p[0]) + Num(v[0])), Math.Abs(Num(p[1]) + Num(v[1]))) * 1.15);
            }
            double step = GridStep(reach), scale = (Size - 2 * Margin) / (2 * reach), mid = Size / 2.0;
            double X(double m) => mid + m * scale;
            double Y(double m) => mid - m * scale;

            var sb = new StringBuilder();
            sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Size}\" height=\"{Size}\" viewBox=\"0 0 {Size} {Size}\" font-family=\"monospace\" font-size=\"12\">\n");
            sb.Append($"<rect width=\"{Size}\" height=\"{Size}\" fill=\"#0b0e14\"/>\n");
            for (double m = -Math.Floor(reach / step) * step; m <= reach + 1e-9; m += step)
            {
                var axis = Math.Abs(m) < 1e-9;
                sb.Append($"<line x1=\"{F(X(m))}\" y1=\"{Margin}\" x2=\"{F(X(m))}\" y2=\"{Size - Margin}\" stroke=\"{(axis ? "#4a5568" : "#1e2633")}\"/>\n");
                sb.Append($"<line x1=\"{Margin}\" y1=\"{F(Y(m))}\" x2=\"{Size - Margin}\" y2=\"{F(Y(m))}\" stroke=\"{(axis ? "#4a5568" : "#1e2633")}\"/>\n");
                sb.Append($"<text x=\"{F(X(m))}\" y=\"{Size - Margin + 16}\" fill=\"#7a869a\" text-anchor=\"middle\">{F(m)}</text>\n");
                sb.Append($"<text x=\"{Margin - 6}\" y=\"{F(Y(m) + 4)}\" fill=\"#7a869a\" text-anchor=\"end\">{F(m)}</text>\n");
            }
            sb.Append($"<text x=\"{Size - Margin}\" y=\"{Size - 8}\" fill=\"#7a869a\" text-anchor=\"end\">grid cells (lines every {F(step)})</text>\n");
            sb.Append($"<text x=\"{Margin}\" y=\"24\" fill=\"#e6e9ef\">{Escape(title)}  tick {state.Need("tick").AsInt()}  hash {Escape(state.Need("hash").AsString())}</text>\n");

            foreach (var e in state.Need("entities").Items)
            {
                if (e["pos"] == null) continue;
                var p = e["pos"].Items;
                double px = Num(p[0]), py = Num(p[1]), vx = 0, vy = 0;
                if (e["vel"] != null) { vx = Num(e["vel"].Items[0]); vy = Num(e["vel"].Items[1]); }
                var moving = Math.Sqrt(vx * vx + vy * vy) > 1e-6;
                if (moving) sb.Append($"<line x1=\"{F(X(px))}\" y1=\"{F(Y(py))}\" x2=\"{F(X(px + vx))}\" y2=\"{F(Y(py + vy))}\" stroke=\"#4fc3f7\" stroke-width=\"2\" stroke-dasharray=\"4 3\"/>\n");
                double? heading = e["heading"] != null ? Num(e["heading"]) : moving ? Math.Atan2(vy, vx) : (double?)null;
                if (heading != null)
                    sb.Append($"<line x1=\"{F(X(px))}\" y1=\"{F(Y(py))}\" x2=\"{F(X(px) + 26 * Math.Cos(heading.Value))}\" y2=\"{F(Y(py) - 26 * Math.Sin(heading.Value))}\" stroke=\"#ffb74d\" stroke-width=\"3\"/>\n");
                sb.Append($"<circle cx=\"{F(X(px))}\" cy=\"{F(Y(py))}\" r=\"6\" fill=\"#e6e9ef\"/>\n");
                sb.Append($"<text x=\"{F(X(px) + 10)}\" y=\"{F(Y(py) - 10)}\" fill=\"#e6e9ef\">#{e.Need("id").AsInt()} ({F(px)}, {F(py)})</text>\n");
            }
            return sb.Append("</svg>\n").ToString();
        }

        static double Num(Json j) => j.Kind == JsonKind.Number ? j.AsFloat() : 0;

        static double GridStep(double reach)   // about ten lines across: 1, 2 or 5 times a power of ten
        {
            double raw = 2 * reach / 10, pow = Math.Pow(10, Math.Floor(Math.Log10(raw))), f = raw / pow;
            return pow * (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10);
        }

        static string F(double v) => (Math.Abs(v) < 0.005 ? 0 : v).ToString("0.##", CultureInfo.InvariantCulture);

        static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
