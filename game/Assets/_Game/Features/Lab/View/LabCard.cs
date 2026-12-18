using System;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The card the chosen plate grows (the user's pick "Plates on pins"): solid, in the Chosen style, on the side away from the chosen machine (the glass is the gauge): on a desktop in the dark top left (or at the bottom when the row needs the band, and at the bottom right for a machine on the left), at the bottom on a phone, joined to its plate by a line. It holds what that
    /// machine does: a collector its amount, rate, tank, time to full and its upgrade; the crafter its recipes with their costs and a Craft key each, the queue with a take-out key per job, and its upgrade; the rack and the store
    /// their numbers and upgrade; the desk and the specimen tube the research topics, their state and a Study key, the desk also its upgrade. Every key sends a <see cref="LabFeature"/> command; the Sim decides and its refusal shows
    /// at the card's foot. A card taller than the room it has scrolls (its title stays).</summary>
    public sealed partial class LabScreen
    {
        static readonly FrameStyle Solid = new FrameStyle(Palette.Chosen, Palette.Hex("#2e1a0aff"));   // the Chosen style, solid: the room never shows through words
        RectTransform cardBody;
        float cy, cardInner;
        Rect cardRect;

        /// <summary>The card's rect in the screen's units (zero when nothing is chosen; the tests read it).</summary>
        public Rect CardRect => cardRect;

        void BuildCard(LabRoom room)
        {
            cardRect = Rect.zero;
            if (chosen == null) return;
            var plan = room.Plan;
            float pad = 6 * z, titleH = LineH + 4 * z;
            var panel = Kit.Card(root, 8, 8, cardW, 40, 4, Solid);
            panel.raycastTarget = true;   // a press on the card is not a press on the room
            cardInner = cardW - 2 * pad;
            var gas = GasIndex(chosen);
            var part = chosen == "specimen" ? plan.PartOf("desk") : plan.PartOf(chosen);
            var title = gas >= 0 ? plan.PartName(gas) : chosen == "specimen" ? "Specimen" : plan.PartName(part);
            if (chosen != "specimen" && room.Level[part] > 0) title += " " + room.Level[part] + (room.UpPart == part ? " → " + room.UpTo : "");
            Kit.Text(panel.transform, LabKit.Short(title, cardInner, z), pad, pad, Palette.ChosenText, z);
            var scroll = UiScroll.Make(panel.transform, (int)pad, (int)(pad + titleH), (int)cardInner, 10);
            cardBody = scroll.Content;
            cy = 0;
            if (gas >= 0) Collector(room, gas);
            else if (chosen == "crafter") Crafter(room);
            else if (chosen == "rack") Words("Queue " + room.QueueCount + "/" + room.Slots + " slots", Palette.Text);
            else if (chosen == "store") { Words("Cells " + room.Cells + "/" + room.CellCapacity, Palette.Text); Words("Parts " + room.Parts + "/" + plan.PartsMax + " on the racks", Palette.Dim); }
            else Topics(room);
            if (chosen != "specimen" && !(gas >= 0 && room.Level[gas] == 0)) Upgrade(room, part);
            if (room.Message != null) { cy += 2 * z; Words(room.Message, Palette.Bad); }
            var end = Mathf.CeilToInt(cy);
            float newsTop = h - NewsH - 4 * z, most = big || cardBelow ? newsTop - 8 - (plateTop + 6) : newsTop - 16;
            var bodyH = Mathf.Min(end, Mathf.Max(btn, most - titleH - 2 * pad));
            var ch = Mathf.Round(titleH + bodyH + 2 * pad);
            var y = big || cardBelow ? Mathf.Round(newsTop - 8 - ch) : 8;
            var x = cardRight ? w - 8 - cardW : 8;   // the side away from the chosen machine
            var rt = panel.rectTransform;
            rt.sizeDelta = new Vector2(cardW, ch); rt.anchoredPosition = new Vector2(x, -y);
            scroll.Viewport.sizeDelta = new Vector2(cardInner, bodyH);
            scroll.SetContentHeight(end);
            cardRect = new Rect(x, y, cardW, ch);
            Link();
        }

        /// <summary>The line from the card to its plate.</summary>
        void Link()
        {
            foreach (var p in plates)
            {
                if (p.Id != chosen) continue;
                var mid = Mathf.Round(p.X + p.W / 2f);
                var a = new Vector2(mid > cardRect.center.x ? cardRect.xMax : cardRect.xMin, Mathf.Round(cardRect.y + 10 * z));
                var b = new Vector2(mid, p.Y > a.y ? p.Y : p.Y + p.H);
                if (mid >= cardRect.xMin && mid <= cardRect.xMax) { a.x = mid; a.y = cardRect.y > p.Y ? cardRect.y : cardRect.yMax; }
                LabKit.Elbow(lineRoot, a, b, Palette.A(Palette.Chosen, .7f), true);
            }
        }

        // ---- rows of the card

        /// <summary>Wrapped words; returns the first line (a live line changes it).</summary>
        UiText Words(string text, Color32 colour, float width = 0)
        {
            UiText first = null;
            foreach (var line in LabKit.Wrap(text, width > 0 ? width : cardInner, z))
            {
                var t = Kit.Text(cardBody, line, 0, cy, colour, z);
                first ??= t;
                cy += LineH;
            }
            if (first == null) { first = Kit.Text(cardBody, "", 0, cy, colour, z); cy += LineH; }
            return first;
        }

        /// <summary>A line of words that follows the lab five times a second.</summary>
        void Live(Func<LabRoom, string> say, Color32 colour)
        {
            var t = Words("", colour);
            var last = "";
            live.Add(r => { var s = say(r); if (s == last) return; last = s; t.Text = LabKit.Short(s, cardInner, z); });
        }

        UiButton Key(string label, Action press, bool can, float x, float width)
        {
            var b = Kit.Button(cardBody, x, cy, Mathf.RoundToInt(width), btn, label, () => press(), z);
            b.Interactable = can;
            return b;
        }

        /// <summary>Words on the left with a key on their right, as high as the higher of the two.</summary>
        void Row(string text, Color32 colour, string label, Action press, bool can, string second = null, Color32? secondColour = null)
        {
            var kw = Kit.KeyWidth(label, z, big ? 3 * btn / 2 : 44);
            var top = cy;
            var textW = cardInner - kw - 6 * z;
            var lines = LabKit.Wrap(text, textW, z).Count + (second == null ? 0 : LabKit.Wrap(second, textW, z).Count);
            var rowH = Mathf.Max(lines * LineH, btn);
            cy = top + Mathf.Round((rowH - lines * LineH) / 2f);
            Words(text, colour, textW);
            if (second != null) Words(second, secondColour ?? Palette.Dim, textW);
            cy = top + Mathf.Round((rowH - btn) / 2f);
            Key(label, press, can, cardInner - kw, kw);
            cy = top + rowH + 4 * z;
        }

        void Gap() => cy += 4 * z;

        // ---- what each machine's card holds

        void Collector(LabRoom room, int g)
        {
            var plan = room.Plan;
            if (room.Level[g] == 0) { Words("Opens at level " + plan.Opens[g] + ".", Palette.Dim); return; }
            Live(r => r.Units(g) + "/" + (int)(r.Capacity(g) / LabPlan.Unit) + "  +" + LabText.PerHour(r, g, r.Level[g]) + "/H", Palette.Text);
            Live(r => { var t = r.TicksToFull(g); return t == 0 ? "The tank is full." : t < 0 ? "Not gathering." : "Full in " + LabText.Time(t); }, Palette.Good);
            Words("Place " + plan.PlaceId[room.Place] + " x" + (plan.PlacePercent[room.Place] / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ", research +" + room.GatherPercent + " %", Palette.Dim);
            Gap();
        }

        void Crafter(LabRoom room)
        {
            var plan = room.Plan;
            for (var r = 0; r < plan.Recipes; r++)
            {
                var id = plan.RecipeId[r];
                var locked = PlayerLevel() < plan.RecipeLevel[r];
                Row(plan.RecipeName[r] + "  " + LabText.Time(room.CraftTicks(r)), Palette.Text, "Craft", () => Send(LabFeature.CraftOf(id)), !locked,
                    locked ? "Needs level " + plan.RecipeLevel[r] : RecipeCost(plan, r), locked ? Palette.Bad : Palette.LodeText);
            }
            Words("Queue " + room.QueueCount + "/" + room.Slots, Palette.Dim);
            if (room.QueueCount == 0) Words("Nothing is queued.", Palette.Dim);
            for (var i = 0; i < room.QueueCount; i++)
            {
                var at = i;
                var top = cy;
                var kw = big ? btn : 22;
                if (i == 0)
                {
                    var bar = new LabBar(cardBody, 0, top + (btn - (9 * z + 2)) / 2f, cardInner - kw - 6 * z, 9 * z + 2, Palette.Chosen, z, "1 " + plan.RecipeName[room.Queue[0]]);
                    live.Add(r => { if (r.QueueCount == 0) return; bar.Set(1f - (float)r.CraftLeft / r.CraftTicks(r.Queue[0])); bar.Right.Text = LabText.Time(r.CraftLeft); });
                }
                else { cy = top + Mathf.Round((btn - LineH) / 2f); Words((i + 1) + " " + LabText.Job(room, i) + "  waiting", Palette.Text); }
                cy = top;
                Key("X", () => Send(LabFeature.UnqueueOf(at)), true, cardInner - kw, kw);
                cy = top + btn + 4 * z;
            }
            Gap();
        }

        void Topics(LabRoom room)
        {
            var plan = room.Plan;
            for (var t = 0; t < plan.Topics; t++)
            {
                var topic = t;
                if (room.ResTopic == t)
                {
                    var bar = new LabBar(cardBody, 0, cy, cardInner, 9 * z + 2, Palette.Holo, z, plan.TopicName[t]);
                    live.Add(r => { if (r.ResTopic != topic) return; bar.Set(1f - (float)r.ResLeft / r.StudyTicks(topic)); bar.Right.Text = LabText.Time(r.ResLeft); });
                    cy += 9 * z + 2 + 4 * z;
                    continue;
                }
                var no = Blocked(room, t);
                if (no == null) Row(plan.TopicName[t], Palette.Text, "Study", () => Send(LabFeature.StudyOf(plan.TopicId[topic])), room.ResTopic < 0, LabText.Time(room.StudyTicks(t)));
                else Words(plan.TopicName[t] + ": " + no, no == "Done" ? Palette.Good : Palette.Dim);
            }
            Gap();
        }

        /// <summary>Why a topic cannot start, or null when it can.</summary>
        string Blocked(LabRoom room, int t)
        {
            var plan = room.Plan;
            if (room.Finished[t]) return "Done";
            if (PlayerLevel() < plan.TopicLevel[t]) return "Needs level " + plan.TopicLevel[t];
            var before = plan.TopicAfter[t];
            if (before >= 0 && !room.Finished[before]) return "After " + plan.TopicName[before];
            if (plan.TopicFrom[t] == LabPlan.FromBook && !room.Owned[t]) return "Needs a book";
            if (plan.TopicFrom[t] == LabPlan.FromDrop && !room.Owned[t]) return "Needs a drop";
            return null;
        }

        /// <summary>The part's upgrade: running (its bar, time left and what was paid), at the top level, or the next level with what it brings, costs and needs, and the Upgrade key.</summary>
        void Upgrade(LabRoom room, int part)
        {
            var plan = room.Plan;
            var level = room.Level[part];
            if (room.UpPart == part)
            {
                Words("Paid " + UpCost(room, part, room.UpTo - 2), Palette.Dim);
                var bar = new LabBar(cardBody, 0, cy, cardInner, 9 * z + 2, Palette.Chosen, z, "Upgrading");
                live.Add(r => { if (r.UpPart != part) return; bar.Set(1f - (float)r.UpLeft / r.UpgradeTicks(r.UpTo)); bar.Right.Text = LabText.Time(r.UpLeft) + " left"; });
                cy += 9 * z + 2 + 4 * z;
                return;
            }
            if (level >= plan.MaxLevel) { Words("At its top level.", Palette.Dim); return; }
            var to = level + 1;
            var step = to - 2;
            var brings = part < plan.Gases ? "+" + LabText.PerHour(room, part, to) + "/H, tank " + plan.Tank[part][to - 1]
                : part == plan.PartOf("rack") ? "Queue " + plan.Slots(to) + " slots" : part == plan.PartOf("store") ? "Holds " + plan.StoreCapacity(to) + " cells"
                : (part == plan.PartOf("crafter") ? "Jobs take " + plan.CrafterPercent : "Studies take " + plan.DeskPercent) + " % of the time";
            Words("Level " + to + ": " + brings, Palette.Dim);
            Words(UpCost(room, part, step) + ", " + LabText.Time(room.UpgradeTicks(to)), Palette.LodeText);
            if (PlayerLevel() < plan.UpLevel[step]) Words("Needs level " + plan.UpLevel[step], Palette.Bad);
            if (room.UpPart >= 0) Words("One upgrade at a time: " + plan.PartName(room.UpPart) + " first.", Palette.Dim);
            var id = plan.PartId(part);
            Key("Upgrade", () => Send(LabFeature.UpgradeOf(id)), room.UpPart < 0, 0, cardInner);
            cy += btn + 4 * z;
        }

        string UpCost(LabRoom room, int part, int step) => LabText.Num(room.Plan.UpGas[step]) + " " + Symbol(room.Plan, room.Plan.UpgradeGas(part)) + " + " + LabText.Lode(room.Plan.UpLode[step]) + " LD";

        string RecipeCost(LabPlan plan, int r)
        {
            var text = "";
            for (var g = 0; g < plan.Gases; g++) if (plan.Cost[r][g] > 0) text += (text.Length > 0 ? " + " : "") + plan.Cost[r][g] + " " + Symbol(plan, g);
            return text;
        }
    }
}
