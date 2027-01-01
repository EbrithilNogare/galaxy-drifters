using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A ship leans into its turn like a plane (docs/design/11-models.md): the harder it turns, the more it rolls about its own nose, and it comes upright again when it flies straight. Only to be looked at: the Sim knows nothing of it.</summary>
    public sealed class Lean : MonoBehaviour
    {
        /// <summary>The most it leans (degrees), the turn that leans it that far (radians a second), and how fast it rolls (degrees a second).</summary>
        public const float Most = 16f, Hard = 1.6f, Rolls = 55f;
        /// <summary>The turn of one tick that leans it all the way.</summary>
        public const float HardTick = Hard / Sim.Simulation.TickRate;

        float roll, last = -1f;

        /// <summary>Degrees it leans now; positive: to its left.</summary>
        public float Roll => roll;

        /// <summary>Turns a ship's model between the headings of the last two ticks and leans it. <paramref name="ticks"/>: the time now, ticks and the part of one.</summary>
        public static void Turn(Transform model, float from, float to, float alpha, float ticks)
        {
            if (!model.TryGetComponent<Lean>(out var lean)) lean = model.gameObject.AddComponent<Lean>();
            model.rotation = SimSpace.Facing(from, to, alpha) * Quaternion.Euler(0f, 0f, -lean.Step(Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad * Sim.Simulation.TickRate, ticks / Sim.Simulation.TickRate));
        }

        float Step(float turning, float seconds)
        {
            var gone = last < 0f || seconds < last ? 0f : seconds - last;
            last = seconds;
            return roll = Mathf.MoveTowards(roll, Mathf.Clamp(turning / Hard, -1f, 1f) * Most, Rolls * gone);
        }
    }
}
