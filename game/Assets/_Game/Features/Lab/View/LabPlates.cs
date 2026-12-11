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
    /// cells out of what it holds; the rack: parts out of what it holds). It sits where the camera sees its anchor, worked out every frame, so it follows the zoom and the tilt. Nothing is built per frame: a plate keeps its anchor and
    /// its texts, the words are made only when a number that goes into them changed (a signature of whole numbers), the bar moves every frame. Text has the size the UiRoot says for the screen (2 on a phone) when the plates of four
    /// tanks side by side still fit at the camera's zoomed-in position, else size 1. A press chooses the machine (orange outline) and its tab.</summary>
    public sealed partial class LabScreen
    {
        sealed class Plate
        {
            public string Id;
            public Transform Node;
            public int Part, W, H;
            public RectTransform Rect;
            public Image Frame;
            public PixelText[] Text = new PixelText[3];
            public Action<float> Bar;
            public bool On;
            public long Sig = long.MinValue;
        }

        const int PlatePad = 6;
        readonly List<Plate> plates = new List<Plate>();
        RectTransform plateRoot;
        int plateSize = 1;

        /// <summary>The ids of the machines that have a plate on screen now (the tests read it).</summary>
        public IEnumerable<string> PlateIds { get { foreach (var p in plates) yield return p.Id; } }

        void BuildPlates(LabRoom room)
        {
            plates.Clear();
            plateRoot = Kit.Rect("Plates", root, 0, 0, picW, h);
            if (picture == null) return;
            plateSize = PlateTextSize(room);
            foreach (var machine in LabPicture.Machines)
            {
                var node = machine == "specimen" ? null : picture.PlateNode(machine);   // the specimen tank is only to look at
                if (node != null) plates.Add(MakePlate(room, machine, node));
            }
        }

        // ---- sizes, measured with the font

        static int Wide(int size, params string[] samples)
        {
            var most = 0;
            foreach (var s in samples) most = Mathf.Max(most, PixelFont.Width(PixelFont.Normalize(s), size));
            return most + 2 * PlatePad;
        }

        /// <summary>The widest line a tank's plate can have: its name, its tank, its rate with the best place and the research, a time.</summary>
        int TankPlateWidth(LabRoom room, int size)
        {
            var plan = room.Plan;
            var most = "";
            foreach (var name in plan.GasName) if (name.Length > most.Length) most = name;
            var cap = 0;
            var rate = 0;
            var place = 0;
            foreach (var p in plan.PlacePercent) place = Mathf.Max(place, p);
            for (var g = 0; g < plan.Gases; g++)
            {
                var level = Mathf.Max(1, room.Level[g]);
                cap = Mathf.Max(cap, (int)(room.Capacity(g) / LabPlan.Unit));
                rate = Mathf.Max(rate, (int)((long)plan.Rate[g][level - 1] * place * (100 + room.GatherPercent) / 10000));
            }
            return Wide(size, most, cap + "/" + cap, "L" + room.Plan.MaxLevel + " +" + rate + " H", "8 H 88 M");
        }

        /// <summary>The widest line a machine's plate can have.</summary>
        int MachinePlateWidth(LabRoom room, int size) =>
            Wide(size, "Crafter " + room.Plan.MaxLevel, "Queue " + room.Plan.MaxSlots + "/" + room.Plan.MaxSlots, "Parts " + room.Plan.PartsMax + "/" + room.Plan.PartsMax, "Cells " + room.CellCapacity + "/" + room.CellCapacity, "8 H 88 M");

        /// <summary>The size the UiRoot says (2 on a phone), unless four tanks' plates would then overlap at the zoomed-in view: the gap between two neighbouring tanks in the picture then is what a plate may take.</summary>
        int PlateTextSize(LabRoom room)
        {
            if (z == 1) return 1;
            var a = picture.PlateNode(LabPicture.Machines[0]);
            var b = picture.PlateNode(LabPicture.Machines[1]);
            if (a == null || b == null) return z;
            var gap = Vector3.Distance(a.position, b.position) * picture.ArtPerUnit(picW - 6);
            return TankPlateWidth(room, z) <= gap ? z : 1;
        }

        Plate MakePlate(LabRoom room, string machine, Transform node)
        {
            var id = machine.StartsWith("collector_", StringComparison.Ordinal) ? machine.Substring("collector_".Length) : machine;
            var part = room.Plan.PartOf(id);
            var tank = part < room.Plan.Gases;
            int s = plateSize, pitch = 7 * s + 3, content = 3 * 7 * s + 15;
            int pw = tank ? TankPlateWidth(room, s) : MachinePlateWidth(room, s), ph = Mathf.Max(content + 8, big ? btn : 0), top = (ph - content) / 2;
            var p = new Plate { Id = id, Node = node, Part = part, W = pw, H = ph };
            p.Frame = Kit.Card(plateRoot, 0, 0, pw, ph, 3, Plain);
            p.Frame.raycastTarget = true;
            p.Rect = p.Frame.rectTransform;
            p.Frame.gameObject.AddComponent<LabClick>().Do = () => Pick(id);
            var colour = tank ? GasColor(room.Plan.GasId[part]) : id == "crafter" ? Palette.Chosen : id == "desk" ? Palette.Hex("#4fd1c5") : id == "store" ? Palette.Good : Palette.Hex("#cfa6ff");
            p.Text[0] = Kit.Text(p.Frame.transform, "", pw / 2f, top, tank ? colour : Palette.White, s, .5f);
            p.Text[1] = Kit.Text(p.Frame.transform, "", pw / 2f, top + pitch, Palette.White, s, .5f);
            p.Bar = Bar(p.Frame.transform, 4, top + 2 * pitch, pw - 8, 6, colour);
            p.Text[2] = Kit.Text(p.Frame.transform, "", pw / 2f, top + 2 * pitch + 9, Palette.Dim, s, .5f);
            return p;
        }

        /// <summary>Every frame: each plate goes to where the camera sees its anchor (kept inside the picture, on whole art pixels), says what its machine does now when that changed, and moves its bar.</summary>
        void PlaceAndFill(LabRoom room)
        {
            foreach (var p in plates)
            {
                var at = picture.Where(p.Node.position);
                var x = Mathf.Clamp(Mathf.RoundToInt(at.x * picW - p.W / 2f), 0, picW - p.W);
                var y = Mathf.Clamp(Mathf.RoundToInt(at.y * h - p.H / 2f), 0, h - p.H);
                p.Rect.anchoredPosition = new Vector2(x, -y);
                var on = chosen == p.Id;
                if (on != p.On) { p.On = on; p.Frame.sprite = Frames.Card(3, on ? Orange : Plain); }
                p.Bar(Fill(p, room));
            }
        }

        static long Mix(long h, long v) => h * 1000003L + v;

        static long Seconds(long ticks) => (ticks + 29) / 30;

        /// <summary>Works out the plate's signature (whole numbers: what its words say), puts the words right when it changed, and returns how full its bar is (0 to 1). Nothing is built when nothing changed.</summary>
        float Fill(Plate p, LabRoom room)
        {
            var plan = room.Plan;
            var part = p.Part;
            var level = room.Level[part];
            var up = room.UpPart == part ? room.UpLeft : -1;   // ticks left of its upgrade
            var sig = Mix(Mix(Mix(level, up < 0 ? -1 : Seconds(up)), part), room.Place);
            float share;
            if (part < plan.Gases)
            {
                var units = room.Units(part);
                var rate = LabText.PerHour(room, part, level);
                sig = Mix(Mix(Mix(sig, units), room.GatherPercent), rate);
                share = level == 0 || room.Capacity(part) == 0 ? 0f : (float)((double)room.Gas[part] / room.Capacity(part));
                if (sig != p.Sig) Say(p, sig, plan.GasName[part], level == 0 ? "Level " + plan.Opens[part] : units + "/" + (int)(room.Capacity(part) / LabPlan.Unit), level == 0 ? "" : up >= 0 ? LabText.Time(up) : "L" + level + " +" + rate + " H", up >= 0);
            }
            else if (p.Id == "crafter")
            {
                var job = room.QueueCount > 0 ? room.Queue[0] : -1;
                var left = job < 0 ? 0 : room.CraftLeft;
                sig = Mix(Mix(Mix(sig, job), Seconds(left)), room.QueueCount * 100 + room.Slots);
                share = job < 0 ? 0f : 1f - (float)left / room.CraftTicks(job);
                if (sig != p.Sig) Say(p, sig, "Crafter " + level, job < 0 ? "Idle" : plan.RecipeName[job], up >= 0 ? LabText.Time(up) : "Queue " + room.QueueCount + "/" + room.Slots, up >= 0);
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

        /// <summary>Writes the three lines of a plate (each cut to the plate's width) and remembers the signature they were made for.</summary>
        void Say(Plate p, long sig, string a, string b, string c, bool upgrading)
        {
            p.Sig = sig;
            var room = p.W - 2 * PlatePad;   // the words of a plate fit its width, cut short with a full stop when they do not
            p.Text[0].Text = Short(a, room, plateSize);
            p.Text[1].Text = Short(b, room, plateSize);
            p.Text[2].Text = Short(c, room, plateSize);
            p.Text[2].Color = upgrading ? Palette.Chosen : Palette.Dim;
        }
    }
}
