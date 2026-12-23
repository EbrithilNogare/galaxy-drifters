using GD.Features.Sol.View;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Sol.View.Tests
{
    /// <summary>The table of bent light behind the black hole (<see cref="HoleDisc.Paths"/>) against what is known of light round a hole.</summary>
    public class HoleDiscTests
    {
        const int Side = 256;
        static float At(float[] t, int aim, float turn) => t[Mathf.RoundToInt(turn / (3f * Mathf.PI) * (Side - 1)) * Side + aim];

        [Test]
        public void LightAimedInsideTheCriticalLineFallsInAndOutsideItLeaves()
        {
            var t = HoleDisc.Paths();
            for (int a = 0; a < Side; a++)
            {
                var aim = HoleDisc.Aim((a + .5f) / Side);
                if (Mathf.Abs(aim - HoleDisc.Critical) < .02f) continue;   // so near the line it circles longer than the table goes
                Assert.AreEqual(aim < HoleDisc.Critical ? 1f : 0f, At(t, a, 3f * Mathf.PI), "aimed " + aim);
            }
        }

        [Test]
        public void LightThatPassesFarOffIsBentByTwoOverItsAim()
        {
            var t = HoleDisc.Paths();
            const int a = 250;
            var aim = HoleDisc.Aim((a + .5f) / Side);
            var gone = 0f;
            for (int k = 1; k < Side && gone == 0f; k++) if (t[k * Side + a] == 0f) gone = k * 3f * Mathf.PI / (Side - 1);
            Assert.That(gone, Is.InRange(Mathf.PI + 2f / aim - .01f, Mathf.PI + 2f / aim + .1f), "straight on would be half a turn");
        }
    }
}
