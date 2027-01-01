using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Keys.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Keys.View
{
    /// <summary>The page Shots of the Trade screen: one plate for each key this station sells, with the hexagon it will be on the bar, its name and sentence, a magazine of cartridges that shows how full it is, the price of a charge, and the
    /// key that fills it up. What a press brings and why it does nothing is the Sim's <see cref="KeysFeature.OfferOf"/>.</summary>
    public static class ShotsPage
    {
        public const string Name = "Shots";
        const int Cartridges = 20;
        const float Title = 1.5f, PriceWide = 92f;

        public static ShopPage Of(ViewContext view, FightKey[] keys) => new ShopPage
        {
            Name = Name,
            Here = (sim, player) => Sold(sim, player, keys).Count > 0,
            Stamp = (sim, player) => KeysFeature.Answer(sim.World, player).Version,
            Fill = (content, big) => Fill(view, keys, content, big),
        };

        static List<FightKey> Sold(Simulation sim, int player, FightKey[] keys)
        {
            var sold = new List<FightKey>();
            if (sim.World.Bodies.Has(player) && Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out var dock)) KeysFeature.SoldAt(keys, dock.Name, sold);
            return sold;
        }

        static void Fill(ViewContext view, FightKey[] keys, RectTransform page, bool big)
        {
            var sim = view.Driver.Sim;
            var sold = Sold(sim, view.Player, keys);
            float f = big ? 1.6f : 1f, w = page.sizeDelta.x, h = page.sizeDelta.y, gap = big ? 6f : 7f;
            var wide = Mathf.Min(w - 2f * gap, 704f * f);
            var high = Mathf.Floor(Mathf.Min(76f * f, (h - gap * (sold.Count + 1)) / Mathf.Max(1, sold.Count)));
            var y = Mathf.Floor((h - sold.Count * (high + gap) + gap) / 2f);
            var low = sold.Exists(k => Lay(k, wide, high, f).Tall > high - 8f * f);   // four keys on a phone: the magazines stand beside the names
            foreach (var key in sold)
            {
                Plate(view, sim, key, page, Mathf.Floor((w - wide) / 2f), y, wide, high, f, big, low);
                y += high + gap;
            }
        }

        /// <summary>Where the parts of a plate <paramref name="w"/> x <paramref name="h"/> stand, and its sentence: in one line when that is still easy to read. Text is the height of the name and the sentence, Tall with the magazine under them.</summary>
        static (int Hex, float Left, float Room, float KeyX, float KeyWide, float Size, List<string> Words, float Text, float Tall) Lay(FightKey key, float w, float h, float f)
        {
            var hex = Mathf.FloorToInt(h - 10f * f);
            float keyWide = Mathf.Floor(Mathf.Min(132f * f, w * .22f)), keyX = w - keyWide - 10f * f, left = 21f * f + Frames.HexWidth(hex), room = keyX - PriceWide * f - left - 8f * f;
            var size = Mathf.Clamp((room - 1f) / UiFont.Width(key.Text, 1f), .84f * f, f);
            var words = UiWords.Wrap(key.Text, room, size);
            var text = UiFont.Cap * Title * f + 7f * f + words.Count * 11f * size - 4f * size;
            return (hex, left, room, keyX, keyWide, size, words, text, text + 15f * f);
        }

        static void Plate(ViewContext view, Simulation sim, FightKey key, RectTransform page, float x, float y, float w, float h, float f, bool big, bool low)
        {
            var (hex, left, room, keyX, keyWide, size, words, text, tall) = Lay(key, w, h, f);
            var card = Kit.Card(page, x, y, w, h, 5, FrameStyle.Screen);
            card.name = "Shots " + key.Id;
            var plate = card.rectTransform;
            Kit.CardBrackets(plate, w, h, big ? 18 : 10, Palette.A(Palette.Holo, .6f), big ? 2 : 1);
            var have = KeysFeature.Count(sim.World, view.Player, key);

            // the key itself, as the bar shows it
            var face = Kit.HexButton(plate, 9f * f, (h - hex) / 2f, hex, "", null, 1f, BarKey.IconOf(key), hex * .46f / Icons.Size);
            face.name = "Face";
            face.Button.enabled = false;
            face.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            // what a press brings, at the right
            var keyHigh = Mathf.Floor(big ? Mathf.Clamp(h - 16f * f, view.Hud.TapMin, 1.3f * view.Hud.TapMin) : 42f);
            FillKey(view, KeysFeature.OfferOf(sim.World, view.Player, key), key, have, plate, keyX, Mathf.Floor((h - keyHigh) / 2f), Mathf.RoundToInt(keyWide), Mathf.RoundToInt(keyHigh), f);

            // the price of one charge
            float priceWide = PriceWide * f, middle = keyX - priceWide / 2f;
            var lode = key.Price > 0;
            Kit.Rect("Rule", plate, keyX - priceWide, h * .2f, big ? 2f : 1f, h * .6f).gameObject.AddComponent<UnityEngine.UI.Image>().color = Palette.A(Palette.Holo, .2f);
            Kit.Text(plate, lode ? UiWords.Spaced(key.Price) + UiWords.LD : UiWords.Spaced(key.Antimatter) + UiWords.AM, middle, h / 2f - 11f * f, lode ? Palette.LodeText : Palette.AntimatterText, 1.5f * f, .5f);
            Kit.Text(plate, key.Pack == 1 ? "a charge" : "for " + key.Pack + " charges", middle, h / 2f + 5f * f, Palette.Label, .85f * f, .5f);

            // its name, its sentence, how full it is
            var title = Title * f;
            var at = (h - (low ? text : tall)) / 2f;
            Kit.Text(plate, key.Name, left, at, Palette.White, title);
            if (low) { var used = UiFont.Width(key.Name, title) + 14f * f; Magazine(plate, left + used, at + UiFont.Cap * title / 2f - 4f * f, room - used, have, key.Most, f); }
            at += UiFont.Cap * title + 7f * f;
            foreach (var l in words) { Kit.Text(plate, l, left, at, Palette.Normal, size); at += 11f * size; }
            if (!low) Magazine(plate, left, at - 4f * size + 7f * f, room, have, key.Most, f);
        }

        /// <summary>Cartridges side by side, twenty or as many as there is room for, lit as far as there are charges, and the number.</summary>
        static void Magazine(RectTransform plate, float x, float y, float room, int have, int most, float f)
        {
            float step = Mathf.Round(13f * f), numbers = 52f * f;
            var cartridges = Mathf.Clamp(Mathf.FloorToInt((room - numbers) / step), 1, Cartridges);
            int high = Mathf.RoundToInt(8f * f), slant = Mathf.RoundToInt(3f * f), lit = Mathf.CeilToInt(have * cartridges / (float)most);
            var wide = Mathf.Max(2 * slant + 4, step + slant - 2f);
            for (var i = 0; i < cartridges; i++)
            {
                var img = Kit.Rect(i < lit ? "Full" : "Spent", plate, x + i * step, y, wide, high).gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = Frames.Slant(high, slant, i < lit ? new FrameStyle(Palette.Ink, Palette.Holo) : new FrameStyle(Palette.A(Palette.Holo, .28f), Palette.Hex("#020a0eff")));
                img.type = UnityEngine.UI.Image.Type.Sliced; img.raycastTarget = false;
            }
            Kit.Text(plate, have + " / " + most, x + cartridges * step + slant + 6f * f, y + (high - UiFont.Cap * f) / 2f, have > 0 ? Palette.White : Palette.Dim, f);
        }

        /// <summary>The key that fills it up, as far as the money goes: what it brings and costs, or why it does nothing.</summary>
        static void FillKey(ViewContext view, in Offer offer, FightKey key, int have, RectTransform plate, float x, float y, int w, int h, float f)
        {
            var can = offer.No == null;
            var b = Kit.Button(plate, x, y, w, h, "", () => view.Driver.Sim?.Send(new Command(KeysFeature.BuyOf(key.Id), view.Player)), f);
            b.name = "Fill " + key.Id;
            b.Interactable = can;
            b.SetOn(can);
            if (!can)
            {
                var lines = UiWords.Wrap(have + key.Pack > key.Most ? "Full" : offer.No, w - 10f * f, f);
                for (var i = 0; i < lines.Count; i++) Kit.Text(b.transform, lines[i], w / 2f, h / 2f + (i - lines.Count / 2f) * 11f * f + 2f * f, Palette.Normal, f, .5f);
                return;
            }
            var full = have + offer.Charges + key.Pack > key.Most;
            var what = full ? "Fill up" : "Buy " + offer.Charges;
            Kit.Text(b.transform, what, w / 2f, h / 2f - 11f * f, Palette.White, 1.3f * f, .5f);
            var cost = offer.Lode > 0 ? UiWords.Spaced(offer.Lode) + UiWords.LD : UiWords.Spaced(offer.Antimatter) + UiWords.AM;
            Kit.Text(b.transform, cost, w / 2f, h / 2f + 4f * f, offer.Lode > 0 ? Palette.LodeText : Palette.AntimatterText, Mathf.Min(1.1f * f, (w - 8f) / UiFont.Width(cost, 1f)), .5f);
        }
    }
}
