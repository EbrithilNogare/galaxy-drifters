using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>A Wenna weaver at work (docs/design/04-combat-death.md → Silk): a lilac thread from it to the ship it spins new silk for, swinging a little, with knots of fresh silk running along it, always from the weaver to
    /// the other. So one look says who mends whom.</summary>
    public sealed partial class CombatView
    {
        const int WeavePieces = 12, Knots = 3;
        const float WeaveSwing = 1.1f, KnotSeconds = .9f, KnotLength = .07f;

        void Spin(Transform model, in Fighter f, float seconds)
        {
            if (f.Weaving == 0 || !(view.Bodies.Of(f.Weaving) is { } mate) || !mate) return;
            var from = model.position;
            var to = Flat(mate.position, from.y);
            var aside = Vector3.Cross(Vector3.up, (to - from).normalized);
            Vector3 At(float share) => Vector3.Lerp(from, to, share) + aside * (Mathf.Sin(share * Mathf.PI * 3f - seconds * 5f) * Mathf.Sin(share * Mathf.PI) * WeaveSwing);
            for (int i = 0; i < WeavePieces; i++) effects.Line(At(i / (float)WeavePieces), At((i + 1f) / WeavePieces), Silk.Torn, .55f, .35f, .8f);
            for (int k = 0; k < Knots; k++)
            {
                var head = Mathf.Repeat(seconds / KnotSeconds / Knots + k / (float)Knots, 1f);
                for (int ring = 0; ring < 4; ring++)   // thin at both ends, thick in the middle
                {
                    var half = KnotLength * (4 - ring) / 8f;
                    effects.Line(At(Mathf.Max(0f, head - half)), At(Mathf.Min(1f, head + half)), Silk.Torn, .8f + .4f * ring, .4f, .5f);
                }
            }
        }
    }
}
