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

        /// <summary>The ship under a press at <paramref name="plane"/> (a point at the height the pilots fly at), or 0: the nearest to the camera whose <see cref="TapShape"/> the line of sight meets; when there is none, a
        /// <paramref name="finger"/> takes the ship nearest to it whose widened shape it meets. Never your own (a tap on or under it flies there), nor a cloaked one.</summary>
        public int Pick(Vec2 plane, bool finger = false)
        {
            var world = view.Driver.Sim.World;
            var camera = view.Camera.Camera;
            var at = new Vector3(plane.X, HeightTuning.Of(view.Data).Npc, plane.Y);
            var ray = new Ray(camera.transform.position, at - camera.transform.position);
            int best = 0, close = 0;
            float bestFar = float.MaxValue, closest = float.MaxValue;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id) || !world.Bodies.Has(id) || Cloaked.Is(world, id)) continue;
                var model = view.Bodies.Of(id);
                if (!model || TapOf(id, model) is not { } tap) continue;
                if (tap.Meets(model, ray, 0f, out var far)) { if (far < bestFar) { best = id; bestFar = far; } continue; }
                if (!finger || !tap.Meets(model, ray, ClickPick.Finger(camera, model.position, tap.Narrow * model.lossyScale.x), out _)) continue;
                var off = (model.position - at).sqrMagnitude;
                if (off < closest) { close = id; closest = off; }
            }
            return best != 0 ? best : close;
        }

        /// <summary>The ship a press focuses: <see cref="Pick"/>'s when it can be fought, else 0.</summary>
        public int Hit(Vec2 plane, bool finger = false) => Pick(plane, finger) is var id && Fights(id) ? id : 0;

        bool Fights(int id) => id != 0 && view.Driver.Sim.World.Find<Fighter>() is { } fighters && fighters.Has(id);

        TapShape TapOf(int id, Transform model) => ships.TryGetValue(id, out var ship) && ship.Model == model ? ship.Tap : Known(id, model).tap;

        /// <summary>How far the ship reaches at any heading (its brackets stand round it).</summary>
        float Reach(int id, Transform model) => ships.TryGetValue(id, out var ship) && ship.Model == model ? ship.Reach : Known(id, model).reach;

        (Transform model, float reach, TapShape tap) Known(int id, Transform model)
        {
            if (!sizes.TryGetValue(id, out var known) || known.model != model) sizes[id] = known = (model, ShipLabels.RadiusOf(model), TapShape.Of(model.gameObject));
            return known;
        }
    }
}
