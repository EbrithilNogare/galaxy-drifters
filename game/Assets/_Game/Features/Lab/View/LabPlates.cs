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
    /// cells out of what it holds; the rack: parts out of what it holds). A plate stands on its machine: its bottom middle is on the model's anchor (the top of the machine), as the camera sees it this frame, so it follows the zoom
    /// and the tilt and never covers what it labels. The plates show only once the zoom is 60% done (before it, the ship is small and they would be a jumble) and fade in over the next 20%. The four tanks stand close together: the width
    /// of a tank's plate is the gap to its nearest neighbour less 2 art pixels, and a title that does not fit is the gas's symbol (data/labgases.json). Nothing is built per frame: a plate keeps its anchor and its texts, the words are
    /// made only when a number that goes into them (or the width) changed, the bar moves every frame. Text has the size the UiRoot says for the screen (2 on a phone) when four tanks' plates still fit side by side at the zoomed-in
    /// camera, else size 1. A press chooses the machine (orange outline) and its tab.</summary>
    public sealed partial class LabScreen
    {
        const float PlatesFrom = 0.6f, PlatesFade = 0.2f;
        const int Stem = 9;   // units of the pin between a plate and its machine

        /// <summary>The bar of a plate: a dark frame and the colour in it; its width follows the plate's.</summary>
        sealed class PlateBar
        {
            readonly RectTransform rect;
            readonly UiRects rects;
            readonly Color32 colour;
            int width, filled = -1;

            public PlateBar(Transform parent, int x, int y, int width, Color32 colour)
            {
                this.width = width; this.colour = colour;
                rect = Kit.Rect("Bar", parent, x, y, width, 6);
                rects = rect.gameObject.AddComponent<UiRects>();
                rects.raycastTarget = false;
            }

            public void Set(float share, int newWidth)
            {
                var now = Mathf.Clamp(Mathf.RoundToInt((newWidth - 2) * Mathf.Clamp01(share)), 0, Mathf.Max(0, newWidth - 2));
                if (now == filled && newWidth == width) return;
                filled = now;
                if (newWidth != width) { width = newWidth; rect.sizeDelta = new Vector2(width, 6); }
                rects.Clear();
                rects.Add(0, 0, width, 6, Palette.A(Palette.Holo, .3f));
                rects.Add(1, 1, width - 2, 4, Palette.Hex("#03090d"));
                rects.Add(1, 1, filled, 4, colour);
            }
        }

        sealed class Plate
        {
            public string Id;
            public Transform Node;
            public int Part, W, H, Natural, Pad, Top, Pitch;
            public bool Tank;
            public string Group;
            public GameObject Stem;
            public bool Below;   // the crafter's plate hangs under its anchor: above it, it would hide the tank behind
            public float AnchorX, AnchorY;
            public RectTransform Rect;
            public Image Frame;
            public UiText[] Text = new UiText[3];
            public PlateBar Bar;
            public bool On;
            public long Sig = long.MinValue;
        }

        readonly List<Plate> plates = new List<Plate>();
        RectTransform plateRoot;
        CanvasGroup plateFade;
        int plateSize = 1;

        /// <summary>The ids of the machines that have a plate on screen now (the tests read it).</summary>
        public IEnumerable<string> PlateIds { get { foreach (var p in plates) yield return p.Id; } }

        void BuildPlates(LabRoom room)
        {
            plates.Clear();
            plateRoot = Kit.Rect("Plates", root, 0, 0, picW, h);
            plateFade = plateRoot.gameObject.AddComponent<CanvasGroup>();
            plateFade.alpha = 0f; plateFade.blocksRaycasts = false;
            if (picture == null) return;
            plateSize = PlateTextSize(room);
            foreach (var machine in LabPicture.Machines)
            {
                var node = picture.PlateNode(machine);
                if (node != null) plates.Add(MakePlate(room, machine, node));
            }
        }

        // ---- sizes, measured with the font

        static int Wide(int size, int pad, params string[] samples)
        {
            var most = 0;
            foreach (var s in samples) most = Mathf.Max(most, UiFont.WidthUnits((s), size));
            return most + 2 * pad;
        }

        /// <summary>The widest line a tank's plate can have: its name, its tank, its rate with the best place and the research, a time.</summary>
        int TankPlateWidth(LabRoom room, int size, int pad)
        {
            var plan = room.Plan;
            var most = "";
            foreach (var name in plan.GasName) if (name.Length > most.Length) most = name;
            var cap = 0;
            var rate = 0;
            var place = 0;
            foreach (var percent in plan.PlacePercent) place = Mathf.Max(place, percent);
            for (var g = 0; g < plan.Gases; g++)
            {
                var level = Mathf.Max(1, room.Level[g]);
                cap = Mathf.Max(cap, (int)(room.Capacity(g) / LabPlan.Unit));
                rate = Mathf.Max(rate, (int)((long)plan.Rate[g][level - 1] * place * (100 + room.GatherPercent) / 10000));
            }
            return Wide(size, pad, most, cap + "/" + cap, "L" + plan.MaxLevel + " +" + rate + " H", "8 H 88 M");
        }

        /// <summary>The widest line a machine's plate can have.</summary>
        int MachinePlateWidth(LabRoom room, int size, int pad) =>
            Wide(size, pad, "Crafter " + room.Plan.MaxLevel, "Queue " + room.Plan.MaxSlots + "/" + room.Plan.MaxSlots, "Parts " + room.Plan.PartsMax + "/" + room.Plan.PartsMax, "Cells " + room.CellCapacity + "/" + room.CellCapacity, "8 H 88 M");

        /// <summary>The size the UiRoot says (2 on a phone), unless four tanks' plates would then overlap at the zoomed-in view: the gap between two neighbouring tanks in the picture then is what a plate may take.</summary>
        int PlateTextSize(LabRoom room)
        {
            if (z == 1) return 1;
            var a = picture.PlateNode(LabPicture.Machines[0]);
            var b = picture.PlateNode(LabPicture.Machines[1]);
            if (a == null || b == null) return z;
            var gap = Vector3.Distance(a.position, b.position) * picture.ArtPerUnit(picW - 6);
            return TankPlateWidth(room, z, 3) <= gap ? z : 1;
        }

        Plate MakePlate(LabRoom room, string machine, Transform node)
        {
            var id = machine.StartsWith("collector_", StringComparison.Ordinal) ? machine.Substring("collector_".Length) : machine;
            var part = room.Plan.PartOf(id == "specimen" ? "desk" : id);   // the specimen tube shows the desk's research
            var tank = id != "specimen" && part < room.Plan.Gases;
            int s = plateSize, pitch = 7 * s + 3, content = 3 * 7 * s + 15, pad = tank ? 3 : 6;
            int pw = tank ? TankPlateWidth(room, s, pad) : MachinePlateWidth(room, s, pad), ph = Mathf.Max(content + 8, big ? btn : 0), top = (ph - content) / 2;
            var p = new Plate { Id = id, Node = node, Part = part, W = pw, H = ph, Natural = pw, Pad = pad, Top = top, Pitch = pitch, Tank = tank };
            p.Group = Group(id);
            p.Frame = Kit.Card(plateRoot, 0, 0, pw, ph, 3, FrameStyle.Glass);
            p.Frame.raycastTarget = true;
            p.Rect = p.Frame.rectTransform;
            p.Frame.gameObject.AddComponent<LabClick>().Do = () => Pick(id);
            p.Below = id == "crafter";
            var stem = Kit.Rect("Stem", p.Frame.transform, 0, 0, 2, Stem);   // a pin from the plate to the machine
            if (p.Below) { stem.anchorMin = stem.anchorMax = new Vector2(.5f, 1f); stem.pivot = new Vector2(.5f, 0f); }
            else { stem.anchorMin = stem.anchorMax = new Vector2(.5f, 0f); stem.pivot = new Vector2(.5f, 1f); }
            stem.anchoredPosition = Vector2.zero;
            var line = stem.gameObject.AddComponent<UnityEngine.UI.Image>(); line.color = Palette.A(Palette.Holo, .8f); line.raycastTarget = false;
            var dot = Kit.Rect("Dot", stem, -2, p.Below ? -3 : Stem - 3, 6, 6).gameObject.AddComponent<UnityEngine.UI.Image>(); dot.sprite = Frames.Disc(); dot.color = Palette.Holo; dot.raycastTarget = false;
            p.Stem = stem.gameObject;
            var colour = tank ? GasColor(room.Plan.GasId[part]) : id == "crafter" ? Palette.Chosen : id == "specimen" ? Palette.Hex("#8ee08e") : id == "desk" ? Palette.Hex("#4fd1c5") : id == "store" ? Palette.Good : Palette.Hex("#cfa6ff");
            p.Text[0] = Kit.Text(p.Frame.transform, "", pw / 2f, top, tank ? colour : Palette.White, s, .5f);
            p.Text[1] = Kit.Text(p.Frame.transform, "", pw / 2f, top + pitch, Palette.White, s, .5f);
            p.Bar = new PlateBar(p.Frame.transform, 4, top + 2 * pitch, pw - 8, colour);
            p.Text[2] = Kit.Text(p.Frame.transform, "", pw / 2f, top + 2 * pitch + 9, Palette.Dim, s, .5f);
            return p;
        }

        /// <summary>Every frame once the zoom is far enough: each plate stands on its anchor as the camera sees it (kept inside the picture, on whole art pixels), a tank's plate is as wide as the room its neighbours leave, it says what its
        /// machine does now when that changed, and its bar moves.</summary>
        void PlaceAndFill(LabRoom room)
        {
            if (plateFade == null) return;
            var alpha = Mathf.Clamp01((Zoom - PlatesFrom) / PlatesFade);
            if (alpha != plateFade.alpha) { plateFade.alpha = alpha; plateFade.blocksRaycasts = alpha >= 0.5f; }
            if (alpha <= 0f) return;
            foreach (var p in plates)
            {
                var at = picture.Where(p.Node.position);
                p.AnchorX = at.x * picW; p.AnchorY = at.y * h;
            }
            var group = closeup ? Group(chosen) : null;
            foreach (var p in plates)
            {
                var shownNow = group == null || p.Group == group;   // close to a machine, only its own plates stay
                if (p.Frame.gameObject.activeSelf != shownNow) p.Frame.gameObject.SetActive(shownNow);
                if (!shownNow) continue;
                if (p.Tank) Resize(p, Mathf.Clamp(Mathf.RoundToInt(Gap(p)) - 2, 24, p.Natural));
                var x = Mathf.Clamp(Mathf.RoundToInt(p.AnchorX - p.W / 2f), 0, Mathf.Max(0, picW - p.W));
                var y = Mathf.Clamp(Mathf.RoundToInt(p.Below ? p.AnchorY + Stem : p.AnchorY - p.H - Stem), 0, Mathf.Max(0, h - p.H));   // the plate hangs on a pin: its stem's end is on the anchor
                p.Rect.anchoredPosition = new Vector2(x, -y);
                p.Stem.SetActive(y > 0 && y + p.H + Stem <= h + 2 && (!p.Below || y - Stem >= 0));
                var on = closeup && (chosen == p.Id || (chosen == "desk" && p.Id == "specimen"));
                if (on != p.On) { p.On = on; p.Frame.sprite = Frames.Panel(3, on ? Orange : FrameStyle.Glass); }
                p.Bar.Set(Fill(p, room), p.W - 8);
            }
        }

        /// <summary>The distance in the picture to the nearest other tank's plate (a large number when there is none).</summary>
        float Gap(Plate p)
        {
            var gap = 100000f;
            foreach (var q in plates)
                if (q != p && q.Tank) gap = Mathf.Min(gap, Mathf.Abs(q.AnchorX - p.AnchorX));
            return gap;
        }

        void Resize(Plate p, int width)
        {
            if (width == p.W) return;
            p.W = width;
            p.Rect.sizeDelta = new Vector2(width, p.H);
            p.Text[0].MoveTo(width / 2f, p.Top);
            p.Text[1].MoveTo(width / 2f, p.Top + p.Pitch);
            p.Text[2].MoveTo(width / 2f, p.Top + 2 * p.Pitch + 9);
            p.Sig = long.MinValue;   // the words are made again for the new width
        }
    }
}
