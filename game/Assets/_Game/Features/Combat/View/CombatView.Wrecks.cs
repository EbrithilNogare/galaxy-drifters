using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The wrecks: each is made of its ship's own model the moment the ship is destroyed (CombatView.Blasts.cs), so its pieces drift apart inside the explosion.</summary>
    public sealed partial class CombatView
    {
        readonly Dictionary<int, WreckView> wrecks = new Dictionary<int, WreckView>();

        /// <summary>The view of a wreck, or null (the tests read it).</summary>
        public WreckView WreckOf(int id) => wrecks.TryGetValue(id, out var w) && w.Alive ? w : null;

        /// <summary>The ship drawn as <paramref name="ship"/> became the wreck <paramref name="id"/> in this tick.</summary>
        void Wrecked(Simulation sim, int id, Transform ship)
        {
            var store = sim.World.Find<Wreck>();
            if (id == 0 || store == null || !store.Has(id) || WreckOf(id) != null) return;
            Show(id, WreckView.Of(id, ship, sim.Tick, Bands(store.Get(id)), set.Find("salvage_crate")));
        }

        void Show(int id, WreckView wreck)
        {
            if (wrecks.TryGetValue(id, out var old)) old.Destroy();
            wrecks[id] = wreck;
            view.Bodies.Add(id, wreck.Root.gameObject, HeightTuning.Of(view.Data).Wreck);
        }

        /// <summary>One canister for each piece of loot, in the colour of its resource.</summary>
        List<Color> Bands(in Wreck data)
        {
            var bands = new List<Color>();
            for (int i = 0; data.Loot != null && i < data.Loot.Length; i++)
            {
                var band = Color.white;
                if (Resource.Find(view.Data, data.Loot[i]) is { } resource) ColorUtility.TryParseHtmlString(resource.Color, out band);
                for (int n = 0; n < data.Pieces[i]; n++) bands.Add(band);
            }
            return bands;
        }

        /// <summary>What a ship that cannot be killed (<see cref="Foe.Mends"/>) loses when it falls apart.</summary>
        static readonly Color Growth = new Color(.52f, .2f, .5f);

        /// <summary>The ships drawn in pieces (the tests).</summary>
        public Apart Pieces => apart;

        /// <summary>One that lies in pieces is drawn so, without a name, guns or a beam; false: it is whole.</summary>
        bool InPieces(Simulation sim, int id, Transform model, Ship ship, float now)
        {
            if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Apart <= 0) return false;
            var n = sim.World.Npcs.Get(id);
            var all = foes.TryGetValue(n.FoeId, out var foe) ? foe.Mends : 1f;
            var left = Mathf.Max(0f, (n.Apart - view.Driver.Alpha) / Simulation.TickRate);
            ship.Since = -1f;
            if (apart.Draw(id, model, all - left, left, now / Simulation.TickRate) && all - left < .5f) effects.Tear(model.position, ship.Radius, 5, now, Growth);
            return true;
        }

        void DrawWreck(Simulation sim, int id, ref Wreck data, float now)
        {
            if (data.Shed && WreckOf(id) == null) Show(id, WreckView.Shed(id, data.Size, sim.Tick, Bands(data), set.Find("salvage_crate")));
            if (WreckOf(id) is not { } wreck)
            {
                var model = set.Find("wreck_fresh");
                if (!model) { Debug.LogError($"Combat: no model wreck_fresh in {Models}"); return; }
                Show(id, wreck = WreckView.Create(id, model, data.Size, sim.Tick, Bands(data), set.Find("salvage_crate")));
            }
            var taken = sim.World.Pickups.Has(id) ? sim.World.Pickups.Get(id).Taken : 0;
            var ship = view.Bodies.Of(view.Player);
            wreck.Update(now, taken == 0 ? -1f : (now - taken) / sim.World.Pickups.Get(id).Ticks(pickup), ship ? ship.position : wreck.Root.position);
        }

        /// <summary>Burns on the hulls of wrecks whose bodies are gone (looted) and lets go of those with nothing left; <paramref name="all"/>: of every one.</summary>
        void TidyWrecks(float now = 0f, bool all = false)
        {
            var gone = -1;
            foreach (var pair in wrecks)
                if (all) pair.Value.Destroy(); else if (!pair.Value.Alive && !pair.Value.Burn(now)) gone = pair.Key;   // one a frame is enough
            if (all) wrecks.Clear();
            else if (gone >= 0) { wrecks[gone].Destroy(); wrecks.Remove(gone); }
        }
    }
}
