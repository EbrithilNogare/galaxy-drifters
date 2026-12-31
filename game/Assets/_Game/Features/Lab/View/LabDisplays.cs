using System.Collections.Generic;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The displays in the room (the user's wish, card lab-displays: the info is part of the 3D scene): every machine has its own screen in the model (screen_&lt;id&gt;), and the game writes on it: a collector its
    /// symbol and level and under them how much of it there is to spend (orange when the tank is full), its tank as a bar where there is room; the crafter its level, job, time and progress; the queue how many jobs; the store its cells; the research its topic, time and
    /// progress; the specimen tube the research in percent. The words are as large as the screen's own (<see cref="z"/>), smaller only when a display is too small for them. A time in orange is an upgrade's. The chosen
    /// machine's display is lit in the Chosen style. Written only when a number changed.</summary>
    public sealed partial class LabScreen
    {
        sealed class Display
        {
            public string Id;
            public int Part;
            public Rect At;
            public float W, H, Size;
            public UiText Title, Time, Line;
            public LabBar Bar;
            public long Sig = long.MinValue;
        }

        static readonly string[] Others = { "crafter", "rack", "store", "desk", "specimen" };
        readonly List<Display> displays = new List<Display>();

        /// <summary>The machines that have a display (the tests read them), where it is on the screen (units from the top left, zero without one) and how large its words are.</summary>
        public IEnumerable<string> DisplayIds { get { foreach (var d in displays) yield return d.Id; } }
        public Rect DisplayRect(string id) { foreach (var d in displays) if (d.Id == id) return d.At; return Rect.zero; }
        public float DisplaySize(string id) { foreach (var d in displays) if (d.Id == id) return d.Size; return 0f; }

        float LineH => 10 * z;

        void BuildDisplays(LabRoom room)
        {
            displays.Clear();
            var plan = room.Plan;
            for (var g = 0; g < plan.Gases; g++) Add(room, plan.GasId[g], g);
            foreach (var id in Others) Add(room, id, plan.PartOf(id == "specimen" ? "desk" : id));
        }

        /// <summary>The canvas on a machine's display, its units as wide as the display is on the screen, with its words and bar in the middle.</summary>
        void Add(LabRoom room, string id, int part)
        {
            var box = picture.Face(id);
            var canvas = box.width > 0f ? picture.Write(id, Mathf.Round(box.width * w)) : null;
            if (!canvas) return;
            var d = new Display { Id = id, Part = part, At = new Rect(box.x * w, box.y * h, box.width * w, box.height * h), W = canvas.sizeDelta.x, H = canvas.sizeDelta.y };
            var gas = part < room.Plan.Gases;
            var (title, line) = Longest(room, id, gas);
            float most = big ? z : 1.6f * z;   // a desktop has room for larger words
            float High(int words, bool bar) => words * 10f - 3f + (bar ? 6f : 0f);   // at size 1: a line is 7 high, 3 apart; the bar 3
            float Fits(int words, bool bar) => Mathf.Min((d.W - 8f) / Mathf.Max(UiFont.Width(title, 1f), words > 1 ? UiFont.Width(line, 1f) : 1f), (d.H - 5f) / High(words, bar));
            var words = line.Length > 0 ? 2 : 1;
            var bar = !gas && id != "specimen" || Fits(words, true) >= z;   // only where the words stay as large as the screen's: the tank's liquid is a gauge too
            d.Size = Mathf.Min(most, Fits(words, bar));
            float s = d.Size, pad = 3f, y = Mathf.Round((d.H - High(words, bar) * s) / 2f);
            var on = chosen == id;
            Kit.Card(canvas, 0, 0, d.W, d.H, 3, on ? Solid : FrameStyle.Screen).raycastTarget = false;
            d.Title = Kit.Text(canvas, "", pad, y, on ? Palette.ChosenText : Palette.White, s);
            d.Time = Kit.Text(canvas, "", d.W - pad, y, Palette.Label, s, 1f);
            y += 10f * s;
            if (words > 1) { d.Line = Kit.Text(canvas, "", pad, y, Palette.Menu, s); y += 10f * s; }
            if (bar) d.Bar = new LabBar(canvas, pad, y, d.W - 2f * pad, 3f * s, gas ? GasColor(id) : id == "specimen" ? Palette.Good : Palette.Holo);
            displays.Add(d);
        }

        /// <summary>The widest a display's first and second line get ("" : it has no second line).</summary>
        (string title, string line) Longest(LabRoom room, string id, bool gas)
        {
            if (gas)
            {
                var symbol = "";
                for (var g = 0; g < room.Plan.Gases; g++) if (UiFont.Width(Symbol(room.Plan, g), 1f) > UiFont.Width(symbol, 1f)) symbol = Symbol(room.Plan, g);
                return (symbol + "  L" + LabPicture.Stacks, "88888");
            }
            switch (id)
            {
                case "rack": return ("Queue 5  7/7", "");
                case "specimen": return ("100 %", "");
                case "store": return ("Store 5", room.CellCapacity + "/" + room.CellCapacity);
                case "crafter":
                    var job = "";
                    foreach (var n in room.Plan.RecipeName) if (UiFont.Width(n, 1f) > UiFont.Width(job, 1f)) job = n;
                    return ("Crafter 5  88 M", job);
                default: return ("Research 5  8 H 88 M", "Wenna language");
            }
        }

        /// <summary>A name and the time left on one line: where they do not fit the time gives up its minutes, then goes: the name always stays (orange then, the card has the time).</summary>
        static (string name, string time) Both(string name, string shorter, string time, float room, float size)
        {
            var cut = time.IndexOf(" H ", System.StringComparison.Ordinal);
            var coarse = cut < 0 ? time : time.Substring(0, cut + 2);
            bool Fit(string a, string b) => UiFont.Width(a, size) + UiFont.Width(b, size) + 2f * size <= room;
            foreach (var a in new[] { name, shorter }) foreach (var b in new[] { time, coarse }) if (Fit(a, b)) return (a, b);
            return (shorter, "");
        }

        static long Mix(long h, long v) => h * 1000003L + v;

        static long Seconds(long ticks) => (ticks + 29) / 30;

        /// <summary>How much of a study is done, 0 to 1 (a desk upgraded meanwhile has a shorter time for it than what is left of the old one).</summary>
        static float Studied(LabRoom room, int topic) => Mathf.Clamp01(1f - (float)room.ResLeft / room.StudyTicks(topic));

        void FillDisplays(LabRoom room)
        {
            foreach (var d in displays) if (d.Title && Fill(d, room)) picture.Touch();
        }

        /// <summary>Writes a display when something on it changed; true when it did (the picture is drawn again).</summary>
        bool Fill(Display d, LabRoom room)
        {
            var plan = room.Plan;
            int part = d.Part, level = room.Level[part], job = room.QueueCount > 0 ? room.Queue[0] : -1, topic = room.ResTopic;
            var up = room.UpPart == part ? room.UpLeft : -1;   // ticks left of its upgrade
            var gas = part < plan.Gases;
            var full = gas && up < 0 && room.Full(part);   // its collector stands still
            var research = d.Id == "desk" || d.Id == "specimen";
            var share = gas ? level == 0 || room.Capacity(part) == 0 ? 0f : (float)((double)room.Gas[part] / room.Capacity(part))
                : d.Id == "crafter" ? job < 0 ? 0f : 1f - (float)room.CraftLeft / room.CraftTicks(job)
                : d.Id == "rack" ? (float)room.QueueCount / Mathf.Max(1, room.Slots)
                : d.Id == "store" ? (float)room.Cells / Mathf.Max(1, room.CellCapacity)
                : topic < 0 ? 0f : Studied(room, topic);
            long left = d.Id == "crafter" && job >= 0 ? room.CraftLeft : research && topic >= 0 ? room.ResLeft : -1;
            var sig = Mix(Mix(Mix(Mix(level, up < 0 ? -1 : Seconds(up)), left < 0 ? -1 : Seconds(left)), Mathf.RoundToInt(share * 500f)), gas ? room.Units(part) : d.Id == "crafter" ? job
                : d.Id == "rack" ? room.QueueCount * 100L + room.Slots : d.Id == "store" ? room.Cells * 100000L + room.CellCapacity : topic);
            var point = d.Id == "desk" && SkillPoint;
            sig = Mix(sig, point || full ? 1 : 0);
            if (sig == d.Sig) return false;
            d.Sig = sig;
            d.Bar?.Set(share);
            string title, line = "", time = up >= 0 ? LabText.Time(up) : left >= 0 ? LabText.Time(left) : "";
            if (gas)
            {
                title = Symbol(plan, part) + (level == 0 ? "" : "  L" + level);
                line = level == 0 ? "Level " + plan.Opens[part] : LabText.Num(room.Units(part));
                if (up >= 0) (title, time) = Both(title, Symbol(plan, part), time, d.W - 6f, d.Size);
            }
            else if (d.Id == "crafter") { title = "Crafter " + level; line = job < 0 ? "Idle" : plan.RecipeName[job]; }
            else if (d.Id == "rack") { title = "Queue " + level; if (up < 0) time = room.QueueCount + "/" + room.Slots; }
            else if (d.Id == "store") { title = "Store " + level; line = room.Cells + "/" + room.CellCapacity; if (up >= 0) (title, time) = Both(title, title, time, d.W - 6f, d.Size); }
            else if (d.Id == "specimen") { title = topic < 0 ? "Idle" : Mathf.FloorToInt(share * 100f) + " %"; time = ""; }
            else { title = "Research " + level; line = point ? "Skill point" : topic < 0 ? "Idle" : plan.TopicName[topic]; }
            float inner = d.W - 6f;
            d.Time.Text = time;
            d.Time.Color = up >= 0 ? Palette.Chosen : Palette.Label;
            d.Title.Text = LabKit.Short(title, inner - (time.Length > 0 ? UiFont.Width(time, d.Size) + 2f * d.Size : 0f), d.Size);
            if ((gas || d.Id == "store") && chosen != d.Id) d.Title.Color = level == 0 ? Palette.Dim : up >= 0 && time.Length == 0 ? Palette.Chosen : Palette.White;   // a shut collector is dim
            if (d.Line == null) return true;
            if (gas && level == 0 && UiFont.WidthUnits(line, d.Size) > inner) line = "Lv " + plan.Opens[part];   // a tablet's narrow display: the number is what counts
            d.Line.Text = LabKit.Short(line, inner, d.Size);
            d.Line.Color = point || full ? Palette.Chosen : gas && level == 0 ? Palette.Dim : Palette.Menu;
            return true;
        }
    }
}
