using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>An enemy that was shot from outside its reach (docs/design/04-combat-death.md → The surge): its engines flare up behind it, brighter and longer until it goes, and a broad trail follows the dash.</summary>
    public sealed partial class CombatView
    {
        CombatTuning surge;

        void Surge(int id, Transform model, in Fighter f)
        {
            if (f.Surge < surge.SurgeFrom) return;
            var at = model.position;
            var way = -Vector3.ProjectOnPlane(model.forward, Vector3.up).normalized;   // a model's nose points back: so out of its own tail, also while it still turns
            var aside = new Vector3(-way.z, 0f, way.x);
            var size = ships.TryGetValue(id, out var ship) ? ship.Radius : 3f;
            var tail = at - way * size * .7f;
            var up = Mathf.Clamp01((f.Surge - surge.SurgeFrom) / (float)(surge.SurgeGo - surge.SurgeFrom));
            var long_ = f.Surge > surge.SurgeGo ? 14f : 2f + 6f * up;
            effects.Line(tail - way * long_, tail, SideOf(id), size * .9f, .25f, .25f + .75f * up);
            foreach (var side in new[] { -1f, 1f }) effects.Line(tail - way * long_ * .7f + aside * (side * size * .35f), tail + aside * (side * size * .35f), SideOf(id), .9f, .5f, .4f + .6f * up);
        }
    }
}
