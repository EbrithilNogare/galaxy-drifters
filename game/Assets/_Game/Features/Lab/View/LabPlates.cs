using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>A press on a plate (or any part of the Lab screen that is not a button of the kit).</summary>
    sealed class LabClick : MonoBehaviour, IPointerClickHandler
    {
        public Action Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke();
    }

    /// <summary>The plates over the picture: one on every machine whose plate anchor the ship's model has (the specimen tank gets none). A plate is a small flat card with the machine's name, what it holds, a bar and a line of detail
    /// (a tank: gas, level, how full, the rate an hour with the place and the research counted, or the time left while it is upgrading; the crafter: the job, its progress, the queue; the desk: the topic and its time left; the store:
    /// cells out of what it holds; the rack: parts out of what it holds). It sits where the camera sees its anchor, worked out every frame, so it follows the zoom and the tilt; the words change when what they say changes, the bar
    /// every frame. A press chooses the machine (orange outline) and its tab.</summary>
    public sealed partial class LabScreen
    {
        sealed class Plate
        {
            public string Id, Machine;
            public int Part, W, H;
            public RectTransform Rect;
            public Image Frame;
            public PixelText[] Text = new PixelText[3];
            public Action<float> Bar;
            public bool On;
            public long Sig = long.MinValue;
        }

        const int PlateLines = 3;
        readonly List<Plate> plates = new List<Plate>();
        RectTransform plateRoot;

        /// <summary>The ids of the machines that have a plate on screen now (the tests read it).</summary>
        public IEnumerable<string> PlateIds { get { foreach (var p in plates) yield return p.Id; } }

        void BuildPlates(LabRoom room)
        {
            plates.Clear();
            plateRoot = Kit.Rect("Plates", root, 0, 0, picW, h);
            if (picture == null) return;
            foreach (var machine in LabPicture.Machines)
            {
                if (machine == "specimen" || !picture.Plate(machine, out _)) continue;   // the specimen tank is only to look at
                plates.Add(MakePlate(room, machine));
            }
        }

        Plate MakePlate(LabRoom room, string machine)
        {
            var id = machine.StartsWith("collector_", StringComparison.Ordinal) ? machine.Substring("collector_".Length) : machine;
            var part = room.Plan.PartOf(id);
            var wide = part >= room.Plan.Gases;
            int pw = wide ? (big ? 136 : 100) : (big ? 72 : 62), ph = Mathf.Max(44, big ? btn : 0), top = (ph - 37) / 2;
            var p = new Plate { Id = id, Machine = machine, Part = part, W = pw, H = ph };
            p.Frame = Kit.Card(plateRoot, 0, 0, pw, ph, 3, Plain);
            p.Frame.raycastTarget = true;
            p.Rect = p.Frame.rectTransform;
            var click = p.Frame.gameObject.AddComponent<LabClick>();
            click.Do = () => Pick(id);
            var gas = part < room.Plan.Gases ? room.Plan.GasId[part] : null;
            var colour = gas != null ? GasColor(gas) : id == "crafter" ? Palette.Chosen : id == "desk" ? Palette.Hex("#4fd1c5") : id == "store" ? Palette.Good : Palette.Hex("#cfa6ff");
            p.Text[0] = Kit.Text(p.Frame.transform, "", pw / 2f, top, gas != null ? colour : Palette.White, 1, .5f);
            p.Text[1] = Kit.Text(p.Frame.transform, "", pw / 2f, top + 10, Palette.White, 1, .5f);
            p.Bar = Bar(p.Frame.transform, 4, top + 21, pw - 8, 6, colour);
            p.Text[2] = Kit.Text(p.Frame.transform, "", pw / 2f, top + 30, Palette.Dim, 1, .5f);
            return p;
        }

        /// <summary>Every frame: each plate goes to where the camera sees its anchor (kept inside the picture, on whole art pixels), and says what its machine does now.</summary>
        void PlaceAndFill(LabRoom room)
        {
            foreach (var p in plates)
            {
                if (picture.Plate(p.Machine, out var at))
                {
                    var x = Mathf.Clamp(Mathf.RoundToInt(at.x * picW - p.W / 2f), 0, picW - p.W);
                    var y = Mathf.Clamp(Mathf.RoundToInt(at.y * h - p.H / 2f), 0, h - p.H);
                    p.Rect.anchoredPosition = new Vector2(x, -y);
                }
                var on = chosen == p.Id;
                if (on != p.On) { p.On = on; p.Frame.sprite = Frames.Card(3, on ? Orange : Plain); }
                p.Bar(Fill(p, room));
            }
        }

        static long Mix(long h, long v) => h * 1000003L + v;

        static string Short(string s, int most) => s.Length <= most ? s : s.Substring(0, most - 1) + ".";

        /// <summary>Puts the plate's words right when what they say changed, and returns how full its bar is (0 to 1).</summary>
        float Fill(Plate p, LabRoom room)
        {
            var plan = room.Plan;
            var part = p.Part;
            var level = room.Level[part];
            var up = room.UpPart == part ? room.UpLeft : -1;   // ticks left of its upgrade
            string a, b, c;
            float share;
            long sig = Mix(Mix(level, up < 0 ? -1 : (up + 29) / 30), part);
            if (part < plan.Gases)
            {
                var units = room.Units(part);
                var cap = (int)(room.Capacity(part) / LabPlan.Unit);
                var rate = LabText.PerHour(room, part, level);
                sig = Mix(Mix(Mix(sig, units), cap), rate);
                a = plan.GasName[part];
                b = level == 0 ? "Level " + plan.Opens[part] : units + "/" + cap;
                c = level == 0 ? "" : up >= 0 ? LabText.Time(up) : "L" + level + " +" + rate + " H";
                share = level == 0 || cap == 0 ? 0f : (float)((double)room.Gas[part] / room.Capacity(part));
            }
            else if (p.Id == "crafter")
            {
                var job = room.QueueCount > 0 ? room.Queue[0] : -1;
                var left = job < 0 ? 0 : room.CraftLeft;
                sig = Mix(Mix(Mix(sig, job), (left + 29) / 30), room.QueueCount * 100 + room.Slots);
                a = "Crafter " + level;
                b = job < 0 ? "Idle" : plan.RecipeName[job];
                c = up >= 0 ? LabText.Time(up) : "Queue " + room.QueueCount + "/" + room.Slots;
                share = job < 0 ? 0f : 1f - (float)left / room.CraftTicks(job);
            }
            else if (p.Id == "desk")
            {
                var topic = room.ResTopic;
                sig = Mix(Mix(sig, topic), topic < 0 ? 0 : (room.ResLeft + 29) / 30);
                a = "Research desk " + level;
                b = topic < 0 ? "Idle" : Short(plan.TopicName[topic], p.W / 6 - 1);
                c = up >= 0 ? LabText.Time(up) : topic >= 0 ? LabText.Time(room.ResLeft) : "";
                share = topic < 0 ? 0f : 1f - (float)room.ResLeft / room.StudyTicks(topic);
            }
            else if (p.Id == "store")
            {
                var cap = room.CellCapacity;
                sig = Mix(Mix(sig, room.Cells), cap);
                a = "Cell store " + level;
                b = "Cells " + room.Cells + "/" + cap;
                c = up >= 0 ? LabText.Time(up) : "";
                share = (float)room.Cells / cap;
            }
            else
            {
                sig = Mix(Mix(sig, room.Parts), room.Slots);
                a = "Queue rack " + level;
                b = "Parts " + room.Parts + "/" + plan.PartsMax;
                c = up >= 0 ? LabText.Time(up) : "Slots " + room.Slots;
                share = (float)room.Parts / plan.PartsMax;
            }
            if (sig != p.Sig)
            {
                p.Sig = sig;
                p.Text[0].Text = a; p.Text[1].Text = b; p.Text[2].Text = c;
                p.Text[2].Color = up >= 0 ? Palette.Chosen : Palette.Dim;
            }
            return share;
        }
    }
}
