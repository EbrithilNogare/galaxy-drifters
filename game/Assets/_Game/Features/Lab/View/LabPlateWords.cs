using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The words and the bar of a plate (LabPlates.cs): what each machine's plate says now, worked out from the Sim's lab and made only when a number in it changed, and how full its bar is.</summary>
    public sealed partial class LabScreen
    {
        static long Mix(long h, long v) => h * 1000003L + v;

        static long Seconds(long ticks) => (ticks + 29) / 30;

        bool Fits(string text, Plate p) => UiFont.WidthUnits((text), plateSize) <= p.W - 2 * p.Pad;

        /// <summary>Works out the plate's signature (whole numbers: what its words say, and its width), puts the words right when it changed, and returns how full its bar is (0 to 1). Nothing is built when nothing changed.</summary>
        float Fill(Plate p, LabRoom room)
        {
            var plan = room.Plan;
            var part = p.Part;
            var level = room.Level[part];
            var up = room.UpPart == part ? room.UpLeft : -1;   // ticks left of its upgrade
            var sig = Mix(Mix(Mix(Mix(level, up < 0 ? -1 : Seconds(up)), part), room.Place), p.W);
            float share;
            if (part < plan.Gases)
            {
                var units = room.Units(part);
                var rate = LabText.PerHour(room, part, level);
                sig = Mix(Mix(Mix(sig, units), room.GatherPercent), rate);
                share = level == 0 || room.Capacity(part) == 0 ? 0f : (float)((double)room.Gas[part] / room.Capacity(part));
                if (sig != p.Sig) SayTank(p, sig, room, level, units, rate, up);
            }
            else if (p.Id == "crafter")
            {
                var job = room.QueueCount > 0 ? room.Queue[0] : -1;
                var left = job < 0 ? 0 : room.CraftLeft;
                sig = Mix(Mix(Mix(sig, job), Seconds(left)), room.QueueCount * 100 + room.Slots);
                share = job < 0 ? 0f : 1f - (float)left / room.CraftTicks(job);
                if (sig != p.Sig) Say(p, sig, "Crafter " + level, job < 0 ? "Idle" : plan.RecipeName[job], up >= 0 ? LabText.Time(up) : "Queue " + room.QueueCount + "/" + room.Slots, up >= 0);
            }
            else if (p.Id == "specimen")
            {
                var topic = room.ResTopic;
                sig = Mix(Mix(sig, topic), topic < 0 ? 0 : Seconds(room.ResLeft));
                share = topic < 0 ? 0f : 1f - (float)room.ResLeft / room.StudyTicks(topic);
                if (sig != p.Sig) Say(p, sig, "Specimen", topic < 0 ? "Idle" : Mathf.RoundToInt(share * 100f) + " PERCENT", topic < 0 ? "" : plan.TopicName[topic], false);
            }
            else if (p.Id == "desk")
            {
                var topic = room.ResTopic;
                sig = Mix(Mix(sig, topic), topic < 0 ? 0 : Seconds(room.ResLeft));
                share = topic < 0 ? 0f : 1f - (float)room.ResLeft / room.StudyTicks(topic);
                if (sig != p.Sig) Say(p, sig, "Desk " + level, topic < 0 ? "Idle" : plan.TopicName[topic], up >= 0 ? LabText.Time(up) : topic >= 0 ? LabText.Time(room.ResLeft) : "", up >= 0);
            }
            else if (p.Id == "store")
            {
                var cap = room.CellCapacity;
                sig = Mix(Mix(sig, room.Cells), cap);
                share = (float)room.Cells / cap;
                if (sig != p.Sig) Say(p, sig, "Store " + level, "Cells " + room.Cells + "/" + cap, up >= 0 ? LabText.Time(up) : "", up >= 0);
            }
            else
            {
                sig = Mix(Mix(sig, room.Parts), room.Slots);
                share = (float)room.Parts / plan.PartsMax;
                if (sig != p.Sig) Say(p, sig, "Rack " + level, "Parts " + room.Parts + "/" + plan.PartsMax, up >= 0 ? LabText.Time(up) : "Slots " + room.Slots, up >= 0);
            }
            return share;
        }

        /// <summary>The words of a tank's plate, the longest that fit: the gas's name (else its symbol and the level), the tank (else the units), the level and rate (else the rate), the time left of an upgrade (else its largest unit).</summary>
        void SayTank(Plate p, long sig, LabRoom room, int level, int units, int rate, int up)
        {
            var plan = room.Plan;
            var name = plan.GasName[p.Part];
            var symbol = symbols.TryGetValue(plan.GasId[p.Part], out var sym) ? sym : name;
            string a = name, b, c;
            if (level == 0) { b = "Level " + plan.Opens[p.Part]; c = ""; if (!Fits(b, p)) b = "Lv " + plan.Opens[p.Part]; }
            else
            {
                b = units + "/" + (int)(room.Capacity(p.Part) / LabPlan.Unit);
                if (!Fits(b, p)) b = units.ToString();
                c = up >= 0 ? LabText.Time(up) : "L" + level + " +" + rate + " H";
                var levelInC = up < 0 && Fits(c, p);
                if (!Fits(c, p)) c = up >= 0 ? LabText.TimeShort(up) : "+" + rate + " H";
                if (!Fits(a, p) || (up < 0 && !levelInC)) a = symbol + " " + level;   // the symbol and the level, when the name or the level of the line below does not fit
            }
            if (!Fits(a, p)) a = symbol;
            Say(p, sig, a, b, c, up >= 0);
        }

        /// <summary>Writes the three lines of a plate (each cut to the plate's width if it still does not fit) and remembers the signature they were made for.</summary>
        void Say(Plate p, long sig, string a, string b, string c, bool upgrading)
        {
            p.Sig = sig;
            var room = p.W - 2 * p.Pad;
            p.Text[0].Text = Short(a, room, plateSize);
            p.Text[1].Text = Short(b, room, plateSize);
            p.Text[2].Text = Short(c, room, plateSize);
            p.Text[2].Color = upgrading ? Palette.Chosen : Palette.Dim;
        }
    }
}
