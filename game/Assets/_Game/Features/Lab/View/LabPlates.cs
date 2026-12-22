using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The plates on pins (the user's pick "Plates on pins", proposals round 5, deleted once built): one plate over every machine. The four collectors, the rack, the store and the desk hang in a row in the dark band
    /// above the room's walls (over the back wall where the screen is wide), each as near over its machine as the row allows (the plates are packed left to right and never overlap; a card never moves them), an elbow line on a rail of its
    /// own (no two rails share a height where they run side by side) and a pin down to the machine's plate anchor as the camera sees it; the crafter's plate stands on the floor in front of the crafter (over it, it would hide the
    /// rack and the store; beside it when the picture has no room under it), the specimen tube's beside its top (under it when the screen is too narrow). On a phone the row holds the rack and the store only when it fits; otherwise they hang over their machines, moved down past
    /// any plate they would cover. A plate is solid glass (the room never shows through words), at least a finger high on a phone, its words and
    /// bar from LabPlateWords.cs; the chosen one is lit (the Chosen style). A press on a plate chooses its machine.</summary>
    public sealed partial class LabScreen
    {
        sealed class Plate
        {
            public string Id;
            public int Part = -1;
            public Transform Anchor;
            public float X, Y, W, H, AnchorX, AnchorY;
            public bool Row, Side, Hangs, Floor;
            public float Rail = -1f;
            public Image Frame;
            public UiText Title, Line, Time;
            public LabBar Bar;
            public long Sig = long.MinValue;
        }

        readonly List<Plate> plates = new List<Plate>();
        RectTransform plateRoot, lineRoot;
        int plateTop;
        readonly List<Rect> rails = new List<Rect>();

        /// <summary>The rails of the plates' elbow lines (x, y, length, 1) in the screen's units (the tests read them).</summary>
        public IReadOnlyList<Rect> Rails => rails;
        float rowBottom;

        /// <summary>The ids of the machines that have a plate on screen now (the tests read it).</summary>
        public IEnumerable<string> PlateIds { get { foreach (var p in plates) yield return p.Id; } }

        /// <summary>The rect of a machine's plate in the screen's units (x, y from the top left), or a zero rect (the tests read it).</summary>
        public Rect PlateRect(string id) { foreach (var p in plates) if (p.Id == id) return new Rect(p.X, p.Y, p.W, p.H); return Rect.zero; }

        float Pad => 4 * z;
        float LineH => 10 * z;
        float BarH => 3 * z + 1;

        void BuildPlates(LabRoom room)
        {
            plates.Clear();
            rails.Clear();
            lineRoot = Kit.Rect("Plate lines", root, 0, 0, w, h);
            plateRoot = Kit.Rect("Plates", root, 0, 0, w, h);
            var plan = room.Plan;
            plateTop = Mathf.RoundToInt(picture.Top * h);
            float gasW = GasPlateWidth(room), gasH = Height(true);
            var row = new List<Plate>();
            for (var g = 0; g < plan.Gases; g++) row.Add(New(plan.GasId[g], g, picture.PlateOfGas(g), gasW, gasH, true));
            var low = new List<Plate>();
            foreach (var id in new[] { "store", "desk" }) row.Add(New(id, plan.PartOf(id), picture.PlateOf(id), MachinePlateWidth(room, id), Height(false), true));
            low.Add(New("crafter", plan.PartOf("crafter"), picture.PlateOf("crafter"), MachinePlateWidth(room, "crafter"), Height(false), false));
            low.Add(New("rack", plan.PartOf("rack"), picture.PlateOf("rack"), MachinePlateWidth(room, "rack"), Height(false), false));
            var specimen = New("specimen", plan.PartOf("desk"), picture.PlateOf("specimen"), MachinePlateWidth(room, "specimen"), Height(false), false);
            row.RemoveAll(p => p.Anchor == null); low.RemoveAll(p => p.Anchor == null);
            float right = w - 4, left = 4;
            if (big && Width(row) > right - left)   // a phone: the store's plate hangs over it instead
                foreach (var p in row.ToArray()) if (p.Id == "store") { row.Remove(p); low.Add(p); p.Row = false; }
            row.Sort((a, b) => a.AnchorX.CompareTo(b.AnchorX));
            Pack(row, left, right);
            rowBottom = 0f;
            foreach (var p in row) { p.Y = Mathf.Max(4, plateTop - p.H - 8 * z); rowBottom = Mathf.Max(rowBottom, p.Y + p.H); }
            var placed = new List<Rect>();
            foreach (var p in row) placed.Add(new Rect(p.X, p.Y, p.W, p.H));
            foreach (var p in low)
            {
                p.X = Mathf.Clamp(p.AnchorX - p.W / 2f, 4, w - p.W - 4);
                p.Y = Mathf.Max(rowBottom + 6, p.AnchorY - p.H - 22 * z);
                if (p.Id == "rack") { p.Y = RackY(p); p.Floor = p.Y > p.AnchorY; }
                if (p.Id == "crafter")   // on the floor in front of it; beside it when there is no room under it over the line of news
                {
                    var box = picture.Box("crafter");
                    var rack = low.Find(q => q.Id == "rack");
                    var most = (rack == null ? h - NewsH - 8 * z : RackY(rack) - 6) - p.H;
                    p.Floor = true; p.Y = Mathf.Round(box.yMax * h + 8 * z);
                    if (p.Y > most && p.Y <= most + p.H) p.Y = Mathf.Round(most);   // a little over its foot
                    else if (p.Y > most)
                    {
                        p.X = Mathf.Clamp(Mathf.Round(box.xMax * w + 8 * z), 4, w - p.W - 4);
                        p.Y = Mathf.Round(Mathf.Min(box.yMax * h - p.H, most));
                    }
                }
                Clear(p, placed);
                placed.Add(new Rect(p.X, p.Y, p.W, p.H));
            }
            if (specimen.Anchor != null)
            {
                specimen.X = specimen.AnchorX + 12 * z;
                specimen.Side = specimen.X + specimen.W <= w - 4;   // beside the tube's top, on the right or else the left; on a narrow screen under it, on a pin
                if (!specimen.Side) { specimen.X = specimen.AnchorX - 12 * z - specimen.W; specimen.Side = specimen.X >= 4; }
                if (specimen.Side) specimen.Y = Mathf.Max(specimen.AnchorY - 6 * z, rowBottom + 6);
                else { specimen.X = Mathf.Clamp(specimen.AnchorX - specimen.W / 2f, 4, w - specimen.W - 4); specimen.Y = specimen.AnchorY + 14 * z; specimen.Hangs = true; }
                Clear(specimen, placed);
            }
            Lanes(row);
            foreach (var p in row) Draw(p, room);
            foreach (var p in low) Draw(p, room);
            if (specimen.Anchor != null) Draw(specimen, room);
        }

        /// <summary>Gives every row plate whose anchor is not under it a rail of its own: the lowest lane under the row where no other rail runs over the same stretch.</summary>
        void Lanes(List<Plate> row)
        {
            var lanes = new List<List<(float a, float b)>>();
            foreach (var p in row)
            {
                if (p.AnchorX >= p.X + 4 && p.AnchorX <= p.X + p.W - 4) continue;   // straight down: no rail
                float mid = Mathf.Round(p.X + p.W / 2f), a = Mathf.Min(mid, p.AnchorX) - 2 * z, b = Mathf.Max(mid, p.AnchorX) + 2 * z;
                var k = 0;
                while (k < lanes.Count && lanes[k].Exists(r => r.a < b && a < r.b)) k++;
                if (k == lanes.Count) lanes.Add(new List<(float, float)>());
                lanes[k].Add((a, b));
                p.Rail = Mathf.Round(rowBottom + 4 * z + k * 4 * z);
                rails.Add(new Rect(Mathf.Min(mid, p.AnchorX), p.Rail, Mathf.Abs(mid - p.AnchorX) + 1, 1));
            }
        }

        /// <summary>How much of a study is done, 0 to 1 (a desk upgraded meanwhile has a shorter time for it than what is left of the old one).</summary>
        static float Studied(LabRoom room, int topic) => Mathf.Clamp01(1f - (float)room.ResLeft / room.StudyTicks(topic));

        /// <summary>The queue's plate: over the queue and the line of news; on a phone at the bottom edge, the news beside it (LabNews.cs).</summary>
        float RackY(Plate p) => Mathf.Round(big ? h - 6 - p.H : Mathf.Min(p.AnchorY - p.H / 2f, h - NewsH - 8 * z - p.H));

        Plate New(string id, int part, Transform anchor, float pw, float ph, bool inRow)
        {
            var p = new Plate { Id = id, Part = part, Anchor = anchor, W = pw, H = ph, Row = inRow };
            if (anchor == null) return p;
            var at = picture.Where(anchor.position);
            p.AnchorX = Mathf.Round(at.x * w); p.AnchorY = Mathf.Round(at.y * h);
            return p;
        }

        /// <summary>Moves a plate down under every placed plate it would cover.</summary>
        static void Clear(Plate p, List<Rect> placed)
        {
            for (var moved = true; moved;)
            {
                moved = false;
                var r = new Rect(p.X, p.Y, p.W, p.H);
                foreach (var q in placed) if (q.Overlaps(r)) { p.Y = q.yMax + 6; moved = true; break; }
            }
        }

        static float Width(List<Plate> list) { var sum = 0f; foreach (var p in list) sum += p.W + 6; return sum - 6; }

        /// <summary>Places plates in a row as near over their anchors as they can be, none overlapping, inside left..right (a row too wide simply runs from left).</summary>
        static void Pack(List<Plate> row, float left, float right)
        {
            for (var i = 0; i < row.Count; i++)
            {
                var p = row[i];
                p.X = Mathf.Round(p.AnchorX - p.W / 2f);
                if (i > 0) p.X = Mathf.Max(p.X, row[i - 1].X + row[i - 1].W + 6);
                p.X = Mathf.Max(p.X, left);
            }
            for (var i = row.Count - 1; i >= 0; i--)
            {
                var limit = i == row.Count - 1 ? right : row[i + 1].X - 6;
                if (row[i].X + row[i].W > limit) row[i].X = Mathf.Max(left, limit - row[i].W);
            }
        }

        // ---- sizes, measured with the font

        float Height(bool gas)
        {
            var content = gas ? (big ? Pad * 2 + LineH + BarH + 2 : Pad * 2 + LineH * 2 + BarH + 2) : Pad * 2 + LineH * 2 + BarH + 2;
            return Mathf.Ceil(Mathf.Max(content, big ? btn : 0));
        }

        float Wide(params string[] samples)
        {
            var most = 0;
            foreach (var s in samples) most = Mathf.Max(most, UiFont.WidthUnits(s, z));
            return most + 2 * Pad;
        }

        /// <summary>The widest a collector's plate needs: the symbol and the top level, the best rate an hour, a time, the level it opens at.</summary>
        float GasPlateWidth(LabRoom room)
        {
            var plan = room.Plan;
            var rate = 0;
            var place = 0;
            foreach (var percent in plan.PlacePercent) place = Mathf.Max(place, percent);
            for (var g = 0; g < plan.Gases; g++) rate = Mathf.Max(rate, (int)((long)plan.Rate[g][plan.CollectorLevels - 1] * place * (100 + room.GatherPercent) / 10000));
            return big ? Wide("XE  L" + LabPicture.Stacks) + 2 * Pad : Wide("XE  L" + LabPicture.Stacks, "+" + rate + "/H", "88 M 88 S", "Level 88");
        }

        /// <summary>The widest a machine's plate needs: its name, level and a time on the first line, the longest thing its second line says.</summary>
        float MachinePlateWidth(LabRoom room, string id)
        {
            var plan = room.Plan;
            var gap = UiFont.WidthUnits("  ", z);
            var title = id == "specimen" ? "Specimen" : Title(plan, id, plan.MachineLevels);
            var most = Wide(title) + gap + UiFont.WidthUnits("8 H 88 M", z);
            switch (id)
            {
                case "crafter": foreach (var n in plan.RecipeName) most = Mathf.Max(most, Wide(n)); break;
                case "rack": most = Mathf.Max(most, Wide("Queue " + plan.MaxSlots + "/" + plan.MaxSlots)); break;
                case "store": most = Mathf.Max(most, Wide("Cells " + room.CellCapacity + "/" + room.CellCapacity)); break;
                case "specimen": most = Wide("Specimen", "100 %"); break;
                default: foreach (var n in plan.TopicName) most = Mathf.Max(most, Mathf.Min(Wide(n), 150 * z)); break;
            }
            return Mathf.Ceil(most);
        }

        static string Title(LabPlan plan, string id, int level) => id switch { "crafter" => "Crafter ", "rack" => "Rack ", "store" => "Store ", "desk" => "Desk ", _ => "" } + level;

        // ---- drawing

        void Draw(Plate p, LabRoom room)
        {
            var on = chosen == p.Id;
            var ink = Palette.A(on ? Palette.Chosen : Palette.Holo, .6f);
            var dot = 4 * z;
            if (p.Hangs) LabKit.Pin(lineRoot, p.AnchorX, p.Y, p.AnchorY, on ? Palette.Chosen : Palette.Holo, dot);
            else if (p.Side) { LabKit.HLine(lineRoot, p.AnchorX, p.X < p.AnchorX ? p.X + p.W : p.X, p.Y + 8 * z, ink); LabKit.Dot(lineRoot, p.AnchorX, p.Y + 8 * z, dot, on ? Palette.Chosen : Palette.Holo); }
            else
            {
                var mid = Mathf.Round(p.X + p.W / 2f);
                var bottom = p.Y + p.H;
                if (p.Floor && p.AnchorX >= p.X + 4 && p.AnchorX <= p.X + p.W - 4) LabKit.Pin(lineRoot, p.AnchorX, p.Y, p.AnchorY, on ? Palette.Chosen : Palette.Holo, dot);   // up from the plate on the floor to the machine's top
                else if (p.Floor)   // moved aside (a card): up, across, up
                {
                    var rail = p.Y - 4 * z;
                    LabKit.Elbow(lineRoot, new Vector2(mid, p.Y), new Vector2(p.AnchorX, rail), ink, false);
                    LabKit.Pin(lineRoot, p.AnchorX, rail, p.AnchorY, on ? Palette.Chosen : Palette.Holo, dot);
                }
                else if (p.Rail < 0f) LabKit.Pin(lineRoot, p.AnchorX, bottom, p.AnchorY, on ? Palette.Chosen : Palette.Holo, dot);
                else
                {
                    LabKit.Elbow(lineRoot, new Vector2(mid, bottom), new Vector2(p.AnchorX, p.Rail), ink, false);
                    LabKit.Pin(lineRoot, p.AnchorX, p.Rail, p.AnchorY, on ? Palette.Chosen : Palette.Holo, dot);
                }
            }
            p.Frame = Kit.Card(plateRoot, p.X, p.Y, p.W, p.H, 4, on ? Solid : FrameStyle.Screen);
            p.Frame.raycastTarget = true;
            var id = p.Id;
            p.Frame.gameObject.AddComponent<LabClick>().Do = _ => Pick(id);
            var t = p.Frame.transform;
            var gas = p.Part >= 0 && p.Part < room.Plan.Gases && p.Id != "specimen";
            var colour = gas ? GasColor(p.Id) : p.Id == "specimen" ? Palette.Good : Palette.Holo;
            var top = Mathf.Round((p.H - (gas && big ? LineH + BarH + 2 : LineH * 2 + BarH + 2)) / 2f);
            p.Title = Kit.Text(t, "", Pad, top, on ? Palette.ChosenText : Palette.Text, z);
            p.Time = Kit.Text(t, "", p.W - Pad, top, Palette.Dim, z, 1f);
            if (gas)
            {
                p.Bar = new LabBar(t, Pad, top + LineH, p.W - 2 * Pad, BarH, colour);
                if (!big) p.Line = Kit.Text(t, "", Pad, top + LineH + BarH + 3, Palette.Dim, z);
            }
            else
            {
                p.Line = Kit.Text(t, "", Pad, top + LineH, Palette.Menu, z);
                p.Bar = new LabBar(t, Pad, top + 2 * LineH, p.W - 2 * Pad, BarH, colour);
            }
            plates.Add(p);
        }
    }
}
