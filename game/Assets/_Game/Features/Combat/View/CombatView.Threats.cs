using GD.Core.Sim;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>Who hunts the player from outside the picture gets an arrow (<see cref="ThreatArrows"/>): enemies shoot from farther than a phone or a wide screen shows up and down.</summary>
    public sealed partial class CombatView
    {
        ThreatArrows threats;

        /// <summary>Arrows toward hunters now (the tests).</summary>
        public int ThreatsShown => threats == null ? 0 : threats.Shown;

        void Threat(World world, int id, Transform model, in Fighter f)
        {
            if (!f.Angry || f.Target != view.Player || f.Hp <= 0f || !world.Npcs.Has(id) || !world.Bodies.Has(view.Player)) return;
            if (marks.Labels.Shows(model.position)) return;
            var eye = view.Camera.Camera.transform;
            var way = model.position - view.Camera.Focus;
            var heavy = f.LanceAiming || f.Salvo != null && f.Salvo.Left(0, f.SalvoTick) >= 0f;
            var away = (world.Bodies.Get(id).Pos - world.Bodies.Get(view.Player).Pos).Length;
            threats.Add(new Vector2(Vector3.Dot(way, eye.right), Vector3.Dot(way, eye.up)), heavy || f.Beaming || away <= FoeReach(f), heavy);
        }

        /// <summary>How far its guns reach, cells.</summary>
        float FoeReach(in Fighter f) => f.Reach > 0f ? f.Reach : baseReach;
    }
}
