using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>What a fight key does, to see (docs/design/04-combat-death.md → Keys in a fight; the Sim's <see cref="GunLoad"/>): a stronger shot's beam is wider and of its own colour (data/beam.json boost…), leech shots draw light out of the
    /// enemy's shield into the ship's, a shield cell lets two bands of cells run round the shield while it fills.</summary>
    public sealed partial class CombatView
    {
        const float TurnsPerSecond = .7f;

        Store<GunLoad> loads;
        float[] boostTimes, boostWidths;
        Color[] boostColors;

        /// <summary>How many times as wide the beam of that ship is now; a stronger one also has its step's <paramref name="color"/>.</summary>
        float Boost(int shooter, ref Color color)
        {
            if (loads == null || !loads.Has(shooter)) return 1f;
            if (boostTimes == null)
            {
                var look = BeamLook.Of(view.Data);
                boostTimes = look.BoostTimes; boostWidths = look.BoostWidths;
                boostColors = System.Array.ConvertAll(look.BoostColors, c => { ColorUtility.TryParseHtmlString(c, out var made); return made; });
            }
            var now = loads.Get(shooter).Now;
            for (var i = boostTimes.Length - 1; i >= 0; i--)
                if (now >= boostTimes[i] - .001f) { color = boostColors[i]; return boostWidths[i]; }
            return 1f;
        }

        void Load(int id, Transform model, Ship ship, Transform target, in Fighter f, Store<Fighter> fighters, float now)
        {
            if (loads == null || !loads.Has(id)) return;
            var load = loads.Get(id);
            var clock = now / Simulation.TickRate;
            if (load.Fill > 0)
            {
                var turn = clock * TurnsPerSecond * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(turn), .25f, Mathf.Sin(turn)).normalized;
                effects.Bubble(model.position, way, ship.Radius, .1f, .8f);
                effects.Bubble(model.position, new Vector3(-way.x, way.y, -way.z), ship.Radius, .1f, .8f);
            }
            if (load.Leech <= 0 || !f.Beaming || !target || !fighters.Has(f.Target) || !fighters.Get(f.Target).HitShield) return;
            var toward = Vector3.ProjectOnPlane(target.position - model.position, Vector3.up);
            var far = toward.magnitude;
            if (far < .5f) return;
            toward /= far;
            effects.Bubble(model.position, toward, ship.Radius, .3f, .45f);
        }

        BeamLook beamLook;

        /// <summary>What the beam of gun <paramref name="i"/> is drawn as: by the level of the gun (an enemy's is a plain line), while leech shots are on the rings that run back to the ship.</summary>
        BeamShape ShapeOf(int shooter, Ship ship, int i)
        {
            beamLook ??= BeamLook.Of(view.Data);
            if (loads != null && loads.Has(shooter) && loads.Get(shooter).Leech > 0) return beamLook.LeechShape;
            var levels = view.Gear.LevelsOf(view.Driver.Sim, shooter);
            return levels != null && i < ship.Slots.Length && ship.Slots[i] < levels.Count ? beamLook.ShapeOf(levels[ship.Slots[i]]) : BeamShape.Line;
        }
    }
}
