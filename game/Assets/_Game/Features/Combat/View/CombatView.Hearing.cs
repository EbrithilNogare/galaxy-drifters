using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Combat.View
{
    /// <summary>What the Umbra hear of you (docs/design/04-combat-death.md → The Umbra): near them your ship sends out waves as far as they hear it now. Fly slower and the circle shrinks; it turns orange when one of them is inside it, and fades once they attack: then it no longer matters, but for one that holds its fire to listen.</summary>
    public sealed partial class CombatView
    {
        /// <summary>The circle is drawn while one of them is nearer than this (cells).</summary>
        const float ListenFrom = 110f;
        const int HintTop = 88, HintPhoneTop = 186, HintRank = 4, HintSeconds = 8;
        public const string Hint = "They hear your engines. Fly slowly to pass.";

        SoundWaves heard;
        float heardTo;
        TopLine hint;
        long hintUntil = -1;   // the line comes once a system, the first time one of them is near
        Simulation hinted;

        /// <summary>The waves round the player's ship (the tests).</summary>
        public SoundWaves Heard => heard;

        void Listen(Simulation sim, Store<Fighter> fighters, float now)
        {
            heard ??= new SoundWaves("Heard", transform);
            hint ??= new TopLine(view.Hud, UiRoot.Create("Hearing HUD", 8, transform), "Hearing", HintTop, HintRank, HintPhoneTop);
            var world = sim.World;
            var body = view.Bodies.Of(view.Player);
            bool hunted = false, holds = false;
            float range = 0f, nearest = float.MaxValue;
            if (body && world.Bodies.Has(view.Player))
                for (int id = 1; id < world.NextId; id++)
                {
                    if (!fighters.Has(id) || !fighters.Get(id).Hears || fighters.Get(id).Hp <= 0f || !world.Bodies.Has(id)) continue;
                    var away = (world.Bodies.Get(id).Pos - world.Bodies.Get(view.Player).Pos).Length;
                    if (away < ListenFrom) range = Mathf.Max(range, fighters.Get(id).Sensors);
                    nearest = Mathf.Min(nearest, away);
                    hunted |= fighters.Get(id).Angry && fighters.Get(id).Target == view.Player;
                    holds |= world.Npcs.Has(id) && world.Npcs.Get(id).Holds;
                }
            if (range > 0f && hinted != sim) { hinted = sim; hintUntil = sim.Tick + HintSeconds * Simulation.TickRate; }
            if (range > 0f && sim.Tick < hintUntil && !hunted) hint.Show(Hint, Palette.Chosen); else hint.Hide();
            if (range <= 0f) { heard.Hide(); heardTo = 0f; return; }
            var to = range * Noise.Of(world, view.Player);
            heardTo = heardTo <= 0f || view.Driver.Frozen ? to : Mathf.Lerp(heardTo, to, 1f - Mathf.Exp(-6f * Time.deltaTime));
            heard.Draw(body.position + Vector3.down * .5f, heardTo, hunted && !holds ? hostile * .3f : nearest <= to ? hostile : SoundWaves.Pale, now / Simulation.TickRate, 4f, 14f);
        }
    }
}
