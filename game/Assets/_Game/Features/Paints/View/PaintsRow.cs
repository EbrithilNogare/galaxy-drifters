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
    /// the ship shown, owned, for sale or earned in a side thread and not won yet (locked). A tap on a card only shows the paint on the ship in the dock (<see cref="PaintsTry"/>); the key
    /// after the cards does the deed: it turns into <see cref="PaintsFeature.Set"/> (the ship flown only) or <see cref="PaintsFeature.Buy"/> commands. The Garage screen draws the row again when <see cref="Key"/> changes.</summary>
    static class PaintsRow
    {
        /// <summary>The height of the part in units of the screen: a caption line and the cards (a card is at least as high as a phone's finger needs, <see cref="HudSlots.TapMin"/>, at the phone's zoom factor).</summary>
        const float Caption = 12f, CardHeight = 50f, DeedWidth = 62f;

        public static ScreenPart Part(ViewContext view, string free, PaintsTry tried) =>
            new ScreenPart(zf => zf * (Caption + 3f + CardHeight), (sim, player, ship) => Key(sim, player, ship, free, tried), (into, x, y, w, zf, big, ship) => Draw(view, free, tried, into, x, y, w, zf, ship));

        static long Key(Simulation sim, int player, string ship, string free, PaintsTry tried)
        {
            tried.Keep(ship);   // read every frame and before the dock is dressed: another ship or a closed screen forgets the try
            var world = sim.World;
            if (!world.Ships.Has(player)) return 0;
            var wardrobe = world.Find<Wardrobe>() is { } s && s.Has(player) ? s.Get(player) : default;
            var flown = world.Ships.Get(player);
            var docked = world.Bodies.Has(player) && Dock.At(world, world.Bodies.Get(player).Pos, out _);
            return HashCode.Combine(wardrobe.Version, wardrobe.Owned == null ? 0 : wardrobe.Owned.Count, Wallet.FreeOf(world, player), docked, flown.Class == ship, sim.Tick < flown.CombatUntil,
                PaintsFeature.WornBy(world, player, ship, free), tried.Of(ship));
        }

        static void Draw(ViewContext view, string free, PaintsTry tried, RectTransform into, float x, float y, float w, float zf, string ship)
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
            var shown = Paint.Find(view.Data, tried.Of(ship) ?? worn);
            var has = PaintsFeature.Owns(view.Data, world, view.Player, shown.Id);

            Kit.Text(into, "Paints", x, y, Palette.Label, .8f * zf);
            var hint = !has && shown.Price <= 0 ? "Earned in the " + Capital(shown.From) + " thread." : !docked ? "Only at a station." : has && !mine ? "Paints go on the ship you fly."
                : has && fight ? "Not during combat." : null;
            if (hint != null) Kit.Text(into, hint, x + w, y, Palette.Dim, .8f * zf, 1f);
            var top = y + (Caption + 3f) * zf;
            float gap = 4f * zf, dw = Mathf.Round(DeedWidth * zf), cw = (w - dw - paints.Count * gap) / paints.Count, ch = CardHeight * zf;
            for (var i = 0; i < paints.Count; i++)
            {
                var p = paints[i];
                var owns = PaintsFeature.Owns(view.Data, world, view.Player, p.Id);
                var asWorn = p.Id == worn;
                var card = Kit.Button(into, x + i * (cw + gap), top, Mathf.FloorToInt(cw), Mathf.RoundToInt(ch), "", () => tried.Pick(ship, p.Id, into.parent), zf);
                card.SetOn(p.Id == shown.Id);
                Chips(card.transform, p, 6f * zf, 5f * zf, cw - 12f * zf, 20f * zf, owns || p.Price > 0 ? 1f : .5f);
                var size = Mathf.Min(1f * zf, (cw - 8f * zf) / Mathf.Max(1f, UiFont.Width(p.Name, 1)));
                Kit.Text(card.transform, p.Name, cw / 2f, 27f * zf, owns || p.Price > 0 ? Palette.Text : Palette.Dim, size, .5f);
                var status = Status(p, owns, asWorn, lode, out var colour);
                size = Mathf.Min(.8f * zf, (cw - 8f * zf) / Mathf.Max(1f, UiFont.Width(status, 1)));
                Kit.Text(card.transform, status, cw / 2f, 38.5f * zf, colour, size, .5f);
            }
            Deed(view, into, x + w - dw, top, (int)dw, Mathf.RoundToInt(ch), zf, shown, has, shown.Id == worn, mine && !fight && docked, docked, lode);
        }

        /// <summary>The one key that changes anything, for the paint shown: Paint (owned, on the ship flown), Buy paint with its price, or why neither (worn, locked).</summary>
        static void Deed(ViewContext view, RectTransform into, float x, float y, int w, int h, float zf, Paint p, bool has, bool worn, bool mayPaint, bool docked, int lode)
        {
            var sale = !has && p.Price > 0;
            var label = worn ? "Worn" : has ? "Paint" : sale ? "Buy paint" : "Locked";
            var message = has ? PaintsFeature.SetOf(p.Id) : PaintsFeature.BuyOf(p.Id);
            var key = Kit.Button(into, x, y, w, h, label, () => Send(view, message), Mathf.Min(zf, (w - 8f * zf) / Mathf.Max(1f, UiFont.Width(label, 1f))));
            key.Interactable = !worn && (has ? mayPaint : sale && docked && lode >= p.Price);
            key.SetOn(key.Interactable);
            if (!sale) return;
            var price = UiWords.Spaced(p.Price) + " LD";
            Kit.Text(key.transform, price, w / 2f, h - 14f * zf, lode >= p.Price ? Palette.LodeText : Palette.Bad, Mathf.Min(.8f * zf, (w - 8f * zf) / Mathf.Max(1f, UiFont.Width(price, 1f))), .5f);
        }

        /// <summary>What the paint is to the player: worn, owned, its price (red when the lode is short), or locked (the caption line says which thread earns it).</summary>
        static string Status(Paint p, bool owns, bool worn, int lode, out Color32 colour)
        {
            if (worn) { colour = Palette.Holo; return "Worn"; }
            if (owns) { colour = Palette.Good; return "Owned"; }
            if (p.Price > 0) { colour = lode >= p.Price ? Palette.LodeText : Palette.Bad; return UiWords.Spaced(p.Price) + " LD"; }
            colour = Palette.Dim;
            return "Locked";
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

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

    /// <summary>The paint tried on in the Garage: a look only, never sent to the Sim. It holds for one ship class on one open screen.</summary>
    sealed class PaintsTry
    {
        string ship, paint;
        Transform screen;

        public void Pick(string onShip, string id, Transform on) { ship = onShip; paint = id; screen = on; }

        public void Keep(string shown) { if (!screen || shown != ship) paint = null; }

        public string Of(string shown) => screen && shown == ship ? paint : null;
    }
}
