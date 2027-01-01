using System.Globalization;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>The deal card of a lost ship (docs/design/01-ship.md → Garage): when it is whole again for nothing, and two keys beside each other, whole now or in some minutes, each with its price. The second key is there only while it makes the wait shorter.</summary>
    public sealed partial class GarageScreen
    {
        /// <summary>The key of the slow repair; null when the ship shown has none (the tests press it).</summary>
        public UiButton SlowAction { get; private set; }

        long WaitOf(string id) => GarageFeature.Wait(view.Driver.Sim, Hangar, id);

        /// <summary>The wait in minutes, begun ones whole: what the card shows, so it is drawn again when that changes.</summary>
        int WaitMinutes(string id) => (int)System.Math.Min(99999L, (System.Math.Min(WaitOf(id), 99999L * 60L) + 59L) / 60L);

        /// <summary>"in 54 min".</summary>
        string WaitWords(string id) => "in " + WaitMinutes(id).ToString(CultureInfo.InvariantCulture) + " min";

        void LostDeal(RectTransform card, ShipClass ship, float ty, float tw, float by)
        {
            var sim = view.Driver.Sim;
            var tuning = GarageTuning.Of(view.Data);
            var slow = GarageFeature.CanMend(sim, Hangar, ship.Id, tuning);
            var label = slow ? "Back for free" : "Back";
            var wait = WaitWords(ship.Id);
            var size = Mathf.Min(1.3f * zf, (tw - UiFont.Width(label, .9f * zf) - 8f * zf) / Mathf.Max(1f, UiFont.Width(wait, 1f)));
            Kit.Text(card, label, pad, ty + UiFont.Cap * (size - .9f * zf), Palette.Dim, .9f * zf);
            Kit.Text(card, wait, pad + tw, ty, Palette.Normal, size, 1f);
            var gap = 5f * zf;
            var kw = slow ? Mathf.Floor((tw - gap) / 2f) : tw;
            Action = RepairKey(card, pad, by, kw, "Repair now", GarageFeature.PriceFor(sim.World, view.Player, ship, true, tuning), GarageFeature.BuyOf(ship.Id));
            SlowAction = slow ? RepairKey(card, pad + tw - kw, by, kw, "In " + tuning.SlowMinutes.ToString(CultureInfo.InvariantCulture) + " min", GarageFeature.SlowPriceFor(sim.World, view.Player, ship, tuning), GarageFeature.MendOf(ship.Id)) : null;
        }

        /// <summary>A key of two lines: how, and for how much.</summary>
        UiButton RepairKey(RectTransform card, float x, float y, float kw, string words, int price, string command)
        {
            var can = Lode >= price;
            var key = Kit.Button(card, x, y, Mathf.RoundToInt(kw), KeyH, "", () => Send(command));
            key.Interactable = can;
            key.SetOn(can);
            var money = UiWords.Spaced(price) + UiWords.LD;
            float top = Mathf.Min(zf, (kw - 8f * zf) / Mathf.Max(1f, UiFont.Width(words, 1f))), low = Mathf.Min(.9f * zf, (kw - 8f * zf) / Mathf.Max(1f, UiFont.Width(money, 1f)));
            float between = 3.5f * zf, first = (KeyH - UiFont.Cap * (top + low) - between) / 2f;
            Kit.Text(key.transform, words, kw / 2f, first, can ? Palette.White : Palette.Dim, top, .5f);
            Kit.Text(key.transform, money, kw / 2f, first + UiFont.Cap * top + between, can ? Palette.LodeText : Palette.Bad, low, .5f);
            return key;
        }
    }
}
