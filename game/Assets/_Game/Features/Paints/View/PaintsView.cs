using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Paints.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Paints.View
{
    /// <summary>The paints' View: tells the ships which paint a class wears (<see cref="ShipPaint.Reader"/>: a player's paint takes the roof too) and fills the rack in the Garage's dock (<see cref="PaintsRack"/>).</summary>
    public static class PaintsView
    {
        /// <summary>The id of the HUD's menu screen whose rack this feature fills (HudSlots.Screen lists them): the Garage's View does not know this feature, nor this feature the Garage's code.</summary>
        public const string GarageScreen = "Garage";

        /// <param name="galaxy">The id of the galaxy of the system the game is in, or "" (asked while the Garage is open: the composition root reads it off the map).</param>
        public static void Start(ViewContext view, Func<string> galaxy)
        {
            var free = Paint.FreeId(view.Data);
            var colours = new Dictionary<string, PaintColours>();
            foreach (var p in Paint.All(view.Data))
                colours[p.Id] = new PaintColours(Palette.Hex(p.Color), Palette.Hex(p.Accent), roof: true);
            view.Hud.DeedGives = id => { foreach (var p in Paint.All(view.Data)) if (p.Achievement == id) return p.Name + " paint"; return null; };
            view.Hud.DeedPaint = id => { foreach (var p in Paint.All(view.Data)) if (p.Achievement == id) return view.Paint.Named?.Invoke(p.Id); return null; };
            var tried = new PaintsTry();
            view.Paint.Reader = (sim, entity, shipClass) =>
            {
                // a negative entity (~player) is the ship in the Garage's dock: the paint tried on it, else the one it wears
                var id = entity < 0 ? tried.Of(shipClass) ?? PaintsFeature.WornBy(sim.World, ~entity, shipClass, free) : PaintsFeature.WornBy(sim.World, entity, shipClass, free);
                return colours.TryGetValue(id, out var c) ? c : (PaintColours?)null;
            };
            view.Paint.Named = id => colours.TryGetValue(id, out var c) ? c : (PaintColours?)null;
            view.Hud.Rack(GarageScreen, PaintsRack.Make(view, free, tried, galaxy));
        }
    }
}
