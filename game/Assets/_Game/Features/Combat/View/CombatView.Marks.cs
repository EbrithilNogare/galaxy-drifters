using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Every ship can be clicked (decisions 2026-12-13): a ship that can be fought is focused (the Sim is told), any other ship (Earth traffic) is only marked here; your own ship is never picked (a tap on it is a move).
    /// The ring of dots round it is coloured by who it is.</summary>
    public sealed partial class CombatView
    {
        /// <summary>The marker's colour says who the ship is (decisions 2026-12-13, 2026-12-14): green your own company and the friendly pilots (Core's <see cref="Npc.Friendly"/>: never fought), red when you fire at it or it fights you,
        /// orange when it is hostile (angry, or in a zone where it attacks who it sees: Core's <see cref="Place"/>), grey when it is neutral (a calm Mining crew).</summary>
        public Color Mark(Simulation sim, int id, Store<Fighter> fighters)
        {
            if (id == view.Player || sim.World.Ships.Has(id)) return ally;
            if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Friendly) return ally;
            if (fighters == null || !fighters.Has(id)) return neutral;
            ref var f = ref fighters.Get(id);
            var mine = fighters.Has(view.Player) ? fighters.Get(view.Player) : default;
            if ((mine.Target == id && mine.Firing) || (f.Angry && f.Target == view.Player)) return attack;
            return f.Angry || sim.World.Find<Place>() is { } places && places.Has(view.Player) && places.Get(view.Player).Hostile ? hostile : neutral;
        }

        /// <summary>The ship a click marks (any other ship with a drawn body; a fighter is focused instead), or 0. Never your own: a tap on or under it flies there.</summary>
        public int Pick(Vec2 plane)
        {
            var world = view.Driver.Sim.World;
            int best = 0;
            var bestDistance = float.MaxValue;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                var model = view.Bodies.Of(id);
                if (!model) continue;
                var d = (world.Bodies.Get(id).Pos - plane).Length - Size(id, model);
                if (d <= ClickSlack && d < bestDistance) { best = id; bestDistance = d; }
            }
            return best;
        }

        float Size(int id, Transform model)
        {
            if (ships.TryGetValue(id, out var ship) && ship.Model == model) return ship.Radius;
            return Known(id, model).radius;
        }

        /// <summary>How far the ship reaches at any heading (its brackets stand round it).</summary>
        float Reach(int id, Transform model) => ships.TryGetValue(id, out var ship) && ship.Model == model ? ship.Reach : Known(id, model).reach;

        (Transform model, float radius, float reach) Known(int id, Transform model)
        {
            if (!sizes.TryGetValue(id, out var known) || known.model != model) sizes[id] = known = (model, RadiusOf(model), ShipLabels.RadiusOf(model));
            return known;
        }
    }
}
