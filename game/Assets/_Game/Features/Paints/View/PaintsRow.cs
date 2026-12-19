using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Paints.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Paints.View
{
    /// <summary>The paints row of the Garage screen (docs/design/01-ship.md → Paints), a <see cref="ScreenPart"/> across the bottom of the ship's bay: a card for every paint with its two colours, its name and what it is to the player: worn by
    /// the ship shown, owned (a tap puts it on the ship flown), for sale (a tap buys it over a station when the lode is there) or earned in a side thread and not won yet (locked, with the thread). It turns presses into
    /// <see cref="PaintsFeature.Buy"/> and <see cref="PaintsFeature.Set"/> commands and draws what the Sim says; the Garage screen draws it again when <see cref="Key"/> changes. A paint goes on the ship flown, so for another ship
    /// the owned cards wait and say so.</summary>
    static class PaintsRow
    {
        /// <summary>The height of the part in units of the screen: a caption line and the cards (a card is at least as high as a phone's finger needs, <see cref="HudSlots.TapMin"/>, at the phone's zoom factor).</summary>
        const float Caption = 12f, CardHeight = 50f;

        public static ScreenPart Part(ViewContext view, string free) =>
            new ScreenPart(zf => zf * (Caption + 3f + CardHeight), (sim, player, ship) => Key(sim, player, ship, free), (into, x, y, w, zf, big, ship) => Draw(view, free, into, x, y, w, zf, ship));

        static long Key(Simulation sim, int player, string ship, string free)
        {
            var world = sim.World;
            if (!world.Ships.Has(player)) return 0;
            var wardrobe = world.Find<Wardrobe>() is { } s && s.Has(player) ? s.Get(player) : default;
            var flown = world.Ships.Get(player);
            var docked = world.Bodies.Has(player) && Dock.At(world, world.Bodies.Get(player).Pos, out _);
            return HashCode.Combine(wardrobe.Version, wardrobe.Owned == null ? 0 : wardrobe.Owned.Count, Wallet.FreeOf(world, player), docked, flown.Class == ship, sim.Tick < flown.CombatUntil,
                PaintsFeature.WornBy(world, player, ship, free));
        }

        static void Draw(ViewContext view, string free, RectTransform into, float x, float y, float w, float zf, string ship)
        {
            var sim = view.Driver.Sim;
            var world = sim.World;
            if (!world.Ships.Has(view.Player)) return;
            var flown = world.Ships.Get(view.Player);
            var mine = flown.Class == ship;
            var fight = sim.Tick < flown.CombatUntil;
            var docked = world.Bodies.Has(view.Player) && Dock.At(world, world.Bodies.Get(view.Player).Pos, out _);
            var lode = Wallet.FreeOf(world, view.Player);
            var worn = PaintsFeature.WornBy(world, view.Player, ship, free);
            var paints = Paint.All(view.Data);

            Kit.Text(into, "Paints", x, y, Palette.Label, .8f * zf);
            var hint = !mine ? "Paints go on the ship you fly." : fight ? "Not during combat." : !docked ? "Only at a station." : null;
            if (hint != null) Kit.Text(into, hint, x + w, y, Palette.Dim, .8f * zf, 1f);
            var top = y + (Caption + 3f) * zf;
            float gap = 4f * zf, cw = (w - (paints.Count - 1) * gap) / paints.Count, ch = CardHeight * zf;
            for (var i = 0; i < paints.Count; i++)
            {
                var p = paints[i];
                var owns = PaintsFeature.Owns(view.Data, world, view.Player, p.Id);
                var asWorn = p.Id == worn;
                var can = owns ? !asWorn && mine && !fight && docked : p.Price > 0 && docked && lode >= p.Price;
                var message = owns ? PaintsFeature.SetOf(p.Id) : PaintsFeature.BuyOf(p.Id);
                var card = Kit.Button(into, x + i * (cw + gap), top, Mathf.FloorToInt(cw), Mathf.RoundToInt(ch), "", () => Send(view, message), zf);
                card.Interactable = can || asWorn;
                card.SetOn(asWorn);
                Chips(card.transform, p, 6f * zf, 5f * zf, cw - 12f * zf, 20f * zf, owns || p.Price > 0 ? 1f : .5f);
                var size = Mathf.Min(1f * zf, (cw - 8f * zf) / Mathf.Max(1f, UiFont.Width(p.Name, 1)));
                Kit.Text(card.transform, p.Name, cw / 2f, 27f * zf, owns || p.Price > 0 ? Palette.Text : Palette.Dim, size, .5f);
                var status = Status(p, owns, asWorn, lode, out var colour);
                size = Mathf.Min(.8f * zf, (cw - 8f * zf) / Mathf.Max(1f, UiFont.Width(status, 1)));
                Kit.Text(card.transform, status, cw / 2f, 38.5f * zf, colour, size, .5f);
            }
        }

        /// <summary>What the paint is to the player: worn, owned, its price (red when the lode is short), or where it comes from.</summary>
        static string Status(Paint p, bool owns, bool worn, int lode, out Color32 colour)
        {
            if (worn) { colour = Palette.Holo; return "Worn"; }
            if (owns) { colour = Palette.Good; return "Owned"; }
            if (p.Price > 0) { colour = lode >= p.Price ? Palette.LodeText : Palette.Bad; return UiWords.Spaced(p.Price) + " LD"; }
            colour = Palette.Dim;
            return char.ToUpperInvariant(p.From[0]) + p.From.Substring(1) + " thread";
        }

        /// <summary>The two colours of the paint side by side: the colour (the big panels) twice as wide as the accent, in a thin dark frame so a dark paint still shows on the dark card.</summary>
        static void Chips(Transform parent, Paint p, float x, float y, float w, float h, float alpha)
        {
            Chip(parent, x - 1, y - 1, w + 2, h + 2, Palette.A(Palette.Ink, .35f * alpha));
            float main = Mathf.Round(w * .64f);
            Chip(parent, x, y, main, h, Palette.A(Palette.Hex(p.Color), alpha));
            Chip(parent, x + main, y, w - main, h, Palette.A(Palette.Hex(p.Accent), alpha));
        }

        static void Chip(Transform parent, float x, float y, float w, float h, Color32 colour)
        {
            var image = Kit.Rect("Chip", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }

        static void Send(ViewContext view, string type) => view.Driver.Sim.Send(new Command(type, view.Player));
    }
}
