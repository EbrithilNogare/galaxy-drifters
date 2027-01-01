using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>The stepping mines of a Tesk surveyor (docs/design/04-combat-death.md → The surveyor): squares in the ship's own colour round a red core that glows up towards the beat. On the beat all of them slide one field on, each with a short mark
    /// of the field it left. One that will burst gets the red circle of every danger.</summary>
    public sealed partial class CombatView
    {
        const float SlideSeconds = .22f, MarkSeconds = .5f, MineHalf = 1.9f;

        void Field(int id, in Fighter f)
        {
            if (f.Mines == null || f.MineTick == 0) return;
            var color = SideOf(id);
            var beat = (f.MineBeat + view.Driver.Alpha) / Simulation.TickRate;
            var slid = Mathf.SmoothStep(0f, 1f, beat / SlideSeconds);
            foreach (var m in f.Mines)
            {
                if (m.Fuse == Mine.None) continue;
                var to = OnPlane(m.At);
                var at = Vector3.Lerp(OnPlane(m.Before), to, slid);
                if (beat < MarkSeconds && (m.At - m.Before).Length > .1f) effects.Line(OnPlane(m.Before), at, color, .5f, .1f, .5f * (1f - beat / MarkSeconds));
                if (m.Fuse > 0)
                {
                    var left = Mathf.Clamp01((m.Fuse - view.Driver.Alpha) / (f.Grid.Fuse * Simulation.TickRate));
                    if (circled == circles.Count) circles.Add(new DangerCircle("Danger circle", transform, theirs));
                    circles[circled++].Draw(to, f.Grid.Near, left, left < .2f ? 1f - left / .2f : 0f);
                }
                var glow = m.Fuse > 0 ? 1f : .45f + .55f * Mathf.Repeat(beat / f.Grid.Step, 1f);
                Square(at, MineHalf, color, .6f, 1f);
                Square(at, MineHalf * .55f, theirs, .55f, glow);
                effects.Line(at - Vector3.right * .45f, at + Vector3.right * .45f, theirs, 1.3f, .6f, glow);
            }
        }

        void Square(Vector3 at, float half, Color color, float width, float light)
        {
            Vector3 a = at + new Vector3(-half, 0f, -half), b = at + new Vector3(-half, 0f, half), c = at + new Vector3(half, 0f, half), d = at + new Vector3(half, 0f, -half);
            effects.Line(a, b, color, width, .35f, light); effects.Line(b, c, color, width, .35f, light);
            effects.Line(c, d, color, width, .35f, light); effects.Line(d, a, color, width, .35f, light);
        }
    }
}
