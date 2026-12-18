using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The words and the bar of a plate (LabPlates.cs), worked out from the Sim's lab every frame and written only when a number in them changed: a collector says its symbol and level, its tank as the bar in its gas's
    /// colour and its rate an hour (or the time left while it upgrades; a shut one the level it opens at); the crafter its level, the job crafting, its time and progress; the rack its queue; the store its cells; the desk its topic,
    /// time and progress; the specimen tube the research in percent. A plate's time line turns orange while its machine upgrades.</summary>
    public sealed partial class LabScreen
    {
        static long Mix(long h, long v) => h * 1000003L + v;

        static long Seconds(long ticks) => (ticks + 29) / 30;

        void FillPlates(LabRoom room)
        {
            foreach (var p in plates) if (p.Frame) Fill(p, room);
        }

        void Fill(Plate p, LabRoom room)
        {
            var plan = room.Plan;
            var part = p.Part;
            var level = room.Level[part];
            var up = room.UpPart == part ? room.UpLeft : -1;   // ticks left of its upgrade
            var sig = Mix(Mix(level, up < 0 ? -1 : Seconds(up)), part);
            float share;
            string a, b = "", time = "";
            if (part < plan.Gases && p.Id != "specimen")
            {
                var rate = LabText.PerHour(room, part, level);
                share = level == 0 || room.Capacity(part) == 0 ? 0f : (float)((double)room.Gas[part] / room.Capacity(part));
                sig = Mix(Mix(sig, rate), Mathf.RoundToInt(share * 1000f));
                if (sig == p.Sig) { p.Bar.Set(share); return; }
                a = Symbol(plan, part) + (level == 0 ? "" : "  L" + level);
                b = level == 0 ? "Level " + plan.Opens[part] : up >= 0 ? LabText.Time(up) : "+" + rate + "/H";
            }
            else if (p.Id == "crafter")
            {
                var job = room.QueueCount > 0 ? room.Queue[0] : -1;
                var left = job < 0 ? 0 : room.CraftLeft;
                share = job < 0 ? 0f : 1f - (float)left / room.CraftTicks(job);
                sig = Mix(Mix(sig, job), Seconds(left));
                if (sig == p.Sig) { p.Bar.Set(share); return; }
                a = Title(plan, p.Id, level); b = job < 0 ? "Idle" : plan.RecipeName[job]; time = up >= 0 ? LabText.Time(up) : job >= 0 ? LabText.Time(left) : "";
            }
            else if (p.Id == "rack")
            {
                share = (float)room.QueueCount / Mathf.Max(1, room.Slots);
                sig = Mix(Mix(sig, room.QueueCount), room.Slots);
                if (sig == p.Sig) { p.Bar.Set(share); return; }
                a = Title(plan, p.Id, level); b = "Queue " + room.QueueCount + "/" + room.Slots; time = up >= 0 ? LabText.Time(up) : "";
            }
            else if (p.Id == "store")
            {
                var cap = room.CellCapacity;
                share = (float)room.Cells / Mathf.Max(1, cap);
                sig = Mix(Mix(sig, room.Cells), cap);
                if (sig == p.Sig) { p.Bar.Set(share); return; }
                a = Title(plan, p.Id, level); b = "Cells " + room.Cells + "/" + cap; time = up >= 0 ? LabText.Time(up) : "";
            }
            else
            {
                var topic = room.ResTopic;
                share = topic < 0 ? 0f : 1f - (float)room.ResLeft / room.StudyTicks(topic);
                sig = Mix(Mix(sig, topic), topic < 0 ? 0 : Seconds(room.ResLeft));
                if (p.Id == "specimen") sig = Mix(sig, 77);
                if (sig == p.Sig) { p.Bar.Set(share); return; }
                if (p.Id == "specimen") { a = "Specimen"; b = topic < 0 ? "Idle" : Mathf.FloorToInt(share * 100f) + " %"; }
                else { a = Title(plan, p.Id, level); b = topic < 0 ? "Idle" : plan.TopicName[topic]; time = up >= 0 ? LabText.Time(up) : topic >= 0 ? LabText.Time(room.ResLeft) : ""; }
            }
            p.Sig = sig;
            p.Bar.Set(share);
            var room1 = p.W - 2 * Pad;
            p.Time.Text = time;
            p.Time.Color = up >= 0 ? Palette.Chosen : Palette.Dim;
            p.Title.Text = LabKit.Short(a, room1 - (time.Length > 0 ? UiFont.WidthUnits(time, z) + 6 * z : 0), z);
            if (p.Line != null)
            {
                p.Line.Text = LabKit.Short(b, room1, z);
                if (part < plan.Gases && p.Id != "specimen") p.Line.Color = up >= 0 ? Palette.Chosen : level == 0 ? Palette.Dim : Palette.Menu;
            }
        }
    }
}
