using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The card the chosen plate grows (the user's pick "Plates on pins"): solid, in the Chosen style, at the bottom left over the empty floor of the gas bay, under the collectors and left of the crafter and its plate
    /// (the plates never move for it), joined to its plate by a line that crosses no words (LabLink.cs). It holds what that machine does: a collector its amount, rate, tank, time to full and its upgrade; the crafter its
    /// recipes with their costs and a Craft key each, the queue with a take-out key per job, and its upgrade (in two columns when one does not fit); the rack and the store their numbers and upgrade; the desk and the specimen tube
    /// the research topics, their state and a Study key, the desk also its upgrade. Every key sends a <see cref="LabFeature"/> command; the Sim decides and its refusal shows at the card's foot. A card taller than the room it has
    /// scrolls (its title stays).</summary>
    public sealed partial class LabScreen
    {
        static readonly FrameStyle Solid = new FrameStyle(Palette.Chosen, Palette.Hex("#2e1a0aff"));   // the Chosen style, solid: the room never shows through words
        RectTransform cardBody;
        float cx, cy, cardInner;
        Rect cardRect;

        /// <summary>The card's rect in the screen's units (zero when nothing is chosen; the tests read it).</summary>
        public Rect CardRect => cardRect;

        void BuildCard(LabRoom room)
        {
            cardRect = Rect.zero;
            links.Clear();
            if (chosen == null) return;
            // the space: under the collectors (and the plates that hang lower), left of the crafter and its plate
            var floor = 0f;
            for (var g = 0; g < room.Plan.Gases; g++) floor = Mathf.Max(floor, picture.BoxOfGas(g).yMax * h);
            var crafterPlate = PlateRect("crafter");
            var rackPlate = PlateRect("rack");
            var wide = Mathf.Min(picture.Box("crafter").xMin * w, crafterPlate.width > 0 ? crafterPlate.x : w) - 16;   // the crafter's long card shows the queue itself: it may stand over the queue's plate
            var limit = Mathf.Min(wide, Mathf.Min(picture.Box("rack").xMin * w, rackPlate.width > 0 ? rackPlate.x : w) - 16);
            foreach (var p in plates) if (p.Id != "crafter" && p.Id != "rack" && p.X < 8 + limit && p.X + p.W > 8) floor = Mathf.Max(floor, p.Y + p.H);
            var most = h - 6 - (floor + 4);
            float pad = 6 * z, one = Mathf.Min(big ? 460 : 260, limit);
            var keep = live.Count;
            var panel = Card(room, one, 0f, most, out var fits);
            if (!fits && chosen == "crafter")   // the longest card: the queue beside the recipes and the upgrade
            {
                var gutter = 8 * z;
                var columns = Mathf.Floor(Mathf.Min(2 * (one - 2 * pad), wide - 2 * pad - gutter));
                if (columns >= (big ? 440 : 340))
                {
                    Kill(panel);
                    live.RemoveRange(keep, live.Count - keep);
                    Card(room, columns + gutter + 2 * pad, Mathf.Round(columns * (big ? .53f : .55f)), most, out _);
                }
            }
            Link();
        }

        /// <summary>The card, <paramref name="width"/> wide, at most <paramref name="most"/> high; <paramref name="column"/> above 0: two columns, the first that wide (the crafter's queue in the second).
        /// <paramref name="fits"/>: all of it shows without scrolling.</summary>
        GameObject Card(LabRoom room, float width, float column, float most, out bool fits)
        {
            var plan = room.Plan;
            float pad = 6 * z, titleH = LineH + 4 * z;
            var panel = Kit.Card(root, 8, 8, width, 40, 4, Solid);
            panel.raycastTarget = true;   // a press on the card is not a press on the room
            var inner = width - 2 * pad;
            cardInner = column > 0 ? column : inner;
            var gas = GasIndex(chosen);
            var part = chosen == "specimen" ? plan.PartOf("desk") : plan.PartOf(chosen);
            var title = gas >= 0 ? plan.PartName(gas) : chosen == "specimen" ? "Specimen" : plan.PartName(part);
            if (chosen != "specimen" && room.Level[part] > 0) title += " " + room.Level[part] + (room.UpPart == part ? " → " + room.UpTo : "");
            Kit.Text(panel.transform, LabKit.Short(title, inner, z), pad, pad, Palette.ChosenText, z);
            var scroll = UiScroll.Make(panel.transform, (int)pad, (int)(pad + titleH), (int)inner, 10);
            cardBody = scroll.Content;
            cx = 0; cy = 0;
            if (gas >= 0) Collector(room, gas);
            else if (chosen == "crafter") { Recipes(room); if (column <= 0) { Queue(room); Gap(); } else Gap(); }
            else if (chosen == "rack") Words("Queue " + room.QueueCount + "/" + room.Slots + " slots", Palette.Text);
            else if (chosen == "store") { Words("Cells " + room.Cells + "/" + room.CellCapacity, Palette.Text); Words("Parts " + room.Parts + "/" + plan.PartsMax + " on the racks", Palette.Dim); }
            else Topics(room);
            if (chosen != "specimen" && !(gas >= 0 && room.Level[gas] == 0)) Upgrade(room, part);
            if (room.Message != null) { cy += 2 * z; Words(room.Message, Palette.Bad); }
            var end = cy;
            if (column > 0)
            {
                cx = column + 8 * z; cardInner = inner - cx; cy = 0;
                Queue(room);
                end = Mathf.Max(end, cy); cx = 0; cardInner = column;
            }
            var tall = Mathf.CeilToInt(end);
            var bodyH = Mathf.Min(tall, Mathf.Max(btn, most - titleH - 2 * pad));
            fits = tall <= bodyH;
            var ch = Mathf.Round(titleH + bodyH + 2 * pad);
            var y = Mathf.Round(h - 6 - ch);
            var rt = panel.rectTransform;
            rt.sizeDelta = new Vector2(width, ch); rt.anchoredPosition = new Vector2(8, -y);
            scroll.Viewport.sizeDelta = new Vector2(inner, bodyH);
            scroll.SetContentHeight(tall);
            cardRect = new Rect(8, y, width, ch);
            return panel.gameObject;
        }

        // ---- rows of the card

        /// <summary>Wrapped words; returns the first line (a live line changes it).</summary>
        UiText Words(string text, Color32 colour, float width = 0)
        {
            UiText first = null;
            foreach (var line in LabKit.Wrap(text, width > 0 ? width : cardInner, z))
            {
                var t = Kit.Text(cardBody, line, cx, cy, colour, z);
                first ??= t;
                cy += LineH;
            }
            if (first == null) { first = Kit.Text(cardBody, "", cx, cy, colour, z); cy += LineH; }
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
            var b = Kit.Button(cardBody, cx + x, cy, Mathf.RoundToInt(width), btn, label, () => press(), z);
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

        void Recipes(LabRoom room)
        {
            var plan = room.Plan;
            for (var r = 0; r < plan.Recipes; r++)
            {
                var id = plan.RecipeId[r];
                var locked = PlayerLevel() < plan.RecipeLevel[r];
                Row(plan.RecipeName[r] + "  " + LabText.Time(room.CraftTicks(r)), Palette.Text, "Craft", () => Send(LabFeature.CraftOf(id)), !locked,
                    locked ? "Needs level " + plan.RecipeLevel[r] : RecipeCost(plan, r), locked ? Palette.Bad : Palette.LodeText);
            }
        }

        void Queue(LabRoom room)
        {
            var plan = room.Plan;
            Words("Queue " + room.QueueCount + "/" + room.Slots, Palette.Dim);
            if (room.QueueCount == 0) Words("Nothing is queued.", Palette.Dim);
            for (var i = 0; i < room.QueueCount; i++)
            {
                var at = i;
                var top = cy;
                var kw = big ? btn : 22;
                var free = cardInner - kw - 6 * z;   // what is left of the row beside its key
                if (i == 0) Running(room, top, free);
                else
                {
                    var text = (i + 1) + " " + LabText.Job(room, i) + "  waiting";
                    cy = top + Mathf.Round((btn - LabKit.Wrap(text, free, z).Count * LineH) / 2f);
                    Words(text, Palette.Text, free);
                }
                cy = top;
                Key("X", () => Send(LabFeature.UnqueueOf(at)), true, cardInner - kw, kw);
                cy = top + btn + 4 * z;
            }
        }

        /// <summary>The job at work, <paramref name="width"/> wide: a bar with its name and time left in it, or, where both do not fit side by side, the name, the time under it and a thin bar.</summary>
        void Running(LabRoom room, float top, float width)
        {
            var name = "1 " + room.Plan.RecipeName[room.Queue[0]];
            float Share(LabRoom r) => 1f - (float)r.CraftLeft / r.CraftTicks(r.Queue[0]);
            if (UiFont.WidthUnits(name + LabText.Time(room.CraftTicks(room.Queue[0])), z) + 14 * z <= width)
            {
                var bar = new LabBar(cardBody, cx, top + (btn - (9 * z + 2)) / 2f, width, 9 * z + 2, Palette.Chosen, z, name);
                live.Add(r => { if (r.QueueCount == 0) return; bar.Set(Share(r)); bar.Right.Text = LabText.Time(r.CraftLeft); });
                return;
            }
            cy = top + Mathf.Round((btn - 2 * LineH - 4 * z) / 2f);
            Words(LabKit.Short(name, width, z), Palette.Text, width);
            var left = Words("", Palette.Dim, width);
            var thin = new LabBar(cardBody, cx, cy, width, 3 * z, Palette.Chosen);
            live.Add(r => { if (r.QueueCount == 0) return; thin.Set(Share(r)); left.Text = LabText.Time(r.CraftLeft); });
        }

        void Topics(LabRoom room)
        {
            var plan = room.Plan;
            for (var t = 0; t < plan.Topics; t++)
            {
                var topic = t;
                if (room.ResTopic == t)
                {
                    var bar = new LabBar(cardBody, cx, cy, cardInner, 9 * z + 2, Palette.Holo, z, plan.TopicName[t]);
                    live.Add(r => { if (r.ResTopic != topic) return; bar.Set(Studied(r, topic)); bar.Right.Text = LabText.Time(r.ResLeft); });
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
                var bar = new LabBar(cardBody, cx, cy, cardInner, 9 * z + 2, Palette.Chosen, z, "Upgrading");
                live.Add(r => { if (r.UpPart != part) return; bar.Set(1f - (float)r.UpLeft / r.UpgradeTicks(r.UpTo)); bar.Right.Text = LabText.Time(r.UpLeft) + " left"; });
                cy += 9 * z + 2 + 4 * z;
                return;
            }
            if (level >= plan.Top(part)) { Words("At its top level.", Palette.Dim); return; }
            var to = level + 1;
            var step = to - 2;
            var brings = part < plan.Gases ? "+" + LabText.PerHour(room, part, to) + "/H, tank " + plan.Tank[part][to - 1]
                : part == plan.PartOf("rack") ? "Queue " + plan.Slots(to) + " slots" : part == plan.PartOf("store") ? "Holds " + plan.StoreCapacity(to) + " cells"
                : (part == plan.PartOf("crafter") ? "Jobs take " + plan.CrafterPercent : "Studies take " + plan.DeskPercent) + " % of the time";
            var says = new List<(string Text, Color32 Ink)> { ("Level " + to + ": " + brings, Palette.Dim), (UpCost(room, part, step) + ", " + LabText.Time(room.UpgradeTicks(to)), Palette.LodeText) };
            if (PlayerLevel() < plan.UpLevel[step]) says.Add(("Needs level " + plan.UpLevel[step], Palette.Bad));
            if (room.UpPart >= 0) says.Add(("One upgrade at a time: " + plan.PartName(room.UpPart) + " first.", Palette.Dim));
            var id = plan.PartId(part);
            // a phone's card is wide and low: the key stands beside its words there, under them everywhere else
            var beside = big && cardInner >= 360;
            var kw = beside ? Kit.KeyWidth("Upgrade", z, 3 * btn / 2) : cardInner;
            var textW = beside ? cardInner - kw - 6 * z : cardInner;
            var top = cy;
            var lines = 0;
            if (beside) { foreach (var s in says) lines += LabKit.Wrap(s.Text, textW, z).Count; cy = top + Mathf.Max(0f, Mathf.Round((btn - lines * LineH) / 2f)); }
            foreach (var s in says) Words(s.Text, s.Ink, textW);
            var end = cy;
            if (beside) cy = top + Mathf.Max(0f, Mathf.Round((lines * LineH - btn) / 2f));
            Key("Upgrade", () => Send(LabFeature.UpgradeOf(id)), room.UpPart < 0, cardInner - kw, kw);
            cy = (beside ? Mathf.Max(end, cy + btn) : cy + btn) + 4 * z;
        }

        string UpCost(LabRoom room, int part, int step) => LabText.Num(room.Plan.UpGas[step]) + " " + Symbol(room.Plan, room.Plan.UpgradeGas(part)) + " + " + LabText.Lode(room.Plan.UpLode[step]) + " LD"
            + (room.Plan.UpAntimatter[step] > 0 ? " + " + LabText.Num(room.Plan.UpAntimatter[step]) + " AM" : "");

        string RecipeCost(LabPlan plan, int r)
        {
            var text = "";
            for (var g = 0; g < plan.Gases; g++) if (plan.Cost[r][g] > 0) text += (text.Length > 0 ? " + " : "") + plan.Cost[r][g] + " " + Symbol(plan, g);
            return text;
        }
    }
}
