using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Paints.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Paints.View
{
    /// <summary>The paints on the wall of the Garage's dock (docs/design/01-ship.md → Paints), a <see cref="ScreenRack"/>: a splash for every paint, owned, for sale or earned in a side thread and not won yet (locked).
    /// A press on a splash only shows the paint on the ship in the dock (<see cref="PaintsTry"/>) and on the monitor: its name, its two colours, its price or how to earn it, and a key; a press on that key does
    /// what the key says: <see cref="PaintsFeature.Set"/> (the ship flown only) or <see cref="PaintsFeature.Buy"/>.</summary>
    static class PaintsRack
    {
        public static ScreenRack Make(ViewContext view, string free, PaintsTry tried, Func<string> galaxy) => new ScreenRack
        {
            Key = (sim, player, ship) => Key(sim, player, ship, free, tried),
            Items = (ship, into) =>
            {
                var now = At(view, free, tried, galaxy, ship);
                if (now.Shown == null) return;
                foreach (var p in Paint.All(view.Data))
                    into.Add(new RackItem(p.Id, view.Paint.Named?.Invoke(p.Id), PaintsFeature.Owns(view.Data, view.Driver.Sim.World, view.Player, p.Id) ? RackState.Own : p.Price > 0 ? RackState.Sale : RackState.Locked, p.Id == now.Shown.Id));
            },
            Pick = tried.Pick,
            Trying = ship => At(view, free, tried, galaxy, ship) is { Shown: { } } now && !now.Worn,
            Write = (canvas, ship) => Write(canvas, At(view, free, tried, galaxy, ship)),
            Deed = ship => { var now = At(view, free, tried, galaxy, ship); if (now.See != null) ScreenRemote.Open?.Invoke(Achievements, -1f, now.See); else if (now.May) view.Driver.Sim.Send(new Command(now.Has ? PaintsFeature.SetOf(now.Shown.Id) : PaintsFeature.BuyOf(now.Shown.Id), view.Player)); },
        };

        /// <summary>The screen that shows what a paint is earned with, when the game has it.</summary>
        const string Achievements = "Achievements";

        static long Key(Simulation sim, int player, string ship, string free, PaintsTry tried)
        {
            tried.Keep(ship);   // read every frame and before the dock is dressed: another ship or a closed screen forgets the try
            var world = sim.World;
            if (!world.Ships.Has(player)) return 0;
            var wardrobe = world.Find<Wardrobe>() is { } s && s.Has(player) ? s.Get(player) : default;
            var flown = world.Ships.Get(player);
            var docked = world.Bodies.Has(player) && Dock.At(world, world.Bodies.Get(player).Pos, out var dock) ? Speech.Locked(world, player, dock) ? 2 : 1 : 0;
            return HashCode.Combine(wardrobe.Version, wardrobe.Owned == null ? 0 : wardrobe.Owned.Count, Wallet.FreeOf(world, player), docked, flown.Class == ship, sim.Tick < flown.CombatUntil,
                PaintsFeature.WornBy(world, player, ship, free), tried.Of(ship));
        }

        /// <summary>The paint shown and what may be done with it now.</summary>
        struct Now
        {
            public Paint Shown;
            public bool Has, Worn, May, Short;   // Short: too little lode
            public string Why;   // why nothing may be done (null: nothing to say)
            public string See;   // the achievement that gives it and can be looked at (null: none)
        }

        static Now At(ViewContext view, string free, PaintsTry tried, Func<string> galaxy, string ship)
        {
            var sim = view.Driver.Sim;
            var world = sim.World;
            if (!world.Ships.Has(view.Player)) return default;
            var flown = world.Ships.Get(view.Player);
            Dock dock = default;
            var docked = world.Bodies.Has(view.Player) && Dock.At(world, world.Bodies.Get(view.Player).Pos, out dock);
            var worn = PaintsFeature.WornBy(world, view.Player, ship, free);
            var p = Paint.Find(view.Data, tried.Of(ship) ?? worn);
            var now = new Now { Shown = p, Has = PaintsFeature.Owns(view.Data, world, view.Player, p.Id), Worn = p.Id == worn };
            now.Short = !now.Has && p.Price > Wallet.FreeOf(world, view.Player);
            now.Why = now.Worn ? null : !now.Has && p.Achievement != null ? (view.Hud.DeedAsks?.Invoke(p.Achievement) ?? "Earned with an achievement") + "." : !now.Has && p.Price <= 0 ? "Finish the " + Capital(p.From) + " side story." : !now.Has && p.NotHere(docked ? dock.Name : null, galaxy()) is { } where ? where : !docked ? "Only at a station." : now.Has && flown.Class != ship ? "Paints go on the ship you fly."
                : !now.Has && docked && Speech.WhyNot(world, view.Player, dock) is { } speech ? speech
                : now.Has && sim.Tick < flown.CombatUntil ? "Not during combat." : null;
            now.See = !now.Worn && !now.Has && view.Hud.ScreenOf(Achievements) != null ? p.Achievement : null;
            now.May = !now.Worn && now.Why == null && !now.Short;
            return now;
        }

        /// <summary>The monitor: the name, what the paint is to you, its two colours, and at the bottom the price and the key (or why there is none).</summary>
        static Rect Write(RectTransform into, Now now)
        {
            var p = now.Shown;
            if (p == null) return Rect.zero;
            float w = into.sizeDelta.x, h = into.sizeDelta.y, chip = Mathf.Round(h * .34f);
            float wide = Mathf.Clamp(Mathf.Floor((w - 16f - UiFont.Width(p.Name, 1.7f)) / 2f), Mathf.Round(chip * .45f), chip);   // the two colours give way to a long name
            Chip(into, w - 6f - 2f * wide, 6f, wide, chip, Palette.Hex(p.Color));
            Chip(into, w - 6f - wide, 6f, wide, chip, Palette.Hex(p.Accent));
            float room = w - 16f - 2f * wide;
            Kit.Text(into, p.Name, 6f, 6f, Palette.White, Fit(p.Name, room, 1.7f), 0, TextLook.Glow);
            var (status, colour) = now.Worn ? ("Worn", Palette.Holo) : now.Has ? ("Owned", Palette.Good) : p.Price > 0 ? ("For sale", Palette.Label) : ("Locked", Palette.Bad);
            float kh = 15f, kw = 46f, ky = h - kh - 5f, y = h - 5f - UiFont.Cap * .85f;
            var sale = !now.Has && p.Price > 0;
            var cost = UiWords.Spaced(p.Price) + UiWords.LD;
            if (now.See != null)   // what to do for it on the left, the key to the achievement on the right
            {
                Kit.Text(into, status, 6f, 21f, colour, Fit(status, room, 1f));
                const float show = 32f;
                float left = w - show - 15f, size = .85f, from = Mathf.Max(31f, 9f + chip);
                while (size > .5f && from + UiWords.Wrap(now.Why, left, size).Count * 10f * size > h - 3f) size -= .05f;
                foreach (var line in UiWords.Wrap(now.Why, left, size)) { Kit.Text(into, line, 6f, from, Palette.Label, size); from += 10f * size; }
                return KeyAt(into, new Rect(w - show - 5f, ky, show, kh), "Show", true);
            }
            bool low = now.Why != null && sale && y - 10f < 21f + UiFont.Cap + 2f, lowKey = now.Why == null && sale && ky + 3f < 21f + UiFont.Cap + 2f;   // a phone's low card has no line of its own for the status: it goes before the price, or small over it beside the key
            float beside = w - kw - 16f;
            if (low) Kit.Text(into, status, 6f, y, colour, Fit(status, w - 18f - UiFont.Width(cost, .85f), .85f));
            else Kit.Text(into, status, 6f, 21f, colour, Fit(status, lowKey ? beside : room, 1f));
            if (now.Why != null)
            {
                if (sale) Kit.Text(into, cost, w - 6f, y, now.Short ? Palette.Bad : Palette.LodeText, .85f, 1f);
                Kit.Text(into, now.Why, 6f, y - (sale ? 10f : 0f), Palette.Dim, Fit(now.Why, w - 12f, .85f));
                return Rect.zero;
            }
            if (sale) { var size = Fit(cost, beside, 1.3f); Kit.Text(into, cost, 6f, lowKey ? ky + kh - UiFont.Cap * size : ky + 3f, now.Short ? Palette.Bad : Palette.LodeText, size); }
            var label = Label(now);
            return KeyAt(into, new Rect(w - kw - 5f, ky, kw, kh), label, now.May);
        }

        /// <summary>A picture of a key (the screen makes the press area over it); where it is, zero when it cannot be pressed.</summary>
        static Rect KeyAt(RectTransform into, Rect at, string label, bool may)
        {
            var key = Kit.Button(into, at.x, at.y, (int)at.width, (int)at.height, label, () => { }, Fit(label, at.width - 6f, 1f));
            key.Interactable = may;
            key.SetOn(may);
            return may ? at : Rect.zero;
        }

        static string Label(Now now) => now.Worn ? "Worn" : now.Has ? "Paint" : "Buy paint";

        static float Fit(string text, float width, float most) => Mathf.Min(most, width / Mathf.Max(1f, UiFont.Width(text, 1f)));

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        static void Chip(Transform parent, float x, float y, float w, float h, Color32 colour)
        {
            var image = Kit.Rect("Chip", parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }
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
