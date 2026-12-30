using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Trade.View
{
    /// <summary>The colours of a freight plate: stencil ink on yellow paint. <see cref="Dim"/>: a name that cannot be bought now; <see cref="Dull"/>: the paint of one of no use, or out of reach; <see cref="Bad"/>: a price the player cannot pay.</summary>
    public static class PlateInk
    {
        public static readonly Color32 Text = Palette.Hex("#17120a"), Dim = Palette.Hex("#33270c"), Bad = Palette.Hex("#8a0008");
        public static readonly Color32 Face = Palette.Hex("#e2a92c"), Dull = Palette.Hex("#ad8a45"), Picked = Palette.Hex("#ffd45c"), Frame = Palette.Hex("#0b0d11"), Edge = Palette.Hex("#2b2f38");
    }

    /// <summary>The freight plate of a platform with its words: a world-space canvas in the plane of the model's plate, over it and as large or larger, so that its words have the GUI's own sizes on every screen: a black board with
    /// two lamps and a yellow face, the name on it (one line, or two when it is long; never cut) and the price under it, larger. The platforms' cables hang between the back row and the camera: the canvas is drawn at the same
    /// place of the picture but nearer to the camera (<see cref="HoldCard"/>), so no cable crosses its words.</summary>
    sealed partial class TradeHall
    {
        /// <summary>The model's plate in metres: its board's width, height, and how far its upper edge is over the middle of the yellow face.</summary>
        const float BoardWide = 17f, BoardHigh = 5.8f, BoardTop = 2.9f;
        /// <summary>The words' sizes on a desktop and a phone, and how far a long name may shrink before it takes a second line.</summary>
        const float DeskName = 1.3f, DeskPrice = 1.9f, PhoneName = 1.5f, PhonePrice = 2f, Shrink = .88f;
        /// <summary>The board in the GUI's units: its black sides with the lamps, its rim, the space round the words, and the least space between two plates of a row.</summary>
        const float Side = 7f, Rim = 2f, Pad = 3f, Gap = 4f, CountGap = 8f;
        /// <summary>How near the camera a plate is drawn, as a share of its real distance: before the front row's cables.</summary>
        const float FrontNear = .97f, BackNear = .72f;

        readonly Vector3[] cardAt = new Vector3[Slots];
        readonly Quaternion[] cardTurn = new Quaternion[Slots];
        readonly Vector3[] corners = new Vector3[4];

        /// <summary>The words on a platform's plate: <paramref name="title"/> (null: none, a blank plate) and the price, each in its colour; <paramref name="count"/>: how many there are, left of the price, both smaller then; <paramref name="dull"/>: on faded paint.</summary>
        public void Plate(int slot, string title, string price, Color32 titleColour, Color32 priceColour, bool dull = false, bool picked = false, string count = null)
        {
            if (slot < 0 || slot >= Slots) return;
            if (plates[slot]) Scrap.Kill(plates[slot]);
            plates[slot] = null;
            dirty = 2;
            if (title == null || PlateFace(slot) is not { } face) return;
            Face(SideOf(slot));
            var back = Back();
            var centre = face.bounds.center;
            var top = centre + Vector3.up * (BoardTop * Metre) - back * (.15f * Metre);
            float across = Units(top, Vector3.Cross(Vector3.up, back), true), up = Units(top, Vector3.up, false);   // the GUI's units a metre takes there
            float name = big ? PhoneName : DeskName, most = big ? PhonePrice : DeskPrice;
            var inner = Mathf.Min(PlatformWide * across, RowRoom(slot) - Gap) - 2f * (Side + Pad);
            var names = Lines(title, name, inner);
            var wide = 1f;
            foreach (var l in names) wide = Mathf.Max(wide, UiFont.Width(l, 1f));
            var nameSize = Mathf.Min(name, inner / wide);
            var under = count == null ? UiFont.Width(price, 1f) : UiFont.Width(count, 1f) + CountGap + UiFont.Width(price, 1f);
            var apart = count != null && inner / under < .8f * name;   // thousands of pieces: the count gets a line of its own
            if (apart) under = Mathf.Max(UiFont.Width(count, 1f), UiFont.Width(price, 1f));
            var priceSize = Mathf.Min(count == null ? most : name, inner / Mathf.Max(1f, under));
            float line = UiFont.Cap * nameSize + 3f, words = names.Count * line + 1f + UiFont.Cap * priceSize + (apart ? UiFont.Cap * priceSize + 3f : 0f);
            var width = Mathf.Ceil(Mathf.Max(BoardWide * across, Mathf.Max(wide * nameSize, under * priceSize) + 2f * (Side + Pad)));
            var height = Mathf.Ceil(Mathf.Max(BoardHigh * up, words + 2f * (Rim + Pad)));

            var go = new GameObject("Plate " + slot, typeof(RectTransform));
            go.transform.SetParent(room, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(.5f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            var near = Near(slot);
            go.transform.localScale = new Vector3(near / (across * CellMetres), near / (up * CellMetres), near / (up * CellMetres));   // a unit of the canvas is one of the GUI's in the picture, both ways
            cardAt[slot] = pivots[slot].InverseTransformPoint(top);
            cardTurn[slot] = Quaternion.Inverse(pivots[slot].rotation) * Quaternion.LookRotation(back, Vector3.up);
            var paint = picked ? PlateInk.Picked : dull ? PlateInk.Dull : PlateInk.Face;
            Kit.Cut(rt, 0, 0, width, height, 3, new FrameStyle(picked ? Palette.Holo : PlateInk.Edge, PlateInk.Frame));
            Kit.Cut(rt, Side, Rim, width - 2f * Side, height - 2f * Rim, 2, new FrameStyle(paint, paint, paint));
            Lamp(rt, Side / 2f, height / 2f, picked ? Palette.Holo : Palette.Good);
            Lamp(rt, width - Side / 2f, height / 2f, picked ? Palette.Holo : Palette.Amber);
            var y = (height - words) / 2f;
            foreach (var l in names) { Kit.Text(rt, l, width / 2f, y, titleColour, nameSize, .5f); y += line; }
            if (apart) { Kit.Text(rt, count, width / 2f, y + 1f, titleColour, priceSize, .5f); y += UiFont.Cap * priceSize + 3f; }
            if (count == null || apart) Kit.Text(rt, price, width / 2f, y + 1f, priceColour, priceSize, .5f);
            else
            {
                Kit.Text(rt, count, Side + Pad, y + 1f, titleColour, priceSize);
                Kit.Text(rt, price, width - Side - Pad, y + 1f, priceColour, priceSize, 1f);
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            plates[slot] = go;
            HoldCard(slot, eyes[SideOf(slot)]);
        }

        static void Lamp(RectTransform board, float x, float y, Color32 colour) => Kit.Rect("Lamp", board, x - 1.5f, y - 1.5f, 3f, 3f).gameObject.AddComponent<Image>().color = colour;

        static float Near(int slot) => RowOf(slot) == 0 ? FrontNear : BackNear;

        /// <summary>Puts a plate where its platform has it, then toward the camera along the line of sight and as much smaller: the picture is the same, but nothing hangs before it.</summary>
        void HoldCard(int slot, Vector3 eye)
        {
            if (!plates[slot]) return;
            plates[slot].transform.SetPositionAndRotation(Vector3.LerpUnclamped(eye, pivots[slot].TransformPoint(cardAt[slot]), Near(slot)), pivots[slot].rotation * cardTurn[slot]);
        }

        /// <summary>How many of the GUI's units a metre along <paramref name="way"/> takes at a place, across or up the picture.</summary>
        float Units(Vector3 at, Vector3 way, bool across)
        {
            var d = picture.Where(at + way.normalized * Metre) - picture.Where(at);
            return Mathf.Max(.01f, across ? Mathf.Abs(d.x) * unitsWide : Mathf.Abs(d.y) * unitsWide / picture.Aspect);
        }

        /// <summary>A name on one line when it needs to shrink no more than <see cref="Shrink"/> for <paramref name="most"/>, else on two, split at the space that makes the wider line narrowest.</summary>
        static List<string> Lines(string title, float size, float most)
        {
            var best = new List<string> { title };
            var widest = UiFont.Width(title, size);
            if (widest * Shrink <= most) return best;
            for (var i = title.IndexOf(' '); i > 0; i = title.IndexOf(' ', i + 1))
            {
                string first = title.Substring(0, i), rest = title.Substring(i + 1);
                var wide = Mathf.Max(UiFont.Width(first, size), UiFont.Width(rest, size));
                if (wide >= widest) continue;
                widest = wide;
                best = new List<string> { first, rest };
            }
            return best;
        }

        /// <summary>How far a platform is from the next one in its row in the picture, in the GUI's units: no plate may be wider.</summary>
        float RowRoom(int slot)
        {
            var least = float.MaxValue;
            for (var i = 0; i < Slots; i++)
                if (i != slot && anchors[i] && SideOf(i) == SideOf(slot) && RowOf(i) == RowOf(slot))
                    least = Mathf.Min(least, Mathf.Abs(picture.Where(anchors[i].position).x - picture.Where(anchors[slot].position).x) * unitsWide);
            return least;
        }

        /// <summary>The box of a platform's plate in the picture while it rests (0..1 from the top left), or a zero rect.</summary>
        public Rect CardBox(int slot)
        {
            Rest();
            var r = CardNow(slot);
            Place();
            return r;
        }

        Rect CardNow(int slot)
        {
            if (slot < 0 || slot >= Slots || !plates[slot]) return Rect.zero;
            Face(SideOf(slot));
            ((RectTransform)plates[slot].transform).GetWorldCorners(corners);
            return InPicture(corners);
        }
    }
}
