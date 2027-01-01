using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The orders of the Active tab as cards in one row: the main order first, twice as wide and as a poster (the user's pick, 2027-01-01: MissionsScreen.Poster.cs), then the open side missions, then the contracts, each with a small 3D picture of what it is about (the ore, the miners, the enemy, the station; an icon for a place
    /// nobody has seen), its name, how far it is and a bar; a mark on the picture says the ship lacks something. The bounties taken follow the contracts. The free place after them takes a contract.
    /// With more than four places a card is its picture and bar alone (the words under the table name the chosen one).</summary>
    public sealed partial class MissionsScreen
    {
        readonly PictureQueue pictures = new PictureQueue();
        readonly List<Object> pictureMade = new List<Object>();   // the materials of the ore's veins

        List<string> OrderKeys(in Orders o)
        {
            var list = new List<string>();
            if (MissionsFeature.Current(view.Data, o) != null) list.Add(MissionsFeature.Main);
            var missions = view.Data.Get(MainMission.Topic());
            for (var i = 0; i < missions.Count; i++) if (MissionsFeature.IsOpen(missions, o, i)) list.Add(MissionsFeature.SideKey(missions[i].Id));
            for (var i = 0; i < o.Active.Count; i++) list.Add(MissionsFeature.Contract(i));
            for (var i = 0; i < taken.Count; i++) list.Add(MissionsFeature.BountyKey(taken[i].Id));
            return list;
        }

        UiScroll cardRow;   // the row when the cards do not fit, else null
        float slid;         // how far it is slid: kept when the screen is made again
        string inView;      // the order last brought into sight

        /// <summary>The cards from <paramref name="y"/> down. When one row would make them narrower than a finger on a phone, or than a picture can be told on a desktop, the row slides sideways (a drag, the wheel), the last card in sight cut in half.</summary>
        void Cards(in Orders o, List<string> orders, int y, int w, int h, int gap)
        {
            var slots = ContractTuning.Of(view.Data).Slots;
            var free = o.Active.Count < slots;
            var poster = orders.Count > 0 && orders[0] == MissionsFeature.Main ? 1 : 0;   // the main order takes two places
            var places = Mathf.Max(slots + 2, orders.Count + poster + (free ? 1 : 0));   // the main order and the contracts, more with side stories and bounties
            var narrow = places > slots + 2;
            var cw = (w - (places - 1) * gap) / places;
            var least = big ? rh : S(44);
            var into = root;
            cardRow = null;
            if (cw < least)
            {
                var whole = Mathf.Max(1, Mathf.FloorToInt((w - least * .5f) / (least + gap)));
                cw = Mathf.FloorToInt((w - whole * gap) / (whole + .5f));
                cardRow = UiScroll.Row(root, 0, y, w, h);
                into = cardRow.Content; y = 0;
            }
            if (poster > 0) Poster(o, into, y, 2 * cw + gap, h);
            for (var i = poster; i < orders.Count; i++) OrderCard(o, into, orders[i], (i + poster) * (cw + gap), y, cw, h, narrow);
            if (free) Kit.Button(into, (orders.Count + poster) * (cw + gap), y, cw, h, narrow ? "+" : "+ Contract", () => Show(TabContracts), u);
            if (!cardRow) return;
            var place = orders.IndexOf(chosen);
            var at = place <= 0 ? 0 : (place + poster) * (cw + gap);
            if (chosen != inView && place >= 0) slid = Mathf.Clamp(slid, at + (place < poster ? 2 * cw + gap : cw) - w, at);   // another order: its card is brought into sight
            inView = chosen;
            cardRow.SetContentWidth((orders.Count + poster + (free ? 1 : 0)) * (cw + gap) - gap, slid);
        }

        void OrderCard(in Orders o, RectTransform into, string key, int x, int y, int w, int h, bool narrow)
        {
            var b = Read(o, key);
            var card = Kit.Card(into, x, y, w, h, 5, key == chosen ? FrameStyle.Tint(Palette.Holo, .9f, .2f) : FrameStyle.Row);
            card.name = "Order " + key;
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(TabActive, key));

            var side = narrow ? w - 2 : Mathf.Min(h - 2, w * 38 / 100);
            Picture(o, key, card.transform, 1, 1, side, narrow ? h - S(big ? 8 : 12) : h - 2);
            if (Worst(Check(o, key)) is var worst && worst != ReadyState.Ok)
            {
                Box(card.transform, S(3), S(3), S(9), S(9), StateColour(worst));
                Kit.Text(card.transform, "!", S(7.5f), S(4), Palette.Space, u, .5f);
            }

            var count = Short(o, b, out var have, out var need, out var picked);
            if (narrow)
            {
                Progress(card.transform, S(4), h - S(big ? 5 : 8), w - 2 * S(4), S(big ? 2 : 3), have, need, picked);
                return;
            }
            int tx = side + S(4), tw = w - tx - S(4), step = S(10);
            var title = b.Hunt ? MissionsFeature.FoeName(b.Tuning, o.Active[b.Index]) : b.Title;   // a card has no room for "Destroy 5" before the enemy's name: the count stands under it
            var name = UiWords.WrapChars(title, Mathf.Max(4, Mathf.FloorToInt(tw / (UiFont.Advance * u))));
            var lines = Mathf.Min(name.Count, 2);
            var both = (lines + 1) * step + S(6) <= h;   // a phone's card is low: a name of two lines takes the count's place, the bar still tells
            var ty = big ? S(4) : S(9);
            for (var i = 0; i < lines; i++) Kit.Text(card.transform, i == 1 && name.Count > 2 ? Cut(name[1] + " " + name[2], tw, u) : Cut(name[i], tw, u), tx, ty + i * step, Palette.White, u);
            if (both) Kit.Text(card.transform, Cut(count, tw, u), tx, ty + lines * step + S(big ? 0 : 1), Palette.ChosenText, u);
            Progress(card.transform, tx, h - S(big ? 5 : 8), tw, S(big ? 2 : 3), have, need, picked);
        }

        /// <summary>What an order is about, as a small picture of its model; the icon of its kind when it has none.</summary>
        void Picture(in Orders o, string key, Transform parent, int x, int y, int w, int h)
        {
            var set = Resources.Load<ModelSet>(HoloTable.Models);
            var thing = TablePlan.Sign(view.Data, Chart(), o, key, MissionsView.Home(view), taken);
            var model = thing != null && set ? set.Find(thing.Model) : null;
            if (!model)
            {
                var kind = MissionsFeature.BountyId(key) != null ? FlagKinds.Hunt : MissionsFeature.Story(view.Data.Get(MainMission.Topic()), o, key) is { } story ? OrderFlags.KindOf(story) : OrderFlags.KindOf(o.Active[int.Parse(key.Substring(1))]);
                Kit.Icon(parent, char.ToUpperInvariant(kind[0]) + kind.Substring(1), x + w / 2f, y + h / 2f, .9f * u);
                return;
            }
            if (thing.Kind == TableKind.Miners) (thing.Colour, thing.Accent) = minerPaint;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            int px = Mathf.RoundToInt(w * scale), py = Mathf.RoundToInt(h * scale);
            var image = Kit.Rect("Picture", parent, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            pictures.Show(image, thing.Model + "/" + thing.Colour + "/" + px + "x" + py, () =>
            {
                var picture = ShipPicture.OfModel(view, model, set.parts, "Order " + thing.Model, px, py);
                if (picture == null) return null;
                HoloTable.Dress(picture.Copy, thing, HoloTuning.Of(view.Data), pictureMade);
                picture.FrameAslant(.92f);
                return picture;
            });
        }
    }
}
